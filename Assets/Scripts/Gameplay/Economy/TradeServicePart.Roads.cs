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
                if (choice.Success) return choice.ExposedVisits == 0 ? choice.Steps : null;
                return comparison.Usual.Refusal == WalkRefusal.NoPath
                    ? AroundNotice(map, usual, pounds) : null;
            }
        }

        // Older towns may have posted a solid public document in a freight lane.
        // Only a service permitted to divert gets a short local reconnect. Keep
        // both counters, every crossing and the public course itself unchanged.
        IReadOnlyList<TravelPoint> AroundNotice(OverworldZoneManager map, IReadOnlyList<TravelPoint> path, int pounds)
        {
            bool Posted(TravelPoint p)
            {
                if (p.Level != WalkLevel.Ground || !map.CachedZones.TryGetValue(p.ZoneID, out var zone)
                    || zone?.GetCell(p.X, p.Y) is not { } cell) return false;
                foreach (var item in cell.Objects)
                    if (item.ID?.StartsWith("concern:", System.StringComparison.Ordinal) == true
                        && item.HasPart<ReadableDocumentPart>()
                        && item.GetPart<PhysicsPart>() is { Solid: true, Takeable: false }) return true;
                return false;
            }

            int first = 1;
            while (first < path.Count-1 && !Posted(path[first])) first++;
            if (first >= path.Count-1) return null;
            int last = first;
            while (last < path.Count && Posted(path[last])) last++;
            int span = last - first + 1;
            if (last >= path.Count || span > JourneyPart.ReconnectSpan) return null;
            var start = path[first-1];
            var end = path[last];
            for (int i = first-1; i <= last; i++)
                if (path[i].ZoneID != start.ZoneID || path[i].Level != WalkLevel.Ground) return null;

            // Stay within one square of this stretch. A closed crossing, wall
            // around the lane or unsafe approach must still stop the booking.
            bool Alongside(TravelPoint a, TravelPoint b)
            {
                for (int i = first-1; i <= last; i++)
                    if (System.Math.Abs(b.X-path[i].X) + System.Math.Abs(b.Y-path[i].Y) <= 1) return true;
                return false;
            }
            var rules = new WalkRules { ExtraWeight = pounds, MayTraverse = Alongside };
            var link = TravelPlanner.Plan(map, Worker, new[] { start.ZoneID }, new[] { start }, new[] { end }, rules);
            if (!link.Success || link.ExposedVisits != 0 || link.Steps.Count > span + 1 + JourneyPart.ReconnectAllowance) return null;
            var joined = new List<TravelPoint>(path);
            joined.RemoveRange(first-1, span + 1);
            joined.InsertRange(first-1, link.Steps);
            var checkedWalk = new WalkComparison(map, Worker, joined, null, path[path.Count-1],
                new WalkRules { ExtraWeight = pounds }).Usual;
            return checkedWalk.Success && checkedWalk.ExposedVisits == 0 ? checkedWalk.Steps : null;
        }
    }
}
