using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    public sealed partial class TradeServicePart
    {
        public bool AllowDiversion;
        public string AlternateRoadID;
        public int RoadRevision = 1;

        // Both contracts name their exact counters. A second authorized
        // road may change the approach, never the buyer or pickup stance.
        internal FreightCircuit SelectCircuit(CommercialQuote quote, OverworldZoneManager map, EstablishedRoad road, bool pickupOnly = false)
        {
            if (!AllowDiversion)
                return FreightCircuit.Inspect(quote, map, road.Outward, road.Home, ReturnUse, ReturnWeight, pickupOnly);

            long load = (long)HandlingService.GetWeight(quote.Source) * quote.Units;
            if (load <= 0 || load > int.MaxValue) return null;
            EstablishedRoad other = null;
            if (ParentEntity.GetPart<EstablishedRoadPart>() is { } roads
                && roads.TryGet(AlternateRoadID, out var candidate) && candidate.WorldSeed == map.WorldSeed
                && candidate.PolicyVersion == road.PolicyVersion && candidate.Outward[0].Equals(road.Outward[0])
                && candidate.Home[0].Equals(road.Home[0])) other = candidate;
            var there = Choose(road.Outward, other?.Outward, pickupOnly ? 0 : (int)load);
            var back = Choose(road.Home, other?.Home, ReturnWeight);
            if (there == null || back == null) return null;
            return FreightCircuit.Inspect(quote, map, there, back, ReturnUse, ReturnWeight, pickupOnly);

            IReadOnlyList<TravelPoint> Choose(IReadOnlyList<TravelPoint> usual,
                IReadOnlyList<TravelPoint> alternate, int pounds)
            {
                var comparison = new WalkComparison(map, Worker, usual, alternate, usual[usual.Count-1],
                    new WalkRules { ExtraWeight = pounds });
                var choice = comparison.Preferred;
                // Publicly posted hours can break an outward tie. They never
                // waive a refusal, increase exposure or change an agreed stop.
                if (usual == road.Outward && comparison.Usual.Success && comparison.Alternative.Success
                    && comparison.Usual.ExposedVisits == 0 && comparison.Alternative.ExposedVisits == 0
                    && comparison.Usual.Cost == comparison.Alternative.Cost
                    && PlanWatch(usual, WorldClock.CurrentTick, out _) == null
                    && PlanWatch(alternate, WorldClock.CurrentTick, out _) != null) choice = comparison.Alternative;
                if (ParentEntity.GetPart<ShortcutBookPart>() is { } book)
                    foreach (var proven in book.Options(road.ID, RoadRevision, usual == road.Home))
                    {
                        if (!proven[0].Equals(usual[0])) continue;
                        var fresh = new WalkComparison(map, Worker, choice.Steps, proven, usual[usual.Count-1],
                            new WalkRules { ExtraWeight = pounds });
                        if (fresh.Alternative.Success && fresh.Alternative.ExposedVisits == 0
                            && (!choice.Success || choice.ExposedVisits > 0 || fresh.Alternative.Cost < choice.Cost))
                            choice = fresh.Alternative;
                    }
                return choice.Success && choice.ExposedVisits == 0 ? choice.Steps : null;
            }
        }
    }
}
