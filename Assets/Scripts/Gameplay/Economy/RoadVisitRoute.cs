using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>Connect a side street and a stall to an existing walk. A new
    /// visitor neither registers a road nor gets the freight loading spot.</summary>
    internal static class RoadVisitRoute
    {
        internal static HashSet<TravelPoint> Lanes(EstablishedRoadPart roads) =>
            new HashSet<TravelPoint>(roads.Published.SelectMany(r => r.Outward.Concat(r.Home)));

        internal static IEnumerable<TravelPoint> Rooms(Entity actor, Entity near, HashSet<TravelPoint> lanes,
            int min, int max)
        {
            var zone = near?.SpatialZone;
            var at = zone?.GetEntityCell(near);
            if (at == null) yield break;
            for (int y = at.Y - max; y <= at.Y + max; y++)
            for (int x = at.X - max; x <= at.X + max; x++)
            {
                if (x <= 0 || y <= 0 || x >= Zone.Width - 1 || y >= Zone.Height - 1
                    || Math.Max(Math.Abs(x - at.X), Math.Abs(y - at.Y)) < min) continue;
                var p = new TravelPoint(zone.ZoneID, x, y);
                var c = zone.GetCell(x, y);
                if (c == null || lanes?.Contains(p) == true || c.IsFoundation || c.HasObjectWithTag("ExcludeZoneArrival")
                    || c.Occupants.Any(e => e.HasPart<DoorPart>() || e.HasTag("Furniture") || e.HasTag("Creature"))
                    || !LocalPorterPart.ClearStep(actor, zone, c)) continue;
                yield return p;
            }
        }

        static WalkPlan Local(OverworldZoneManager map, Entity actor, string zone,
            IEnumerable<TravelPoint> from, IEnumerable<TravelPoint> to)
        {
            var plan = TravelPlanner.Plan(map, actor, new[] { zone }, from, to);
            return plan.Success && plan.ExposedVisits == 0 ? plan : null;
        }

        static readonly (int x, int y)[] Sides = { (0,-1), (-1,0), (1,0), (0,1) };

        internal static TravelPoint? Home(OverworldZoneManager map, Entity actor, Entity origin,
            IReadOnlyList<TravelPoint> route, HashSet<TravelPoint> lanes, out Cell stall)
        {
            stall = null;
            var zone = route[0].ZoneID;
            var edge = route.TakeWhile(p => p.ZoneID == zone).Last();
            var town = origin.SpatialZone;
            var sites = new Dictionary<TravelPoint, Cell>();
            foreach (var p in Rooms(actor, origin, lanes, 4, 8))
            {
                if (ShadePart.CoversFromAbove(town, town.GetCell(p.X, p.Y))) continue;
                foreach (var (dx, dy) in Sides)
                {
                    var c = town.GetCell(p.X + dx, p.Y + dy);
                    if (c == null || c.X < 1 || c.X >= Zone.Width-1 || c.Y < 1 || c.Y >= Zone.Height-1
                        || c.IsFoundation || c.IsInterior || c.Objects.Count != 1 || c.Objects[0].BlueprintName != "Floor"
                        || lanes.Contains(CargoRoutePlanner.Point(c)) || ShadePart.CoversFromAbove(town, c)) continue;
                    // Drying needs a cardinal approach even with the binder at work.
                    if (!Sides.Any(d => (c.X + d.x != p.X || c.Y + d.y != p.Y)
                        && LocalPorterPart.ClearStep(actor, town, town.GetCell(c.X + d.x, c.Y + d.y)))) continue;
                    sites.Add(p, c);
                    break;
                }
            }
            if (sites.Count == 0 || Local(map, actor, zone, sites.Keys, new[] { edge }) is not { } plan) return null;
            var home = plan.Steps[0];
            stall = sites[home];
            return home;
        }

        // Between town boundaries both legs follow the actual published
        // steps. Departure and return may use different sides of a crossing.
        static List<TravelPoint> Leg(OverworldZoneManager map, Entity actor, IReadOnlyList<TravelPoint> route,
            TravelPoint from, IEnumerable<TravelPoint> to)
        {
            int leave = 0, enter = route.Count - 1;
            while (leave + 1 < route.Count && route[leave + 1].ZoneID == from.ZoneID) leave++;
            while (enter > 0 && route[enter - 1].ZoneID == route[enter].ZoneID) enter--;
            if (leave >= enter || route[0].ZoneID != from.ZoneID) return null;
            var first = Local(map, actor, from.ZoneID, new[] { from }, new[] { route[leave] });
            var last = Local(map, actor, route[enter].ZoneID, new[] { route[enter] }, to);
            if (first == null || last == null) return null;
            var path = first.Steps.ToList();
            for (int i = leave + 1; i <= enter; i++) path.Add(route[i]);
            path.AddRange(last.Steps.Skip(1));
            return path;
        }

        internal static List<TravelPoint> RoundTrip(OverworldZoneManager map, EstablishedRoadPart roads,
            RoadTravelerPart person, TravelPoint home, out int stop)
        {
            stop = -1;
            if (!roads.TryGet(person.RoadID, out var road) || road.WorldSeed != map.WorldSeed
                || road.PolicyVersion != WalkPlan.PolicyVersion) return null;
            var actor = person.ParentEntity;
            var there = road.Home;
            if (there[0].ZoneID != home.ZoneID || person.Host?.SpatialZone?.ZoneID != there[there.Count-1].ZoneID)
                return null;
            // A shopper takes one action at the counter and walks back.
            var places = Rooms(actor, person.Host, null, 1, 1);
            var walk = Leg(map, actor, there, home, places);
            if (walk == null) return null;
            stop = walk.Count - 1;
            var back = Leg(map, actor, road.Outward, walk[stop], new[] { home });
            if (back == null) return null;
            walk.AddRange(back.Skip(1));
            return walk;
        }
    }
}
