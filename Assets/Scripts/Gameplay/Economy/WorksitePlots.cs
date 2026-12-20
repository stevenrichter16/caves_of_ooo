using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>Oriented plots with a clear one-cell margin. The front centre
    /// is the worker's access point. Preserve roads, entrances and reservations.</summary>
    internal static class WorksitePlots
    {
        internal static IEnumerable<(int x, int y, int dx, int dy)> Find(Entity world, Entity anchor,
            bool staffed, string terrain, int halfWidth, int depth)
        {
            var zone = anchor?.SpatialZone;
            var origin = zone?.GetEntityCell(anchor);
            var map = WorldLocationContext.For(zone);
            if (origin == null || map == null) yield break;
            var protectedCells = new HashSet<Cell>();
            if (world.GetPart<EstablishedRoadPart>() is { } roads)
                foreach (var road in roads.Published)
                    foreach (var p in road.Outward.Concat(road.Home))
                        if (p.ZoneID == zone.ZoneID) protectedCells.Add(zone.GetCell(p.X, p.Y));

            bool Clear(int x, int y)
            {
                var c = zone.GetCell(x, y);
                return c != null && x > 0 && x < Zone.Width - 1 && y > 0 && y < Zone.Height - 1
                    && !c.IsFoundation && !c.IsInterior && c.Objects.Count == 1 && c.Objects[0].BlueprintName == terrain
                    && !protectedCells.Contains(c) && !zone.GenReservedCells.Contains((x, y))
                    && (zone.UpperLayout == null || zone.GetCell(x, y, WalkLevel.Upper) == null);
            }

            // A porter can be standing in the shop doorway at founding.
            // Preview a vacated stance for scheduled carriers only. At departure
            // and at every step the actual occupant still blocks the worker.
            var carriers = world.Parts.OfType<TradeServicePart>().Select(line => line.Worker).ToHashSet();
            var ground = new TravelGround(map, zone.ZoneID, anchor, null);
            var reachable = new HashSet<Cell>();
            var seen = new HashSet<Cell> { origin };
            var queue = new Queue<Cell>();
            queue.Enqueue(origin);
            while (staffed && queue.Count > 0)
            {
                var here = queue.Dequeue();
                foreach (var d in TravelGround.Directions)
                {
                    var c = zone.GetCell(here.X + d.x, here.Y + d.y);
                    if (c == null || !seen.Add(c)) continue;
                    var surface = ground.Read(new TravelPoint(zone.ZoneID, c.X, c.Y), false, c.Objects.FirstOrDefault(carriers.Contains));
                    if (!surface.Passable || surface.Risk != WalkRisk.Clear) continue;
                    reachable.Add(c);
                    queue.Enqueue(c);
                }
            }
            var sites = from y in Enumerable.Range(2, Zone.Height - 4)
                        from x in Enumerable.Range(2, Zone.Width - 4)
                        where Clear(x, y)
                        orderby Math.Abs(x - origin.X) + Math.Abs(y - origin.Y), y, x
                        select (x, y);
            foreach (var (x, y) in sites)
            foreach (var d in TravelGround.Directions)
            {
                (int x,int y) At(int side, int forward) => (x + forward*d.x - side*d.y, y + forward*d.y + side*d.x);
                bool Fits()
                {
                    for (int row = -1; row <= depth; row++)
                    for (int side = -halfWidth - 1; side <= halfWidth + 1; side++)
                    {
                        var p = At(side, row);
                        if (!Clear(p.x, p.y) || staffed && !reachable.Contains(zone.GetCell(p.x, p.y))) return false;
                    }
                    return true;
                }
                if (Fits()) yield return (x, y, d.x, d.y);
            }
        }
    }
}
