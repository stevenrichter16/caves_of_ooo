using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests;

public partial class RouteStudyTests
{
    static List<TravelPoint> Expand(string waypoints)
    {
        var path = new List<TravelPoint>();
        int x = 0, y = 0;
        TravelPoint At() => new(WorldMap.ToZoneID(x / Zone.Width, y / Zone.Height), x % Zone.Width, y % Zone.Height);
        foreach (var point in waypoints.Split(' '))
        {
            var pair = point.Split('.');
            int a = int.Parse(pair[0]), b = int.Parse(pair[1]);
            if (path.Count == 0) { x = a; y = b; path.Add(At()); continue; }
            Assert.True(a == x || b == y);
            while (x != a || y != b)
            {
                x += Math.Sign(a - x); y += Math.Sign(b - y); path.Add(At());
            }
        }
        return path;
    }

    [Test]
    public void CargoCrossings()
    {
        var root = Path.Combine(Environment.GetEnvironmentVariable("COO_REPO"), "Docs/Verification/TradeRouteStudy");
        var paths = File.ReadLines(Path.Combine(root, "paths.csv")).Skip(1).Select(row => row.Split(','))
            .Where(p => p[2] == "main").ToDictionary(p => (p[0], p[1]), p => Expand(p[3]));
        using var output = new StreamWriter("CargoCrossings.csv") { AutoFlush = true };
        output.WriteLine("seed,service,from,to,steps,borders,turns,forwardAccepted,reverseAccepted,classification");
        using var scope = new DensityLootTestScope();
        Initialize(scope);
        int rows = 0, steps = 0, borders = 0, turns = 0;
        foreach (var seed in File.ReadLines(Path.Combine(root, "dispatch.csv")).Skip(1)
            .Select(line => line.Split(',')).GroupBy(row => int.Parse(row[0])))
        {
            var map = new Map(scope, seed.Key);
            foreach (var row in seed)
            {
                var path = paths[(row[0], row[1])];
                int n = 0, offAxis = 0, forward = 0, backward = 0;
                Assert.AreEqual(int.Parse(row[8]), path.Count - 1);
                for (int i = 1; i < path.Count; i++)
                {
                    if (path[i].ZoneID == path[i-1].ZoneID) continue;
                    Assert.True(i > 1 && i + 1 < path.Count);
                    n++;
                    TravelPlanner.TryDirection(path[i - 2], path[i - 1], out var a);
                    TravelPlanner.TryDirection(path[i - 1], path[i], out var b);
                    TravelPlanner.TryDirection(path[i], path[i + 1], out var c);
                    if (a != b || b != c) { offAxis++; continue; }
                    bool Admitted(int index, int sign)
                    {
                        var before = new CargoPose(path[index], path[index - sign]);
                        var after = new CargoPose(path[index + 2 * sign], path[index + sign]);
                        var source = map.Game.GetZone(before.Worker.ZoneID);
                        if (source == null || map.Game.GetZone(after.Worker.ZoneID) == null) return false;
                        var worker = scope.Factory.CreateEntity("GleanersPorter");
                        var box = scope.Factory.CreateEntity("FreightBox");
                        if (!source.CanPlaceFootprint(worker, before.Worker.X, before.Worker.Y)
                            || !source.CanPlaceFootprint(box, before.Box.X, before.Box.Y)) return false;
                        try
                        {
                            return source.AddEntity(worker, before.Worker.X, before.Worker.Y)
                                && source.AddEntity(box, before.Box.X, before.Box.Y)
                                && CargoRoutePlanner.Permits(map.Game, worker, box, before, after);
                        }
                        finally { source.RemoveEntity(worker); source.RemoveEntity(box); }
                    }
                    if (Admitted(i-1, 1)) forward++;
                    if (Admitted(i, -1)) backward++;
                }
                string result = offAxis != 0 ? "realign" : forward < n || backward < n
                    ? "replan-border" : "border-only";
                output.WriteLine($"{row[0]},{row[1]},{row[2]},{row[3]},{path.Count-1},{n},{offAxis},{forward},{backward},{result}");
                rows++; borders += n; steps += path.Count - 1; turns += offAxis;
            }
        }
        Assert.AreEqual((192, 45802, 876, 4), (rows, steps, borders, turns));
    }
}
