namespace CavesOfOoo.Core
{
    /// <summary>
    /// WSP2.1 — ShatterArmor: armor crumbles for the duration, reducing
    /// the wearer's effective AV. Applied passively by
    /// <see cref="Skills.Cudgel_ShatteringBlows"/> on Cudgel hits.
    ///
    /// <para>Mechanic: while owned, <see cref="CombatSystem.GetAV"/>
    /// subtracts <see cref="AV_REDUCTION"/> from the defender's
    /// effective AV. Multiple stacks add their reductions linearly
    /// (worst case armor goes to 0 — the GetAV hook clamps to non-negative).
    /// Mirrors Qud's ShatterArmor magnitude-based AV decay; CoO uses a
    /// fixed-amount-per-stack since CoO doesn't have Qud's per-armor
    /// shatter-points accumulation system.</para>
    ///
    /// <para>Stacks: <see cref="OnStack"/> extends duration AND
    /// accumulates per-stack reduction via the <see cref="StackCount"/>
    /// counter. <c>GetAV</c> reads <c>AV_REDUCTION * StackCount</c>.</para>
    /// </summary>
    public class ShatterArmorEffect : Effect
    {
        public override string DisplayName => "armor penalty";

        // WSP6.16 — TYPE_NEGATIVE backfill (see AcidicEffect.cs).
        public override int GetEffectType() => TYPE_GENERAL | TYPE_NEGATIVE;

        /// <summary>AV reduction PER STACK. Fixed CoO value (Qud uses
        /// per-armor magnitude pools).</summary>
        public const int AV_REDUCTION = 2;

        /// <summary>How many ShatterArmor effects have been stacked
        /// onto this one. Drives the AV reduction in GetAV.</summary>
        public int StackCount = 1;

        public ShatterArmorEffect(int duration = 4)
        {
            Duration = duration;
        }

        // OnApply runs before insertion and OnStack before changing the
        // existing penalty. Both can report the actual loss at hit locations.
        private static void ReportChange(Entity target, int stacks, int turns, bool extending)
        {
            if (!MessageLog.CanObserve(target)) return;
            var (low, high) = CombatSystem.HitArmorRange(target);
            int loss = System.Math.Min(high, AV_REDUCTION * stacks);
            var cell = target.SpatialZone?.GetEntityCell(target);
            string who = MessageLog.LandingName(target, cell) ?? target.GetDisplayName();
            string time = turns == 1 ? "1 turn" : turns + " turns";
            string change = loss == 0
                ? " is already at 0 AV. Armor penalty lasts " + time + "."
                : " loses " + (low < loss ? "up to " : "") + loss
                    + (extending ? " more AV" : " AV") + " for " + time + ".";
            ReportObservedOnset(target, who + change);
        }

        public override void OnApply(Entity target) => ReportChange(target, StackCount, Duration, false);

        public override void OnRemove(Entity target)
        {
            ReportObservedRemoval(target, target.GetDisplayName() + "'s armor penalty ends.");
        }

        public override bool OnStack(Effect incoming)
        {
            if (incoming is not ShatterArmorEffect shatter) return false;
            ReportChange(Owner, shatter.StackCount, Duration + shatter.Duration, true);
            Duration += shatter.Duration;
            StackCount += shatter.StackCount;
            return true;
        }

        public override string GetRenderColorOverride() => "&K";
    }
}
