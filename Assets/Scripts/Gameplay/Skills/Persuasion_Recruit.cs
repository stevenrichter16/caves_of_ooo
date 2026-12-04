using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Skills
{
    /// <summary>
    /// Followers F.2.3 — Persuasion_Recruit active ability. Player-owned
    /// skill that recruits an adjacent NPC into the player's party.
    ///
    /// <para><b>Qud parity:</b> mirrors <c>Persuasion_Proselytize</c>
    /// (<c>/Users/steven/qud-decompiled-project/XRL.World.Parts.Skill/Persuasion_Proselytize.cs</c>).
    /// CoO simplifications versus Qud:
    /// <list type="bullet">
    ///   <item>Roll is <c>d20 + Ego-mod</c> vs <c>DC = 10 + max(target.Level - attacker.Level, 0)</c>
    ///         instead of Qud's <c>MentalAttack</c> penetration roll (no MA stat in CoO).</item>
    ///   <item>Over-recruit denied outright (Veto #5) instead of Qud's
    ///         +1 DC stack; F.5+ will revisit when multiple recruitment
    ///         paths land.</item>
    ///   <item>Hostile target denied outright (Veto #7); Qud doesn't gate
    ///         on hostility, relying on combat/conversation possibility
    ///         instead. CoO design choice: stops spam-recruit during
    ///         combat.</item>
    /// </list>
    /// </para>
    ///
    /// <para><b>Mechanic:</b> activated ability, 25-turn cooldown,
    /// adjacent-cell targeting. The 8-veto chain (from FOLLOWERS-F2.md
    /// Lockdown #2) is evaluated in order; each veto emits
    /// <c>skill/SkillRejected reason=&lt;tag&gt;</c> and bails. If all
    /// vetos clear, rolls <c>d20 + StatUtils.GetModifier(actor, "Ego")</c>
    /// against the dynamic DC. On success, applies
    /// <see cref="RecruitedEffect"/> (which installs the leader link
    /// via F.1.2's <c>SetPartyLeader</c> and pushes a FollowLeaderGoal
    /// via F.1.5). On roll failure, emits
    /// <c>SkillRejected reason=roll_failed</c> with the roll + DC in the
    /// payload (the verification flow per CLAUDE.md Observability).</para>
    ///
    /// <para><b>Forgive contract:</b> re-uses F.1.2's
    /// <c>BrainPart.SetPartyLeader</c> Forgive step (clears recruiter
    /// from target's PersonalEnemies). Veto #8 deliberately fires
    /// BEFORE the roll, so a target with an ACTIVE personal grudge
    /// can't be coerce-converted by a single skill cast.</para>
    /// </summary>
    public class Persuasion_Recruit : BaseSkillPart
    {
        public override string Name => nameof(Persuasion_Recruit);
        public override string DisplayName => "Recruit";

        /// <summary>Direct Qud parity — `Persuasion_Proselytize.COOLDOWN = 25`.</summary>
        public const int COOLDOWN = 25;

        /// <summary>Base DC for the contested Ego-vs-Level roll. TTRPG-
        /// standard moderate DC; an Ego-16 character (modifier 0) needs
        /// d20 ≥ 10 vs a same-level target = coinflip baseline.</summary>
        public const int BASE_DC = 10;

        /// <summary>Slot contribution per F.3.2 — owning Persuasion_Recruit
        /// grants +1 "Recruit" companion slot. Bumped by the
        /// <see cref="GetCompanionLimitEvent"/> query.</summary>
        public const int RECRUIT_SLOT_BUMP = 1;

        /// <summary>
        /// F.3.2 — listen for <see cref="GetCompanionLimitEvent"/> and
        /// bump the "Recruit" limit by 1. Idiomatic CoO event-dispatch:
        /// Part.HandleEvent is called for every event fired on the parent
        /// entity (see Entity.FireEvent). We check the ID and means,
        /// modify the running limit, and return true to let other
        /// listeners (future items, other skills) also contribute.
        ///
        /// <para><b>Qud-parity note (post-F.3-audit-pass-2 Finding #2):</b>
        /// Qud's Persuasion_Proselytize.HandleEvent has two extra guards
        /// beyond the means check — <c>E.Actor == ParentObject</c> and
        /// <c>ActivatedAbilityID != Guid.Empty</c>. CoO omits both:</para>
        /// <list type="bullet">
        ///   <item>The actor-match guard is unnecessary in CoO because
        ///         <c>actor.FireEvent(e)</c> only dispatches to the
        ///         actor's OWN Parts (no cross-entity event cascade).
        ///         If this Part receives the event, the actor IS the
        ///         parent by construction.</item>
        ///   <item>The ability-ID guard is unnecessary in CoO because
        ///         CoO's <c>SkillsPart.RemoveSkill</c> detaches the
        ///         Part entirely on removal — a detached Part doesn't
        ///         receive events. Qud's pattern keeps the Part attached
        ///         and uses the Guid as a "registered?" flag.</item>
        /// </list>
        /// </summary>
        public override bool HandleEvent(GameEvent e)
        {
            if (e != null && e.ID == GetCompanionLimitEvent.EVENT_ID)
            {
                string means = e.GetStringParameter(GetCompanionLimitEvent.PARAM_MEANS);
                if (means == GetCompanionLimitEvent.MEANS_RECRUIT)
                {
                    int current = e.GetIntParameter(GetCompanionLimitEvent.PARAM_LIMIT);
                    e.SetParameter(GetCompanionLimitEvent.PARAM_LIMIT,
                        current + RECRUIT_SLOT_BUMP);
                }
            }
            return base.HandleEvent(e);
        }

        public override ActivatedAbilitySpec DeclareActivatedAbility(Entity actor)
        {
            return new ActivatedAbilitySpec
            {
                DisplayName = DisplayName,
                Command = "CommandRecruit",
                Class = "Persuasion",
                TargetingMode = AbilityTargetingMode.AdjacentCell,
                Range = 1,
                Cooldown = COOLDOWN,
            };
        }

        public override bool OnCommand(SkillEventContext ctx)
        {
            // Veto #1 — null context (defense-in-depth; should be unreachable
            // via normal dispatch, but caught by EmitSkillRejectedDiag's
            // own null-safety so a malformed call doesn't NRE).
            if (ctx == null || ctx.Attacker == null || ctx.Rng == null || ctx.Zone == null)
            {
                EmitSkillRejectedDiag(ctx, "null_context");
                return false;
            }
            var actor = ctx.Attacker;

            // Veto #2 — no adjacent target.
            var target = SkillCombatHelpers.FindAdjacentSkillTarget(actor, ctx.Zone, ctx.TargetCell, out _);
            if (target == null)
            {
                return DeclineWithoutAttempt(ctx, "no_target", "There is no one there to invite.");
            }

            // Veto #3 — self (defense-in-depth; FindAdjacentCleaveTarget
            // excludes the actor itself, but defense-in-depth for future
            // code paths that might bypass the adjacency picker).
            if (target == actor)
            {
                return DeclineWithoutAttempt(ctx, "self_target", "Choose someone beside you to invite.");
            }

            // Veto #4 — target has no Brain (creature without AI; can't be
            // a follower).
            var brain = target.GetPart<BrainPart>();
            if (brain == null)
            {
                return DeclineWithoutAttempt(ctx, "target_no_brain", target.GetDisplayName() + " cannot answer an invitation.");
            }

            // Veto #5 — already recruited by anyone. F.2 v1 simplification:
            // Qud allows over-recruit with +1 DC stack; CoO denies outright
            // until multiple recruitment paths exist (F.5+).
            if (target.GetEffect<RecruitedEffect>() != null)
            {
                return DeclineWithoutAttempt(ctx, "already_recruited", target.GetDisplayName() + (brain.PartyLeader == actor ? " is already travelling with you." : " has already joined another party."));
            }

            // Veto #6 — already following someone else (PartyLeader set
            // bypassing the Effect path — e.g. via direct SetPartyLeader
            // from a test, mutation, or future faction-allegiance code).
            if (brain.PartyLeader != null && brain.PartyLeader != actor)
            {
                return DeclineWithoutAttempt(ctx, "follows_another", target.GetDisplayName() + " already follows someone else.");
            }

            // Veto #7 — target is hostile (faction or personal grudge,
            // either direction). F.1.4's FactionManager.GetFeeling
            // checks BOTH actor->target AND target->actor PersonalEnemies
            // BEFORE any other gate (FactionManager.cs:187-192) and
            // returns -100 unconditionally on either grudge — that's
            // strictly stronger than HOSTILE_THRESHOLD (-10), so this
            // veto already covers the personal-grudge case.
            //
            // Earlier F.2.1 plan listed a separate Veto #8 "personal_grudge"
            // here for defense-in-depth, but post-F.2.7 audit (Finding #3)
            // confirmed it was unreachable dead code: GetFeeling never
            // returns > HOSTILE_THRESHOLD when EITHER side has a grudge,
            // so #7 always fires first.
            //
            // W2 close-out: UNFLOORED, deliberately. The plain GetFeeling
            // floors would-be-hostile people to 0 while the actor is under
            // the cloth (UnderTheClothEffect) — correct for combat, but a
            // truce-floored raider would sail through this veto and stay
            // recruited after the third day. Recruitment asks what the
            // target actually feels, not whether it may swing right now.
            if (FactionManager.GetFeelingUnfloored(target, actor) <= FactionManager.HOSTILE_THRESHOLD)
            {
                return DeclineWithoutAttempt(ctx, "target_hostile", target.GetDisplayName() + " is too hostile to hear an invitation.");
            }

            // Veto #8 — at companion limit. F.3.3 enforcement. Counts
            // only followers with a RecruitedEffect installed by THIS
            // actor (the "Recruit"-means filter — see
            // GetCompanionLimitEvent.MEANS_RECRUIT). Other PartyMembers
            // added via direct SetPartyLeader (faction allegiance, F.5+
            // Beguile, etc.) don't count toward this means' slot pool.
            //
            // Post-audit fix (Finding #7): clamp limit to ≥0. Defends
            // against a buggy listener returning a negative value via
            // SetParameter — without the clamp, currentRecruits=0 >=
            // limit=-1 would always fire the veto silently.
            int currentRecruits = CountRecruitedFollowers(actor);
            int limit = System.Math.Max(0, GetCompanionLimitEvent.GetFor(
                actor, GetCompanionLimitEvent.MEANS_RECRUIT, baseLimit: 0));
            if (currentRecruits >= limit)
            {
                return DeclineWithoutAttempt(ctx, "at_companion_limit", "Your companion slots are full. Dismiss a recruit to make room.");
            }

            // Roll: d20 + StatUtils.GetModifier(actor, "Ego")
            //   vs DC = BASE_DC + max(target.Level - actor.Level, 0)
            int d20 = ctx.Rng.Next(1, 21); // [1, 20]
            int egoMod = StatUtils.GetModifier(actor, "Ego");
            int roll = d20 + egoMod;
            int targetLevel = target.GetStatValue("Level", 1);
            int actorLevel = actor.GetStatValue("Level", 1);
            int dc = BASE_DC + System.Math.Max(targetLevel - actorLevel, 0);

            if (roll < dc)
            {
                // Roll failure — record the payload so diag_query can
                // surface "why didn't recruit succeed?" with the actual
                // numbers, per CLAUDE.md Observability.
                if (Diag.IsChannelEnabled("skill"))
                {
                    Diag.Record(
                        category: "skill",
                        kind: "SkillRejected",
                        actor: actor,
                        target: target,
                        payload: new
                        {
                            skillClass = nameof(Persuasion_Recruit),
                            displayName = DisplayName,
                            reason = "roll_failed",
                            d20 = d20,
                            egoMod = egoMod,
                            roll = roll,
                            dc = dc,
                            actorLevel = actorLevel,
                            targetLevel = targetLevel
                        });
                }
                if (actor.HasTag("Player"))
                    MessageLog.Add(target.GetDisplayName() + " hears you out and declines. Recruit goes on cooldown.");
                else
                    MessageLog.Add(target.GetDisplayName() + " is unconvinced.");
                // A FAILED roll is still a real attempt — the gamble must
                // cost the cooldown, or the player just retries each turn.
                return true;
            }

            // Success — apply the effect. RecruitedEffect.OnApply handles
            // the rest (SetPartyLeader, FollowLeaderGoal push, Forgive).
            target.ApplyEffect(new RecruitedEffect(actor), source: actor, zone: ctx.Zone);

            if (Diag.IsChannelEnabled("skill"))
            {
                Diag.Record(
                    category: "skill",
                    kind: "Recruited",
                    actor: actor,
                    target: target,
                    payload: new
                    {
                        skillClass = nameof(Persuasion_Recruit),
                        d20 = d20,
                        egoMod = egoMod,
                        roll = roll,
                        dc = dc
                    });
            }
        
            return true;
        }

        private bool DeclineWithoutAttempt(SkillEventContext ctx, string reason, string message)
        {
            EmitSkillRejectedDiag(ctx, reason);
            if (ctx.Attacker.HasTag("Player"))
                MessageLog.Add(message + " No turn spent. Recruit is ready.");
            return false;
        }

        /// <summary>
        /// F.3.3 — count the actor's currently-Recruit'd followers. Walks
        /// <see cref="BrainPart.PartyMembers"/> and filters to entities
        /// that hold a <see cref="RecruitedEffect"/> with this actor as
        /// the recruiter. Other PartyMembers (added via direct
        /// <see cref="BrainPart.SetPartyLeader"/> from faction allegiance,
        /// future Beguile path, etc.) are excluded — they don't consume
        /// "Recruit"-means slots.
        /// </summary>
        private static int CountRecruitedFollowers(Entity actor)
        {
            var brain = actor?.GetPart<BrainPart>();
            if (brain?.PartyMembers == null) return 0;
            // Post-audit fix (Finding #6): snapshot the HashSet before
            // iterating. Defense-in-depth against any future code path
            // where GetEffect<>() or a nested HandleEvent could mutate
            // PartyMembers mid-loop (would throw InvalidOperationException
            // on the foreach). The TransitPartyMembers helper in F.2.7
            // uses the same snapshot pattern for the same reason.
            var snapshot = new System.Collections.Generic.List<Entity>(brain.PartyMembers);
            int n = 0;
            for (int i = 0; i < snapshot.Count; i++)
            {
                var member = snapshot[i];
                if (member == null) continue;
                var effect = member.GetEffect<RecruitedEffect>();
                if (effect != null && effect.Recruiter == actor) n++;
            }
            return n;
        }
    }
}
