using System;

namespace CavesOfOoo.Core
{
    /// <summary>A bounded movement cost on passable ground. Liquid, damage and obstruction
    /// remain the responsibility of their own rules.</summary>
    public sealed class WalkingFootingPart : Part, IDescribeState
    {
        public override string Name => "WalkingFooting";
        public int ExtraStepEnergy;
        public bool RainOnly;

        internal int StepSurcharge => RainOnly && !Weather.Raining ? 0 : Math.Clamp(ExtraStepEnergy, 0, TurnManager.ActionThreshold);
        private RegionalWeather.Observation Weather => RegionalWeather.Current(ParentEntity?.SpatialZone,
            WorldClock.CurrentTick, RegionalWeather.PolicyVersion);

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 30;
        public string DescribeState(DescribeContext context)
        {
            var owner = ParentEntity;
            var zone = owner?.SpatialZone;
            if (!RainOnly || owner == null || context?.Owner != owner || context.Zone != null && context.Zone != zone
                || owner.GetPart<WalkingFootingPart>() != this || !owner.HasTag("Terrain")
                || !WorldResourceActions.Ground(owner, zone) || ExtraStepEnergy <= 0)
                return null;
            var weather = Weather;
            if (!weather.Valid) return null;
            if (!weather.Raining) return "The peat is firm in fair weather. You can walk at your usual pace.";
            return StepSurcharge == TurnManager.ActionThreshold / 2
                ? "Rain has softened the peat. Each step here costs half a stride extra."
                : "Rain has softened the peat. Each step here takes more effort.";
        }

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
