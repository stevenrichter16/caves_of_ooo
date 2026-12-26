using System;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Has ground of its own and does not hunt far beyond it (Docs/SYSTEMIC-DEPTH.md §S52). Whoever leaves is seen off and no more; whoever comes back is met again. Hurt from outside, it
    /// comes out after them.
    /// </summary>
    public sealed class KeepsPostPart : HabitPart
    {
        public override string Name => "KeepsPost";

        /// <summary>How far its ground reaches from where it started.</summary>
        public int Beat = 6;
        public int Held;

        internal override string Habit => "post";
        internal override void HuntBegan() => Held = 0;

        protected override bool Act(KillGoal hunt, Entity quarry, Zone zone, Cell at, Random rng, int gap)
        {
            var home = ParentEntity.GetPart<BrainPart>();
            if (gap <= 1 || !home.HasStartingCell || AIHelpers.ChebyshevDistance(home.StartingCellX, home.StartingCellY, hunt.LastSeenX, hunt.LastSeenY) <= Beat) { Held = 0; return false; }
            if (Hurt) { if (Held > 0) Say("leaves its ground to come after " + Whom(quarry) + "."); Held = 0; return false; }
            if (++Held == 2) Show("KeptPost", quarry, zone);
            if (at.X != home.StartingCellX || at.Y != home.StartingCellY)
                AIHelpers.TryApproachWithPathfinding(ParentEntity, zone, at.X, at.Y, home.StartingCellX, home.StartingCellY);
            return true;
        }

        internal override string Posture(Zone zone) => Held > 0 && Hunting ? "Keeping to its own ground." : null;
    }
}
