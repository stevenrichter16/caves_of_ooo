using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using Newtonsoft.Json;
using NUnit.Framework;

namespace CavesOfOoo.Tests;

public partial class RouteStudyTests
{
    [Test]
    public void SurveyChoices()
    {
        using var scope = new DensityLootTestScope();
        Initialize(scope);
        using var file = new StreamWriter("choices.jsonl") { AutoFlush = true };
        foreach (var seed in Seeds)
        foreach (int index in new[] { 2,3 })
        {
            var map = new Map(scope,seed);
            var line = Lines[index];
            var origin = map.Shop(line.A);
            var destination = map.Shop(line.B);
            var spine = SurveySpine(line);
            var ids = spine.Concat(spine.SelectMany(p=>Dirs.Select(d=>(x:p.x+d.x,y:p.y+d.y))))
                .Distinct().Where(p=>p==spine[0] || p==spine[^1] ||
                    map.Game.WorldMap.GetPOI(p.x,p.y)==null && !MayClaimResident(map.Game.WorldMap,p))
                .Select(p=>map.Get(p)).Where(z=>z!=null).Select(z=>z.ZoneID).ToArray();
            var extra = HandlingService.GetWeight(scope.Factory.CreateEntity(line.A.Goods));
            Check(extra > 0,"no actual weight");
            var rules = new WalkRules { ExtraWeight = extra };
            var starts = TradePosts.Stances(origin).ToArray();
            var goals = TradePosts.Stances(destination).ToArray();
            string state = LiveState(map,scope);
            var usual = TravelPlanner.Plan(map.Game,map.Worker,ids,starts,goals,rules);
            if (!usual.Success)
            {
                Check(state == LiveState(map,scope),"failed route changed exploration");
                file.WriteLine(JsonConvert.SerializeObject(new { seed,index,extra,hold=usual.Refusal.ToString() }));
                continue;
            }
            var end = usual.Steps[^1];
            string direction = null;
            bool oneClosed = false, bothClosed = false;
            WalkPlan alternate;
            bool eligible = true;
            if (index == 2)
            {
                string ZoneAt(int x,int y) => WorldMap.ToZoneID(x,y);
                string home = ZoneAt(10,10), west = ZoneAt(9,10), east = ZoneAt(11,10);
                string first = usual.Steps.First(p=>p.ZoneID!=home).ZoneID;
                direction = first == west ? "west" : first == east ? "east" : "other";
                string allowed = direction == "west" ? east : west;
                var block = new WalkRules { ExtraWeight = extra,
                    MayTraverse = (from,to) => from.ZoneID != home || to.ZoneID == home || to.ZoneID == allowed };
                alternate = TravelPlanner.Plan(map.Game,map.Worker,ids,
                    new[] { usual.Steps[0] }, new[] { end },block);
                var detour = new WalkComparison(map.Game,map.Worker,usual.Steps,alternate.Steps,end,block);
                oneClosed = !detour.Usual.Success && detour.Preferred.Success;
                block.MayTraverse = (from,to) => from.ZoneID != home || to.ZoneID == home;
                var hold = new WalkComparison(map.Game,map.Worker,usual.Steps,alternate.Steps,end,block);
                bothClosed = !hold.Preferred.Success;
                if (seed is 1 or 64)
                    Check(direction != "other" && oneClosed && bothClosed, $"failure controls for {seed} {direction} {oneClosed} {bothClosed}, "
                        + string.Join(" ",usual.Steps.Select(p=>p.ZoneID).Distinct()) + " vs "
                        + string.Join(" ",alternate.Steps.Select(p=>p.ZoneID).Distinct()));
            }
            else
            {
                var alt = map.Shop(line.B with { Role="Quartermaster" });
                eligible = alt != null && Tender.For(alt) == TenderKind.Barter && Units(alt,"PaleSalt") >= 1;
                alternate = TravelPlanner.Plan(map.Game,map.Worker,ids,new[] { usual.Steps[0] },
                    eligible ? TradePosts.Stances(alt) : Array.Empty<TravelPoint>(),rules);
            }
            var comparison = new WalkComparison(map.Game,map.Worker,usual.Steps,alternate.Steps,null,rules);
            var accepted = new WalkComparison(map.Game,map.Worker,usual.Steps,alternate.Steps,end,rules);
            Check(comparison.Usual.Success && usual.Cost == comparison.Usual.Cost,"cost disagreement");
            Check(accepted.Preferred.Steps[^1].Equals(end),"destination moved");
            Check(state == LiveState(map,scope),"knowledge leaked");
            file.WriteLine(JsonConvert.SerializeObject(new { seed,index,extra,direction,eligible,oneClosed,bothClosed,
                usual=usual.Steps.Count-1,risk=usual.ExposedVisits,alternate=alternate.Steps.Count-1,
                alternateRisk=alternate.ExposedVisits,comparison.DifferentApproach,comparison.SharedExposure,
                chooseOther=comparison.Preferred==comparison.Alternative,acceptedOther=accepted.Preferred==accepted.Alternative }));
        }
    }
}
