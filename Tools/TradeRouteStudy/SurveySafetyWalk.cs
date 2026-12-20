using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using Newtonsoft.Json;
using NUnit.Framework;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace CavesOfOoo.Tests;

public partial class RouteStudyTests
{
    [Test]
    public void SurveyWalker()
    {
        using var scope = new DensityLootTestScope();
        Initialize(scope);
        using var file = new StreamWriter("walk.jsonl") { AutoFlush = true };
        foreach (var seed in Seeds)
        {
            var t = Stopwatch.StartNew();
            long before = GC.GetAllocatedBytesForCurrentThread();
            var map = new Map(scope,seed);
            var line = Lines[1];
            var origin = map.Shop(line.A);
            var destination = map.Shop(line.B);
            var spine = SurveySpine(line);
            var candidates = spine.Concat(spine.SelectMany(p=>Dirs.Select(d=>(x:p.x+d.x,y:p.y+d.y))))
                .Distinct().Where(p=>p==spine[0] || p==spine[^1] ||
                    map.Game.WorldMap.GetPOI(p.x,p.y)==null && !MayClaimResident(map.Game.WorldMap,p))
                .ToArray();
            // Explicit fixture materialization, entirely outside the planner.
            var ids = candidates.Select(p=>map.Get(p)).Where(z=>z!=null).Select(z=>z.ZoneID).ToArray();
            TravelPoint At(Cell c) => new TravelPoint(c.ParentZone.ZoneID,c.X,c.Y,c.Level);
            var starts = map.Stances(origin).Select(At).ToArray();
            var goals = map.Stances(destination).Select(At).ToArray();
            double setupMs = t.Elapsed.TotalMilliseconds;
            long setupBytes = GC.GetAllocatedBytesForCurrentThread()-before;
            var cache = map.Game.CachedZoneCount;
            string state = LiveState(map,scope);
            t.Restart();
            before = GC.GetAllocatedBytesForCurrentThread();
            var plan = TravelPlanner.Plan(map.Game,map.Worker,ids,starts,goals);
            double planMs = t.Elapsed.TotalMilliseconds;
            long planBytes = GC.GetAllocatedBytesForCurrentThread()-before;
            Check(plan.Success && starts.Contains(plan.Steps[0]) && goals.Contains(plan.Steps[^1]),
                $"no ground walk for {seed}: {plan.Refusal}");
            Check(plan.Crossings>=5,"missing required distance");
            for (int i=1;i<plan.Steps.Count;i++)
                Check(TravelPlanner.CanStep(map.Game,map.Worker,plan.Steps[i-1],plan.Steps[i]),"invalid step "+i);
            var reversed = TravelPlanner.Plan(map.Game,map.Worker,ids.Reverse(),starts.Reverse(),goals.Reverse());
            Check(plan.Steps.SequenceEqual(reversed.Steps),"candidate enumeration changed result");
            Check(state == LiveState(map,scope) && map.Worker.SpatialZone==null,"planner changed live world");
            file.WriteLine(JsonConvert.SerializeObject(new
            {
                seed,cache,setupMs,setupBytes,planMs,planBytes,steps=plan.Steps.Count-1,
                plan.Version,plan.Cost,plan.Crossings,plan.ExposedVisits
            }));
        }
    }
}
