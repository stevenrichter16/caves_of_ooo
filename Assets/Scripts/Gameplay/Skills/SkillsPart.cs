using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Skills
{
    /// <summary>
    /// Per-entity manager Part for skill ownership. Mirrors Qud's
    /// <c>Skills</c> (XRL.World.Parts/Skills.cs:16-235) — holds a
    /// <see cref="List{T}"/> of <see cref="BaseSkillPart"/> the entity has
    /// learned, with reflection-based add-by-name and add-by-instance entry
    /// points.
    ///
    /// <para><b>Persistence:</b> the SkillList is NOT manually
    /// serialized — individual <see cref="BaseSkillPart"/> instances
    /// are persisted by the existing Part-system save/load. On load,
    /// <see cref="OnAfterLoad"/> rebuilds the list from
    /// <c>ParentEntity.Parts</c> by filtering for BaseSkillPart instances.
    /// Mirrors <see cref="CavesOfOoo.Core.MutationsPart.OnAfterLoad"/>
    /// — same precedent, same rationale (avoid double-serialization;
    /// keep the source of truth in the entity's Parts list).</para>
    ///
    /// <para><b>Diag:</b> emits <c>skill/Added</c> on successful AddSkill,
    /// <c>skill/Removed</c> on successful RemoveSkill. Channel default-on
    /// per <see cref="Diag.DefaultOnCategories"/> (8th channel after
    /// event/effect/damage/turn/furniture/trade/quest). Payload includes
    /// skillClass + displayName + source/cause for AI-debug-substrate
    /// queries via <c>diag_query category=skill</c>.</para>
    /// </summary>
    public class SkillsPart : Part
    {
        public override string Name => "Skills";

        /// <summary>
        /// Convenience cache of which BaseSkillPart instances the entity
        /// owns. Source of truth is <c>ParentEntity.Parts</c>; this list
        /// is rebuilt on load (see <see cref="OnAfterLoad"/>) and kept in
        /// sync via <see cref="AddSkill(BaseSkillPart, Entity, string)"/>
        /// / <see cref="RemoveSkill"/>.
        /// </summary>
        [NonSerialized]
        public List<BaseSkillPart> SkillList = new List<BaseSkillPart>();

        // Keep active-skill cooldown debt when its last temporary source is removed.
        // Otherwise swapping a trinket would refresh its ability immediately.
        // The save graph supports lists of public-field records, not dictionaries.
        public List<DetachedSkillAbilityState> DetachedSkills = new List<DetachedSkillAbilityState>();

        // ── Save/load (delegated to Part system) ─────────────────────────

        public override void OnAfterLoad(SaveReader reader)
        {
            // Rebuild SkillList from the entity's Parts collection.
            // Mirrors MutationsPart.OnAfterLoad:83-96 — Part instances
            // are deserialized by the save system; we just filter +
            // index into our convenience list.
            SkillList.Clear();
            if (ParentEntity == null) return;
            for (int i = 0; i < ParentEntity.Parts.Count; i++)
            {
                if (ParentEntity.Parts[i] is BaseSkillPart skill && !SkillList.Contains(skill))
                    SkillList.Add(skill);
            }
        }

        // ── AddSkill ─────────────────────────────────────────────────────

        /// <summary>
        /// Add a skill instance to the actor. Attaches the skill as a
        /// Part on <c>ParentEntity</c> (which gives it ParentEntity ref
        /// + Initialize + HandleEvent participation), calls the skill's
        /// <see cref="BaseSkillPart.AddSkill"/> hook, and emits a
        /// <c>skill/Added</c> diag record.
        ///
        /// <para>If the entity already owns a skill of the same type
        /// (matched by GetType()), this returns <c>false</c> without
        /// double-attaching — duplicate-skill semantics aren't
        /// supported in v1 (Qud handles ranked skills similarly via
        /// MutationsPart's existing/return path; we don't have ranked
        /// skills yet).</para>
        /// </summary>
        /// <param name="skill">The skill instance to add.</param>
        /// <param name="source">
        /// Optional acquisition path tag for the diag record:
        /// <c>"purchase"</c> (BuySkillAction in ST.6),
        /// <c>"wish"</c> (debug command),
        /// <c>"npc-teach"</c> (water-ritual learning, future).
        /// Null for "unspecified" — common in test fixtures.
        /// </param>
        /// <returns><c>true</c> if added; <c>false</c> if duplicate or
        /// if the skill's <see cref="BaseSkillPart.AddSkill"/> hook
        /// returned false (in which case the part is rolled back).</returns>
        public bool AddSkill(BaseSkillPart skill, string source = null)
        {
            if (skill == null || ParentEntity == null || skill.Rank != 1) return false;

            // Duplicate check by Type (mirrors MutationsPart.AddMutation
            // duplicate-detection at MutationsPart.cs:108-125).
            for (int i = 0; i < SkillList.Count; i++)
            {
                if (SkillList[i].GetType() == skill.GetType())
                {
                    // A borrowed capability can be learned without replaying setup,
                    // changing its ability identity or forgetting its cooldown.
                    if (SkillList[i].Rank == 0 && SkillList[i].BonusRank > 0)
                    {
                        SkillList[i].Rank = 1;
                        return true;
                    }
                    return false;
                }
            }

            // Attach as a Part — this sets skill.ParentEntity + calls
            // Initialize. Order matters: the AddSkill lifecycle hook
            // below assumes ParentEntity is set.
            ParentEntity.AddPart(skill);
            SkillList.Add(skill);

            if (!skill.AddSkill(ParentEntity))
            {
                // Rollback: hook signaled setup failure. Remove the part
                // and return false. Don't emit a diag record — the skill
                // was never actually active.
                SkillList.Remove(skill);
                ParentEntity.RemovePart(skill);
                return false;
            }

            // WSP3.5 — Activated-ability lifecycle. If the skill declares
            // an ActivatedAbilitySpec, register it on the actor's
            // ActivatedAbilitiesPart and stash the resulting Guid on the
            // skill instance for later cleanup (see RemoveSkill).
            // Passive skills return null from DeclareActivatedAbility;
            // we silently skip them.
            var spec = skill.DeclareActivatedAbility(ParentEntity);
            if (spec != null && !string.IsNullOrEmpty(spec.Command))
            {
                var abilities = ParentEntity.GetPart<ActivatedAbilitiesPart>();
                if (abilities != null)
                {
                    skill.ActivatedAbilityID = abilities.AddAbility(
                        displayName: spec.DisplayName ?? skill.DisplayName,
                        command: spec.Command,
                        abilityClass: string.IsNullOrEmpty(spec.Class) ? "Skills" : spec.Class,
                        targetingMode: spec.TargetingMode,
                        range: spec.Range,
                        // M0 S4 — the power's class name is the key the
                        // hotbar tooltip, ability-panel tooltip, and the
                        // grimoire slot-picker all look up. The old ""
                        // would have made every ported power colourless
                        // and invisible in the picker.
                        sourcePowerClass: skill.GetType().Name);
                    var entry = abilities.GetAbility(skill.ActivatedAbilityID);
                    if (entry != null)
                    {
                        RestoreDetachedAbility(skill, abilities, entry);
                        entry.MaxCooldown = spec.Cooldown;
                    }
                }
            }

            if (skill is ThrowingSkillPart) ThrowingRules.SynchronizeAbilityDebt(ParentEntity);
            EmitAddedDiag(skill, source);
            return true;
        }

        /// <summary>
        /// Convenience overload: resolve a skill class name to a Type via
        /// reflection, instantiate, and add. Mirrors Qud's
        /// <c>Skills.AddSkill(string Class)</c>
        /// (XRL.World.Parts/Skills.cs:86-92).
        ///
        /// <para>Resolution strategy: try <c>Type.GetType(className)</c>
        /// first (handles fully-qualified names), then fall back to
        /// <c>Type.GetType("CavesOfOoo.Skills." + className)</c> (the
        /// CoO convention namespace for concrete skill classes).
        /// Returns <c>false</c> if the class can't be resolved or
        /// isn't a BaseSkillPart.</para>
        /// </summary>
        public bool AddSkill(string skillClassName, string source = null)
        {
            if (string.IsNullOrWhiteSpace(skillClassName)) return false;
            BaseSkillPart skill = CreateSkillByClassName(skillClassName);
            if (skill == null) return false;
            return AddSkill(skill, source);
        }

        private void RestoreDetachedAbility(BaseSkillPart skill, ActivatedAbilitiesPart abilities, ActivatedAbility entry)
        {
            var state = DetachedSkills.Find(value => value.SkillClass == skill.GetType().Name);
            if (state == null) return;
            Guid saved = state.AbilityID;
            if (saved != Guid.Empty && !abilities.AbilityByGuid.ContainsKey(saved))
            {
                Guid generated = entry.ID;
                abilities.AbilityByGuid.Remove(generated);
                entry.ID = saved;
                abilities.AbilityByGuid[saved] = entry;
                skill.ActivatedAbilityID = saved;
                for (int i = 0; i < abilities.SlotAssignments.Length; i++)
                    if (abilities.SlotAssignments[i] == generated) abilities.SlotAssignments[i] = saved;
            }
            int current = abilities.GetSlotForAbility(entry.ID);
            if (state.Slot < 0 && current >= 0) abilities.AssignAbilityToSlot(Guid.Empty, current);
            else if (state.Slot >= 0 && state.Slot < abilities.SlotAssignments.Length
                && (abilities.SlotAssignments[state.Slot] == Guid.Empty || abilities.SlotAssignments[state.Slot] == entry.ID))
                abilities.AssignAbilityToSlot(entry.ID, state.Slot);
            entry.CooldownRemaining = Math.Max(0, state.Cooldown);
            DetachedSkills.Remove(state);
        }

        // ── RemoveSkill ──────────────────────────────────────────────────

        /// <summary>
        /// Remove a skill from the actor. Calls the skill's
        /// <see cref="BaseSkillPart.RemoveSkill"/> hook (so the skill
        /// can undo its passive effects / deregister abilities), detaches
        /// the Part, and emits a <c>skill/Removed</c> diag record.
        /// </summary>
        /// <param name="skill">The skill instance to remove.</param>
        /// <param name="cause">
        /// Optional removal-reason tag for diag:
        /// <c>"unlearn"</c> (player-initiated),
        /// <c>"effect"</c> (skill-stripping curse),
        /// <c>"unequip"</c> (gear-granted skill removed via SkillOnEquip).
        /// Null for "unspecified".
        /// </param>
        /// <returns><c>true</c> if removed; <c>false</c> if the skill
        /// wasn't in the list to begin with (idempotent — see counter-check
        /// test <c>RemoveSkill_OnEntityWithoutSkill_DoesNothing</c>).</returns>
        public bool RemoveSkill(BaseSkillPart skill, string cause = null)
        {
            if (skill == null || ParentEntity == null) return false;
            if (!SkillList.Contains(skill)) return false;
            if (skill.BonusRank > 0)
            {
                if (skill.Rank == 0) return false;
                skill.Rank = 0;
                return true;
            }

            // Capture display name BEFORE remove hook + detachment, since
            // DisplayName lookup may depend on the entity / registry state.
            string skillClass = skill.GetType().Name;
            string displayName = skill.DisplayName;

            skill.RemoveSkill(ParentEntity);

            // WSP3.5 — Activated-ability cleanup. If this skill registered
            // an ability when it was added, drop it from the actor's
            // ActivatedAbilitiesPart so the hotbar slot frees up and the
            // command stops dispatching.
            if (skill.ActivatedAbilityID != System.Guid.Empty)
            {
                var abilities = ParentEntity.GetPart<ActivatedAbilitiesPart>();
                if (abilities != null)
                {
                    var ability = abilities.GetAbility(skill.ActivatedAbilityID);
                    DetachedSkills.RemoveAll(value => value.SkillClass == skillClass);
                    DetachedSkills.Add(new DetachedSkillAbilityState
                    {
                        SkillClass = skillClass, AbilityID = skill.ActivatedAbilityID,
                        Slot = abilities.GetSlotForAbility(skill.ActivatedAbilityID),
                        Cooldown = ability?.CooldownRemaining ?? 0
                    });
                    abilities.RemoveAbility(skill.ActivatedAbilityID);
                }
                skill.ActivatedAbilityID = System.Guid.Empty;
            }

            SkillList.Remove(skill);
            ParentEntity.RemovePart(skill);

            EmitRemovedDiag(skillClass, displayName, cause);
            return true;
        }

        // Input previews and execution must agree on the first registered owner,
        // including equipment grants and skills restored from older saves.
        internal BaseSkillPart FindCommandSkill(string command, out ActivatedAbility ability)
        {
            ability = null;
            var abilities = ParentEntity?.GetPart<ActivatedAbilitiesPart>();
            if (abilities == null || string.IsNullOrEmpty(command)) return null;
            foreach (var skill in SkillList)
            {
                if (skill == null || skill.ActivatedAbilityID == Guid.Empty) continue;
                var entry = abilities.GetAbility(skill.ActivatedAbilityID);
                if (entry == null || entry.Command != command) continue;
                ability = entry;
                return skill;
            }
            return null;
        }

        /// <summary>
        /// WSP3.5 — Route an activated-ability command (e.g. "CommandConk")
        /// to the owning skill's <see cref="BaseSkillPart.OnCommand"/>
        /// override. Looks up the skill whose registered ability has a
        /// matching <c>Command</c> string, checks usability (cooldown
        /// elapsed), invokes <c>OnCommand</c>, and applies the cooldown.
        ///
        /// <para>Mirrors Qud's <c>CommandEvent</c> dispatch from
        /// <c>InputManager</c> → <c>FireEvent</c> on the actor's parts;
        /// here we centralize the lookup so the input layer doesn't need
        /// to know which skill handles which command.</para>
        ///
        /// <para>Returns <c>true</c> if a skill consumed the command
        /// (whether or not OnCommand succeeded internally); <c>false</c>
        /// if no owned skill claims the command or its cooldown blocks
        /// activation. Callers can use the bool to fall through to
        /// alternative dispatch paths (mutations, items, etc.).</para>
        /// </summary>
        public bool TryRouteSkillCommand(string command, Zone zone = null,
            System.Random rng = null, int directionX = 0, int directionY = 0)
        {
            return TryRouteSkillCommand(command, zone, rng, directionX, directionY,
                sourceCell: null, targetCell: null, range: 0, out _);
        }

        /// <summary>
        /// Full-context routing overload (M0 S1/S2/S3,
        /// Docs/MUTATIONS-TO-SKILLS-MIGRATION.md §2). Returns true only
        /// when the skill's <see cref="BaseSkillPart.OnCommand"/> reported
        /// the cast actually happened — which is when (and only when) the
        /// cooldown is applied. A refusal costs the player nothing.
        /// </summary>
        public bool TryRouteSkillCommand(string command, Zone zone,
            System.Random rng, int directionX, int directionY,
            Cell sourceCell, Cell targetCell, int range,
            out bool blocksTurnAdvance)
            => RouteSkillCommand(command,zone,rng,directionX,directionY,sourceCell,targetCell,range,null,out blocksTurnAdvance);

        private bool RouteSkillCommand(string command, Zone zone, System.Random rng, int directionX, int directionY,
            Cell sourceCell, Cell targetCell, int range, DirectedAttackIntent intent, out bool blocksTurnAdvance)
        {
            blocksTurnAdvance = false;
            if (string.IsNullOrEmpty(command) || ParentEntity == null) return false;
            var abilities = ParentEntity.GetPart<ActivatedAbilitiesPart>();
            if (abilities == null) return false;

            var skill = FindCommandSkill(command, out var ability);
            if (skill != null)
            {
                // Cooldown gate. Returning false here lets callers know
                // the command was recognized but blocked — UI can show a
                // "still cooling down" message instead of "unknown command".
                if (!ability.IsUsable)
                {
                    EmitCommandRejectedDiag(command, skill,
                        reason: "cooldown",
                        cooldownRemaining: ability.CooldownRemaining);
                    return false;
                }

                // Cold-eye finding 🟡 #3: don't silently fall back to a
                // wall-clock-seeded Random when the caller passed null.
                // Production paths (input handlers, scenarios, AI) MUST
                // thread a deterministic rng through. If a caller passes
                // null we still synthesize one here so the skill's
                // OnCommand can run, BUT we no longer hide that — the
                // first-class fix is for callers to thread their own.
                //
                // DirectionX/Y propagate the InputHandler's
                // AwaitingDirection capture into the SkillEventContext —
                // DirectionLine actives (LongBlades_Lunge) read them in
                // OnCommand. AdjacentCell + SelfCentered skills ignore
                // them (defaulted 0).
                var ctx = new SkillEventContext
                {
                    Attacker = ParentEntity, Defender = ParentEntity,
                    Zone = zone, Rng = rng ?? new System.Random(),
                    DirectionX = directionX, DirectionY = directionY,
                    SourceCell = sourceCell, TargetCell = targetCell,
                    AttackIntent = intent,
                    Range = range,
                };
                using var interaction = CombatHistory.Skill(ParentEntity, skill);
                bool consumed = skill.OnCommand(ctx);
                blocksTurnAdvance = ctx.BlocksTurnAdvance;

                // Diag contract (unchanged, adversarially pinned):
                // reaching the skill emits CommandRouted whether or not
                // the skill then refused — the record is the dispatch
                // trace, and the refusal's own SkillRejected record
                // carries the reason.
                EmitCommandRoutedDiag(command, skill);

                // M0 S1 — the cooldown is applied ONLY when the cast
                // actually happened. A refusal (no target, no ink,
                // nothing to cleanse) costs the player nothing: no
                // cooldown here, and the false return leaves the command
                // event unhandled so the InputHandler neither ends the
                // turn nor charges the miss. The old dispatcher applied
                // the cooldown unconditionally, and its claim that
                // OnCommand could zero it out was false — this line
                // used to overwrite whatever OnCommand set.
                if (consumed)
                    CommitSkillCooldown(abilities,skill,command,ability);

                return consumed;
            }

            // No owned skill claims this command. Could be a mutation
            // command (e.g. CommandFireBolt) or a typo. Diag records the
            // unclaimed command so a future "why didn't my skill fire?"
            // bug surfaces immediately via `diag_query category=skill
            // kind=CommandRejected`.
            EmitCommandRejectedDiag(command, skill: null,
                reason: "no_match", cooldownRemaining: 0);
            return false;
        }

        // Entry effects can end an equipment grant while OnCommand is still
        // running. RemoveSkill then saved the pre-action value. Pay only on
        // success, wherever this actor now holds that same ability.
        private void CommitSkillCooldown(ActivatedAbilitiesPart abilities, BaseSkillPart skill,
            string command, ActivatedAbility original)
        {
            int recovery = skill is SpellSkillPart
                ? CombatMomentum.Cast(ParentEntity, skill.GetType().Name, original.MaxCooldown)
                : original.MaxCooldown;
            recovery = Willpower.Recover(ParentEntity, skill.GetType().Name, recovery);
            original.CooldownRemaining = recovery;
            if (recovery > 0 && ParentEntity.HasTag("Player") && CombatHistory.HasFacts)
                CombatHistory.Add(CombatChange.Cost, "Cooldown  " + recovery + " turns");
            if (abilities.GetAbility(original.ID) == original || skill is ThrowingSkillPart
                || original.MaxCooldown <= 0) return;

            var type = skill.GetType();
            var current = SkillList.Find(candidate => candidate?.GetType() == type);
            if (current != null)
            {
                var replacement = abilities.GetAbility(current.ActivatedAbilityID);
                if (replacement != null && replacement.Command == command)
                    replacement.CooldownRemaining = Math.Max(replacement.CooldownRemaining,recovery);
                return;
            }

            var detached = DetachedSkills.Find(s => s.SkillClass == type.Name && s.AbilityID == original.ID);
            if (detached != null) detached.Cooldown = Math.Max(detached.Cooldown,recovery);
        }

        // ── Diag plumbing for skill activation (added post-bug-fix) ──────
        //
        // The SkillsPart docstring already promised "AI-debug-substrate
        // queries via diag_query category=skill" but only Add/Remove
        // emitted records. The dispatch-bug fix added HandleEvent
        // routing; without these instrumentation calls, a future bug in
        // the activation pipeline would again be invisible to diag_query
        // even if the player saw the fallback in MessageLog.

        private void EmitCommandRoutedDiag(string command, BaseSkillPart skill)
        {
            if (!Diag.IsChannelEnabled("skill")) return;
            Diag.Record(
                category: "skill",
                kind: "CommandRouted",
                actor: ParentEntity,
                target: ParentEntity,
                payload: new
                {
                    command,
                    skillClass = skill.GetType().Name,
                    displayName = skill.DisplayName,
                });
        }

        private void EmitCommandRejectedDiag(string command, BaseSkillPart skill,
            string reason, int cooldownRemaining)
        {
            if (!Diag.IsChannelEnabled("skill")) return;
            Diag.Record(
                category: "skill",
                kind: "CommandRejected",
                actor: ParentEntity,
                target: ParentEntity,
                payload: new
                {
                    command,
                    reason,
                    skillClass = skill?.GetType().Name ?? "",
                    displayName = skill?.DisplayName ?? "",
                    cooldownRemaining,
                });
        }

        /// <summary>
        /// Route GameEvent-style command dispatch (the same path that
        /// mutations use via their per-mutation HandleEvent overrides)
        /// to the skill's <see cref="BaseSkillPart.OnCommand"/>. Without
        /// this override, the InputHandler's
        /// <c>ResolveAbilityCommand</c> path —
        /// <c>FireEvent(GameEvent.New(ability.Command))</c> — fires into
        /// the void for skills, because skills' command handling lives
        /// behind the parallel <see cref="TryRouteSkillCommand"/>
        /// mechanism that no production code calls.
        ///
        /// <para><b>Symptom of the missing override:</b> player presses
        /// the keybind for Slam / Conk / Berserk / Shank / HookAndDrag,
        /// gets the "choose a direction" prompt, presses a direction —
        /// and saw only the generic failure message in the log. The
        /// <c>cmd.Handled</c> flag stayed false because no Part
        /// answered the GameEvent — mutations only handle THEIR own
        /// command names; skills had no GameEvent listener at all.</para>
        ///
        /// <para><b>The fix:</b> on every event fired on the parent
        /// entity, check if any owned skill's registered ability has a
        /// matching <c>Command</c> string. If yes, route through
        /// <see cref="TryRouteSkillCommand"/> with the event's Zone +
        /// RNG parameters; mark the event Handled on success. The
        /// existing <see cref="TryRouteSkillCommand"/> already handles
        /// the cooldown gate + ctx construction + OnCommand invocation
        /// + cooldown reset, so this override is a thin adapter.</para>
        ///
        /// <para>Returns <c>true</c> when no skill claimed the event
        /// (so other Parts can still see it); returns <c>false</c> when
        /// a skill consumed it (mirrors how mutations stop propagation
        /// after they handle their command).</para>
        /// </summary>
        public override bool HandleEvent(GameEvent e)
        {
            if (e == null || string.IsNullOrEmpty(e.ID)) return true;
            if (e.ID == "EndTurn")
                foreach (var state in DetachedSkills)
                    if (state.Cooldown > 0) state.Cooldown--;

            // Fast-path early-out for events that obviously aren't skill
            // commands. CoO's command convention is "CommandX" (e.g.
            // CommandSlam, CommandConk, CommandShank, CommandHookAndDrag,
            // CommandAxeBerserk). Skipping non-Command events keeps the
            // per-event dispatch overhead negligible — the FireEvent loop
            // hits this method on EVERY event the entity receives.
            if (!e.ID.StartsWith("Command", System.StringComparison.Ordinal))
                return true;

            // Pull Zone + RNG from the event params so the skill's
            // OnCommand sees the same Zone the InputHandler passed.
            // The InputHandler's ResolveAbilityCommand sets these via
            // cmd.SetParameter (line 2809-2810 of InputHandler.cs).
            //
            // DirectionX/Y are also lifted from the event so the skill's
            // SkillEventContext carries the player's chosen direction —
            // DirectionLine actives (LongBlades_Lunge) consume them.
            // GetIntParameter defaults to 0 when missing, which is the
            // correct no-op for AdjacentCell + SelfCentered skills.
            Zone zone = e.GetParameter<Zone>("Zone");
            System.Random rng = e.GetParameter<System.Random>("RNG");
            int dx = e.GetIntParameter("DirectionX");
            int dy = e.GetIntParameter("DirectionY");

            // M0 S2 — the cell-targeting inputs. SourceCell/TargetCell
            // arrive via the object dictionary ((object) casts in
            // ResolveAbilityCommand), Range via the int overload — the
            // split-dictionary trap that killed four rites lives exactly
            // here, so the read sides must match the write sides.
            Cell sourceCell = e.GetParameter<Cell>("SourceCell");
            Cell targetCell = e.GetParameter<Cell>("TargetCell");
            int range = e.GetIntParameter("Range");

            var intent = e.GetParameter<DirectedAttackIntent>("DirectedAttackIntent");
            var vault = e.GetParameter<VaultIntent>("VaultIntent");
            var cast = e.GetParameter<SpellAttackIntent>("SpellAttackIntent");
            if ((cast != null && (cast.NeedsConfirmation || !cast.IsCurrent(ParentEntity, zone, e.ID, sourceCell, targetCell, dx, dy)))
                || (intent != null && (intent.NeedsConfirmation || !intent.IsCurrent(ParentEntity, zone, e.ID, sourceCell, targetCell, dx, dy)))
                || (vault != null && !vault.IsCurrent(ParentEntity, zone, e.ID, sourceCell, targetCell)))
            {
                MessageLog.Add("The situation changed. Choose your target again.");
                return false; // Stop propagation without marking the action paid.
            }

            // Route to the skill-command dispatcher. True = the cast
            // actually happened (cooldown applied inside). False covers
            // three distinct cases that all correctly leave the event
            // unhandled: not our command, cooldown-blocked, or the skill
            // refused (no target / no ink / …). InputHandler keeps the
            // reason, supplies a fallback for silent commands and does
            // not end the turn.
            if (RouteSkillCommand(e.ID, zone, rng, dx, dy,
                    sourceCell, targetCell, range, intent, out bool blocksTurnAdvance))
            {
                e.Handled = true;
                // M0 S3 — FX/turn interlock. Same parameter, same
                // dictionary, as the mutation path writes.
                if (blocksTurnAdvance)
                    e.SetParameter("BlocksTurnAdvance", (object)true);
                return false; // stop propagation — the skill consumed it
            }
            return true; // let other Parts try
        }

        // Roll back only the instance attached by a failed initial purchase.
        internal void RollbackAcquisition(string className)
        {
            var skill=GetSkill(className);
            if(skill==null)return;
            try { skill.RemoveSkill(ParentEntity); }
            finally
            {
                skill.StatShifter.RemoveStatShifts();
                if(skill.ActivatedAbilityID!=Guid.Empty)
                    ParentEntity.GetPart<ActivatedAbilitiesPart>()?.RemoveAbility(skill.ActivatedAbilityID);
                SkillList.Remove(skill);ParentEntity.RemovePart(skill);
            }
        }

        // Purchase serialization is transient; no callbacks may buy recursively.
        [NonSerialized] internal bool PurchaseInProgress;
        public int GetRank(string className) => GetSkill(className)?.EffectiveRank ?? 0;
        public int GetLearnedRank(string className) => GetSkill(className)?.Rank ?? 0;

        // Called only by SkillModifiers after all arithmetic and definitions validate.
        internal void SetBonusRank(string className, int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            var skill = GetSkill(className);
            if (skill == null)
            {
                if (amount == 0) return;
                try
                {
                    if (!AddSkill(className, "temporary-bonus"))
                        throw new InvalidOperationException("Could not grant skill " + className + ".");
                    skill = GetSkill(className);
                    skill.Rank = 0;
                    skill.BonusRank = amount;
                }
                catch
                {
                    RollbackAcquisition(className);
                    throw;
                }
                return;
            }
            int oldBonus = skill.BonusRank;
            skill.BonusRank = amount;
            if (amount == 0 && skill.Rank == 0)
            {
                try { RemoveSkill(skill, "temporary-bonus-ended"); }
                catch { skill.BonusRank = oldBonus; throw; }
            }
        }
        internal bool AdvanceRank(string className,int expectedRank)
        {
            var skill=GetSkill(className);
            if(skill==null||skill.ParentEntity!=ParentEntity||!ParentEntity.Parts.Contains(skill)
                ||skill.Rank!=expectedRank||expectedRank<1||expectedRank>=SkillRanks.Maximum(className))return false;
            skill.Rank=expectedRank+1;
            return true;
        }

        // ── Queries ──────────────────────────────────────────────────────

        /// <summary>
        /// Returns true if the actor owns a skill whose runtime class
        /// matches the given name. Used by purchase gating
        /// (Requires/Exclusion checks in ST.6) and by UI rendering.
        /// </summary>
        public bool HasSkill(string skillClassName)
        {
            if (string.IsNullOrWhiteSpace(skillClassName)) return false;
            for (int i = 0; i < SkillList.Count; i++)
            {
                if (SkillList[i].GetType().Name == skillClassName)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Find an owned skill by its runtime class name; returns null
        /// if not owned.
        /// </summary>
        public BaseSkillPart GetSkill(string skillClassName)
        {
            if (string.IsNullOrWhiteSpace(skillClassName)) return null;
            for (int i = 0; i < SkillList.Count; i++)
            {
                if (SkillList[i].GetType().Name == skillClassName)
                    return SkillList[i];
            }
            return null;
        }

        // ── Helpers ──────────────────────────────────────────────────────

        /// <summary>True if <paramref name="className"/> resolves to a concrete
        /// <see cref="BaseSkillPart"/> that <see cref="AddSkill(string,string)"/> can
        /// instantiate. Lets content validators tell "unknown class" apart from
        /// "already owned" (both return false from AddSkill).</summary>
        public static bool IsKnownSkillClass(string className)
        {
            if (string.IsNullOrWhiteSpace(className)) return false;
            Type type = ResolveSkillType(className);
            return type != null && !type.IsAbstract && typeof(BaseSkillPart).IsAssignableFrom(type);
        }

        private static BaseSkillPart CreateSkillByClassName(string className)
        {
            Type type = ResolveSkillType(className);
            if (type == null) return null;
            if (type.IsAbstract) return null;
            if (!typeof(BaseSkillPart).IsAssignableFrom(type)) return null;

            try
            {
                return (BaseSkillPart)Activator.CreateInstance(type);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Three-tier type-resolution strategy for the string-class
        /// AddSkill overload:
        /// <list type="number">
        ///   <item><c>Type.GetType(className)</c> — handles fully-qualified
        ///         names from mscorlib + the calling assembly.</item>
        ///   <item><c>Type.GetType("CavesOfOoo.Skills." + className)</c> —
        ///         handles unqualified short names per the production
        ///         convention namespace.</item>
        ///   <item>Walk every loaded assembly looking for the type. Required
        ///         because test stubs live in the test assembly (not the
        ///         calling production assembly) and future mod-loaded
        ///         skills will live in mod assemblies. Mirrors the all-
        ///         assembly walk in MutationsPart.CreateMutationByName but
        ///         broader (MutationsPart only searches its own assembly,
        ///         which works for production but breaks for test stubs).</item>
        /// </list>
        /// </summary>
        private static Type ResolveSkillType(string className)
        {
            if (string.IsNullOrWhiteSpace(className)) return null;

            Type t = Type.GetType(className);
            if (t != null) return t;

            t = Type.GetType("CavesOfOoo.Skills." + className);
            if (t != null) return t;

            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                t = asm.GetType(className);
                if (t != null) return t;
            }

            // Last resort: nested-type fallback. Walk every type in every
            // loaded assembly and match by short Name. Required because
            // test stubs nested inside fixture classes (e.g.
            // BuySkillActionTests+SoftCorePower) aren't found by
            // asm.GetType(shortName) — that only finds top-level types.
            // Production content classes are always top-level so this
            // path only matters for tests + future modded skills that
            // ship as nested types. O(N types in domain) — acceptable
            // because it's only hit on miss and only when string-overload
            // AddSkill resolves a name that didn't match a top-level type.
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = asm.GetTypes(); }
                catch { continue; } // Skip assemblies that fail reflection (rare).
                for (int i = 0; i < types.Length; i++)
                {
                    if (types[i].Name == className
                        && !types[i].IsAbstract
                        && typeof(BaseSkillPart).IsAssignableFrom(types[i]))
                    {
                        return types[i];
                    }
                }
            }
            return null;
        }

        private void EmitAddedDiag(BaseSkillPart skill, string source)
        {
            if (!Diag.IsChannelEnabled("skill")) return;
            Diag.Record(
                category: "skill",
                kind: "Added",
                target: ParentEntity,
                payload: new
                {
                    skillClass = skill.GetType().Name,
                    displayName = skill.DisplayName,
                    source = source ?? ""
                });
        }

        private void EmitRemovedDiag(string skillClass, string displayName, string cause)
        {
            if (!Diag.IsChannelEnabled("skill")) return;
            Diag.Record(
                category: "skill",
                kind: "Removed",
                target: ParentEntity,
                payload: new
                {
                    skillClass,
                    displayName,
                    cause = cause ?? ""
                });
        }
    }

    /// <summary>Saved ability debt and preferred binding while its skill is absent.</summary>
    public sealed class DetachedSkillAbilityState
    {
        public string SkillClass;
        public Guid AbilityID;
        public int Slot = -1;
        public int Cooldown;
    }

}
