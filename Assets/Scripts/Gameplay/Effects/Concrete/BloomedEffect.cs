using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// W4.4 (Docs/FELLING-W4-PLAN.md §6) — the Driving Bloom, on a body.
    ///
    /// <para>The Bloom is TERRAIN, not a faction: no dialogue, no rep
    /// track, never funny. A Bloomed creature is being WORN — each turn
    /// the effect pushes a <see cref="BloomGoal"/> onto the bearer's
    /// brain (guarded by HasGoal, the WitnessedEffect.cs:60-93 shape):
    /// attack whatever stands adjacent regardless of faction, otherwise
    /// leave the others and walk toward open ground. The push lives in
    /// OnTurnStart rather than OnApply because _pushedGoal is
    /// deliberately unserialized: goal stacks DO round-trip saves
    /// (SaveSystem serializes them generically — the close-out review
    /// corrected the first draft's claim here), but after a load this
    /// effect cannot identify the restored instance. The HasGoal guard
    /// absorbs the restored goal; Finished() sheds strays post-cure.</para>
    ///
    /// <para><b>R4 — why no TYPE_NEGATIVE (the cure taxonomy).</b> The
    /// cure-all tonic strips by the TYPE_NEGATIVE bit
    /// (CureTonicPart.cs:34), and passive omission is the codebase's ONE
    /// shipped exemption mechanism — UnderTheClothEffect.cs:39,
    /// ScaldingVeil, Hibernating all omit bits deliberately, so in this
    /// codebase TYPE_NEGATIVE already reads "tonic-curable", not "bad
    /// for you". The Bloom is not an ailment a tonic understands: it is
    /// cured ONLY by the Choir's early-stage ritual (the conversation
    /// CureEffect action matches by NAME and ignores type flags, so the
    /// ritual works regardless). Pinned both ways in BloomedEffectTests.</para>
    ///
    /// <para><b>Duration −1</b> — the Choir or death ends this, not the
    /// clock (the UnderTheClothEffect.cs:58 convention).</para>
    ///
    /// <para><b>Eruption (SM-C)</b> hooks OnRemove gated on
    /// LastRemovalCause == CAUSE_OWNER_DIED — effects never receive the
    /// Died event; StatusEffectsPart translates death into removal with
    /// that cause, and a Choir cure arrives as CAUSE_EXTERNAL, so the
    /// same seam separates erupting from being healed.</para>
    /// </summary>
    public class BloomedEffect : Effect
    {
        public override string DisplayName => "Bloomed";

        // R4: TYPE_GENERAL only — see the class docstring.
        public override int GetEffectType() => TYPE_GENERAL;

        // The Choir's color family — the bearer reads as the Bloom's.
        public override string GetRenderColorOverride() => "&m";

        /// <summary>SM-F — every this-many turns, a player bearer is
        /// walked one step (players cannot be goal-driven: TurnManager
        /// never fires TakeTurn on them). NPC bearers use the goal.</summary>
        public const int BLOOM_STRIDE = 5;

        /// <summary>Turns the Bloom has been worn by a bearer the goal
        /// system cannot drive (the player). Public so the stride phase
        /// rides the save — reloading is not a free reset.</summary>
        public int TurnsWorn;

        // The goal this effect pushed; OnRemove surgically removes
        // exactly this instance (WitnessedEffect shape). Private on
        // purpose: not serialized, rebuilt by OnTurnStart after load.
        private BloomGoal _pushedGoal;

        public BloomedEffect()
        {
            Duration = -1;
        }

        /// <summary>Choir-iron worn against the skin gives spores nothing to take hold of.</summary>
        public override bool CanBeAppliedTo(Entity target) => MaterialTraits.SporeWard(target) == null;

        public override void OnApply(Entity target)
        {
            if (target == null) return;
            // Voice gate: terrain-grade, never funny — and R9d-backed:
            // the goal below actually walks the bearer there.
            ReportOnset(target, target.GetDisplayName() + " turns toward the open ground.");
        }

        public override void OnTurnStart(Entity target)
        {
            if (target == null) return;
            var brain = target.GetPart<BrainPart>();
            // Close-out 🔴 #1: the REAL player inherits Creature and so
            // HAS a BrainPart — but TurnManager never fires TakeTurn on
            // Player-tagged actors and BrainPart skips them, so a goal
            // pushed onto the player's brain is dead weight and a lying
            // diag record. The gate is the Player tag (the same gate
            // BrainPart itself uses), not brain-null.
            if (brain != null && !target.HasTag("Player"))
            {
                if (brain.HasGoal<BloomGoal>()) return;
                _pushedGoal = new BloomGoal();
                brain.PushGoal(_pushedGoal);
                if (Diag.IsChannelEnabled("effect"))
                    Diag.Record("effect", "BloomCompelled", target, null,
                        new { blueprintName = target.BlueprintName,
                              hp = target.GetStatValue("Hitpoints", -1),
                              stride = false });
                return;
            }
            if (!target.HasTag("Player")) return; // brainless non-player: inert

            // SM-F — the player path. TurnManager never fires TakeTurn
            // on players and BrainPart skips them, so the goal system
            // cannot drive this bearer. Instead the effect itself walks
            // them one step every BLOOM_STRIDE turns, with the goal's
            // own priorities minus the attack: away from company, else
            // toward open ground. The message speaks only when the step
            // actually landed (R9d — text backed by mechanics).
            TurnsWorn++;
            if (TurnsWorn % BLOOM_STRIDE != 0) return;
            var zone = SettlementRuntime.ActiveZone;
            if (zone == null) return;
            var pos = zone.GetEntityPosition(target);
            if (pos.x < 0) return;

            bool walked = false;
            var near = BloomGoal.NearestCreature(zone, target, pos.x, pos.y,
                BloomGoal.NoticeRadius);
            if (near != null)
            {
                var theirs = zone.GetEntityPosition(near);
                walked = AIHelpers.TryStepAway(target, zone, pos.x, pos.y,
                    theirs.x, theirs.y);
            }
            else
            {
                var open = AIHelpers.FindNearestCellWhere(zone, pos.x, pos.y,
                    c => BloomGoal.IsOpenGround(zone, c), maxRadius: 12);
                if (open.HasValue && (open.Value.x != pos.x || open.Value.y != pos.y))
                    walked = AIHelpers.TryStepToward(target, zone, pos.x, pos.y,
                        open.Value.x, open.Value.y);
            }

            if (walked)
            {
                MessageLog.Add("Your legs decide.");
                if (Diag.IsChannelEnabled("effect"))
                    Diag.Record("effect", "BloomCompelled", target, null,
                        new { blueprintName = target.BlueprintName,
                              stride = true, turnsWorn = TurnsWorn });
            }
            else if (Diag.IsChannelEnabled("effect"))
            {
                // A gate that rejects names itself: the stride came due
                // and found no step (walled in, or nothing to walk from).
                Diag.Record("effect", "BloomStrideBlocked", target, null,
                    new { reason = "no_step", turnsWorn = TurnsWorn });
            }
        }

        public override void OnRemove(Entity target)
        {
            // SM-C — eruption. Effects never receive the Died event;
            // StatusEffectsPart translates death into
            // RemoveAllEffects(CAUSE_OWNER_DIED), so the cause gate IS
            // the death gate — a Choir cure arrives as CAUSE_EXTERNAL
            // and must not open the body (pinned both ways). The zone
            // resolve mirrors BurnOffGasPart (TakeDamage carries no
            // Zone either); the cell is still resolvable because
            // StatusEffectsPart sits at Parts[0] — removal runs before
            // CorpsePart's corpse AND before zone.RemoveEntity, so the
            // corpse spawns INTO the spores.
            if (LastRemovalCause == CAUSE_OWNER_DIED)
                Erupt(target);

            if (_pushedGoal == null) return;
            target?.GetPart<BrainPart>()?.RemoveGoal(_pushedGoal);
            _pushedGoal = null;
        }

        /// <summary>Close-out 🔴 #3: every shipped bloom-spores source
        /// was level 1, and ComputeTakeChance(1, Toughness 18 — the
        /// shipped player statline) is exactly 0: the infection path
        /// was arithmetic-dead. A corpse burst is CONCENTRATED — level
        /// 2 takes a shipped body at 9%. The level-1 immunity floor
        /// stays pinned (weak wisps remain beneath a hard body's
        /// notice).</summary>
        public const int ERUPT_GAS_LEVEL = 2;

        private static void Erupt(Entity target)
        {
            if (target == null) return;
            var zone = SettlementRuntime.ActiveZone;
            if (zone == null)
            {
                if (Diag.IsChannelEnabled("effect"))
                    Diag.Record("effect", "BloomEruptSkipped", target, null,
                        new { reason = "NoActiveZone" });
                return;
            }
            var pos = zone.GetEntityPosition(target);
            if (pos.x < 0)
            {
                if (Diag.IsChannelEnabled("effect"))
                    Diag.Record("effect", "BloomEruptSkipped", target, null,
                        new { reason = "NotInZone" });
                return;
            }

            var gas = GasFactory.SpawnGas(zone, pos.x, pos.y, "bloom-spores",
                level: ERUPT_GAS_LEVEL, creator: target);
            // Voice gate: terrain-grade. The line only speaks when the
            // spores are real (R9d).
            if (gas != null)
                MessageLog.Add(target.GetDisplayName() + " opens.");
            if (Diag.IsChannelEnabled("effect"))
                Diag.Record("effect", "BloomErupted", target, gas,
                    new { blueprintName = target.BlueprintName,
                          x = pos.x, y = pos.y, spawned = gas != null });
        }

        public override bool OnStack(Effect incoming)
        {
            // Already taken. A second Bloom changes nothing — there is
            // no "more worn".
            return true;
        }
    }
}
