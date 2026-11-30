using System;

namespace CavesOfOoo.Core
{
    /// <summary>A bounded movement cost on passable ground. Liquid, damage and obstruction
    /// remain the responsibility of their own rules.</summary>
    public sealed class WalkingFootingPart : Part
    {
        public override string Name => "WalkingFooting";
        public int ExtraStepEnergy;

        internal int StepSurcharge => Math.Clamp(ExtraStepEnergy, 0, TurnManager.ActionThreshold);

        internal static int EntrySurcharge(Cell cell, bool disclosedOnly = false)
        {
            var zone = cell.ParentZone;
            if (zone == null || !ReferenceEquals(zone.GetCell(cell.X, cell.Y), cell)
                || (disclosedOnly && (!cell.IsVisible || !cell.Explored))) return 0;

            int cost = 0;
            foreach (var owner in cell.Objects)
            {
                var footing = owner.GetPart<WalkingFootingPart>();
                if (footing?.ParentEntity != owner || !owner.HasTag("Terrain")
                    || zone.GetEntityCell(owner) != cell) continue;
                bool matches = disclosedOnly ? WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)
                    : WorldResourceActions.Ground(owner, zone);
                if (!matches) continue;
                cost = Math.Max(cost, footing.StepSurcharge);
            }
            return cost;
        }
    }
}
