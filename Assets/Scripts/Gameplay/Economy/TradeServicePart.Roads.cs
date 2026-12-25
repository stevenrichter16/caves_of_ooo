using System.Collections.Generic;
using System.Linq;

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
                return choice.Success && choice.ExposedVisits == 0
                    ? choice.Steps : TryClearBends(map, usual, pounds);
            }
        }

        // A single bystander on the far leg can otherwise close a line for
        // days. Try the other side of a bend within the same street. Keep
        // both endpoints and every crossing. A bend costs no extra steps.
        // A fixed notice in an older street can require stepping out and back.
        IReadOnlyList<TravelPoint> TryClearBends(OverworldZoneManager map,
            IReadOnlyList<TravelPoint> posted, int pounds)
        {
            var rules = new WalkRules { ExtraWeight = pounds };
            if (posted == null || posted.Count < 3 || posted.Count > EstablishedRoad.MaxSteps
                || !TravelGround.Eligible(Worker, rules)) return null;
            TravelGround field = null;
            TravelPoint[] walk = null;
            int changes = 0;
            for (int i = 0; i < posted.Count; i++)
            {
                var point = posted[i];
                if (!TravelGround.ValidCell(point) || !map.CachedZones.TryGetValue(point.ZoneID, out var zone))
                    return null;
                if (i > 0 && !TravelPassage.Individual(Worker, posted[i-1], point, zone)) return null;
                if (field?.ID != point.ZoneID) field = new TravelGround(map, point.ZoneID, Worker, rules);
                var surface = field.Read(point, false);
                if (surface.Passable && surface.Risk == WalkRisk.Clear) continue;
                if (++changes > 2 || i == 0 || i == posted.Count - 1
                    || posted[i-1].ZoneID != point.ZoneID || posted[i+1].ZoneID != point.ZoneID) return null;

                // Identify the obstruction without granting entry to its square.
                if (!surface.Passable)
                {
                    var person = zone.GetCell(point.X, point.Y).Occupants
                        .FirstOrDefault(e => e != Worker && e.HasTag("Creature"));
                    if (person == null)
                    {
                        // A single local bypass on an otherwise clear leg.
                        if (changes != 1) return null;
                        walk = BesidePosting(map, posted, i, zone, field, rules);
                        break;
                    }
                    if (person.HasTag("Player") || !LocalGatheringClaims.Alive(person)) return null;
                    surface = field.Read(point, false, person);
                }
                if (!surface.Passable || surface.Risk == WalkRisk.Immediate) return null;

                int start = i > 1 && posted[i-2].ZoneID == point.ZoneID ? i - 2 : i - 1;
                int end = i + 2 < posted.Count && posted[i+2].ZoneID == point.ZoneID ? i + 2 : i + 1;
                var turn = TravelPlanner.Plan(map, Worker, new[] { point.ZoneID },
                    new[] { posted[start] }, new[] { posted[end] }, rules);
                if (!turn.Success || turn.ExposedVisits != 0 || turn.Steps.Count != end - start + 1) return null;
                walk ??= posted.ToArray();
                for (int j = start + 1; j < end; j++)
                {
                    var next = turn.Steps[j - start];
                    if (AIHelpers.ChebyshevDistance(posted[j].X, posted[j].Y, next.X, next.Y) > 1) return null;
                    walk[j] = next;
                }
            }
            if (walk == null) return null;
            // Inspect both joins and all earlier changes as one walk. Normal
            // load, passage and booking checks still follow in FreightCircuit.
            var final = new WalkComparison(map, Worker, walk, null, posted[posted.Count-1], rules).Usual;
            return final.Success && final.ExposedVisits == 0 ? final.Steps : null;
        }

        // Walk around at most two adjacent originals. A player, wall or other
        // obstacle on the same square still closes the street. No change to
        // the signed road, the document or the commission's time allowance.
        TravelPoint[] BesidePosting(OverworldZoneManager map, IReadOnlyList<TravelPoint> posted,
            int first, Zone zone, TravelGround field, WalkRules rules)
        {
            bool Notice(TravelPoint point)
            {
                if (!TravelGround.ValidCell(point) || point.ZoneID != zone.ZoneID) return false;
                var page = zone.GetCell(point.X, point.Y).Occupants.FirstOrDefault(Concerns.ConcernWorld.FixedPosting);
                if (page == null || page.HasEffect<BurningEffect>() || page.GetPart<ThermalPart>()?.IsAflame == true)
                    return false;
                var ground = field.Read(point, false, page);
                return ground.Passable && ground.Risk == WalkRisk.Clear;
            }

            if (!Notice(posted[first])) return null;
            int before = first - 1, after = first + 1;
            if (Notice(posted[after])) after++;
            if (after >= posted.Count || posted[after].ZoneID != zone.ZoneID) return null;
            var turn = TravelPlanner.Plan(map, Worker, new[] { zone.ZoneID },
                new[] { posted[before] }, new[] { posted[after] }, rules);
            if (!turn.Success || turn.ExposedVisits != 0 || turn.Steps.Count - 1 > after - before + 2)
                return null;
            return posted.Take(before).Concat(turn.Steps).Concat(posted.Skip(after + 1)).ToArray();
        }
    }
}
