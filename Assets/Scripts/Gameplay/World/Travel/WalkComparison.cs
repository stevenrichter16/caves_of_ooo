using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>Compare two offered walks with a specific body and load. The
    /// caller supplies eligible endpoints before booking. After booking the
    /// accepted endpoint is mandatory. No new terrain or knowledge is created.</summary>
    public sealed class WalkComparison
    {
        public WalkPlan Usual { get; }
        public WalkPlan Alternative { get; }
        public WalkPlan Preferred { get; }
        public bool DifferentApproach { get; }
        public int SharedExposure { get; }

        public WalkComparison(OverworldZoneManager world, Entity worker, IReadOnlyList<TravelPoint> usual,
            IReadOnlyList<TravelPoint> alternative, TravelPoint? accepted, WalkRules rules = null)
        {
            var ground = new Dictionary<string, TravelGround>();
            var firstRisk = new HashSet<TravelPoint>();
            var otherRisk = new HashSet<TravelPoint>();
            Usual = Inspect(usual, firstRisk);
            Alternative = Inspect(alternative, otherRisk);
            Preferred = Usual;
            if (Alternative.Success && (!Usual.Success || Alternative.ExposedVisits < Usual.ExposedVisits
                || Alternative.ExposedVisits == Usual.ExposedVisits && Alternative.Cost < Usual.Cost))
                Preferred = Alternative;
            if (Usual.Success && Alternative.Success)
            {
                SharedExposure = firstRisk.Intersect(otherRisk).Count();
                // A shift along the same crossing by a single tile is a local
                // reconnect. A different counter, bank or corridor is a choice.
                var primary = new HashSet<TravelPoint>(usual);
                DifferentApproach = !usual[usual.Count-1].Equals(alternative[alternative.Count-1])
                    || alternative.Where(p => !primary.Contains(p)).Distinct().Take(6).Count() >= 6
                    || !Zones(usual).SetEquals(Zones(alternative));
            }

            HashSet<string> Zones(IReadOnlyList<TravelPoint> walk) =>
                new HashSet<string>(walk.Select(p => p.ZoneID));

            WalkPlan Inspect(IReadOnlyList<TravelPoint> walk, HashSet<TravelPoint> exposed)
            {
                if (!TravelGround.Eligible(worker, rules)) return new WalkPlan(WalkRefusal.InvalidTraveler);
                if (world == null || walk == null || walk.Count < 1 || walk.Count > EstablishedRoad.MaxSteps)
                    return new WalkPlan(WalkRefusal.NoPath);
                if (accepted.HasValue && !accepted.Value.Equals(walk[walk.Count-1]))
                    return new WalkPlan(WalkRefusal.NoGoal);
                int cost = 0, crossings = 0, risk = 0;
                WalkSurface prior = default;
                for (int i = 0; i < walk.Count; i++)
                {
                    var p = walk[i];
                    if (!TravelGround.ValidCell(p) || !TravelGround.ValidZone(p.ZoneID)
                        || !world.CachedZones.ContainsKey(p.ZoneID)) return new WalkPlan(WalkRefusal.MissingTerrain);
                    if (!ground.TryGetValue(p.ZoneID, out var zone))
                        ground.Add(p.ZoneID, zone = new TravelGround(world, p.ZoneID, worker, rules));
                    var surface = zone.Read(p, false);
                    if (!surface.Passable) return new WalkPlan(WalkRefusal.NoPath);
                    if (surface.Risk == WalkRisk.Immediate || i == 0 && surface.Risk != WalkRisk.Clear)
                        return new WalkPlan(WalkRefusal.Danger);
                    if (surface.Risk == WalkRisk.Exposed) { exposed.Add(p); risk++; }
                    if (i > 0)
                    {
                        var from = walk[i-1];
                        if (!TravelPlanner.TryDirection(from, p, out var exit)
                            || !TravelGround.Permitted(from, prior, p, surface, exit, rules))
                            return new WalkPlan(WalkRefusal.NoPath);
                        if (from.ZoneID != p.ZoneID) crossings++;
                        cost += TravelPlanner.StepCost(from, p, surface.Risk);
                    }
                    prior = surface;
                }
                return new WalkPlan(walk.ToList(), cost, crossings, risk);
            }
        }
    }
}
