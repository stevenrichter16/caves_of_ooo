using System;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Bites, is out of reach again on its next turn, and comes back in with another bite (Docs/SYSTEMIC-DEPTH.md §S52). It can be hit on every other turn, or on all of them where it has
    /// nowhere to go.
    /// </summary>
    public sealed class FlitsPart : HabitPart
    {
        public override string Name => "Flits";

        /// <summary>Has bitten and not yet moved off; has moved off and not yet come back.</summary>
        public bool Bitten, Away;

        internal override string Habit => "flits";
        internal override void HuntBegan() => Bitten = Away = false;

        protected override bool Act(KillGoal hunt, Entity quarry, Zone zone, Cell at, Random rng, int gap)
        {
            bool bitten = Bitten, away = Away; Bitten = Away = false;
            if (gap > 1)
            {
                if (!away || gap != 2 || !AIHelpers.TryApproachWithPathfinding(ParentEntity, zone, at.X, at.Y, hunt.LastSeenX, hunt.LastSeenY)) return false;
                if (SpatialQuery.Distance(zone, ParentEntity, quarry) > 1) return true;
            }
            else if (bitten && AIHelpers.TryStepAway(ParentEntity, zone, at.X, at.Y, hunt.LastSeenX, hunt.LastSeenY)) { Away = true; Show("Flitted", quarry, zone); return true; }
            Bitten = true; CombatSystem.PerformMeleeAttack(ParentEntity, quarry, zone, rng); return true;
        }
    }
}
