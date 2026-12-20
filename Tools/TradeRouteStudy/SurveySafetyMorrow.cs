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
    public void SurveyMorrow()
    {
        using var scope = new DensityLootTestScope();
        Initialize(scope);
        using var file = new StreamWriter("morrow.jsonl") { AutoFlush = true };
        var line = Lines.Single(l => l.A.Place == "Morrowfast" && l.B.Place == "Cinderhold");
        foreach (var seed in Seeds)
        {
            var map = new Map(scope,seed);
            var a = map.Shop(line.A);
            var b = map.Shop(line.B);
            Check(a != null && b != null,"missing settlement counter");
            var stock = CommercialStock.Read(a,line.A.Goods);
            var spikes = CommercialStock.Read(b,line.B.Goods);
            var load = scope.Factory.CreateEntity(line.A.Goods);
            int mass = HandlingService.GetWeight(load);
            Check(mass > 0,"missing cord");
            var corridor = RoadFounding.Corridor(map.Game.WorldMap,
                SurveySpine(line).Select(p => WorldMap.ToZoneID(p.x,p.y)).ToArray());
            var starts = TradePosts.Stances(a).ToArray();
            var goals = TradePosts.Stances(b).ToArray();
            var founding = new RoadFounding(map.Game,map.Worker,corridor,starts,goals,mass,0);
            while (founding.Advance() == RoadFoundingState.Pending) { }
            // Upper bound only. Deliberately generate every candidate in a
            // private world to expose any dependence on speculative zones.
            var reserved = corridor.Where(id=>!TravelPlanner.CanSurveyTerrain(map.Game.WorldMap,id)).ToArray();
            var materialized = corridor.Where(id=>map.Game.GetZone(id)!=null).ToArray();
            var rules = new WalkRules { ExtraWeight = mass };
            var open = TravelPlanner.Plan(map.Game,map.Worker,materialized,starts,goals,rules);
            var back = open.Success ? TravelPlanner.Plan(map.Game,map.Worker,materialized,
                new[] { open.Steps[^1] },new[] { open.Steps[0] }) : null;
            int blocked = -1;
            if (open.Success)
            {
                // Close every crossing from the origin. A blocked source may
                // not be replaced by an unrelated shop.
                var closed = TravelPlanner.Plan(map.Game,map.Worker,materialized,starts,goals,
                    new WalkRules { ExtraWeight = mass, MayTraverse = (from,to) =>
                        from.ZoneID != starts[0].ZoneID || to.ZoneID == starts[0].ZoneID });
                blocked = closed.Success ? 0 : 1;
                Check(!closed.Success,"open route through a sealed boundary");
                var restored = TravelPlanner.Plan(map.Game,map.Worker,materialized,starts,goals,rules);
                Check(restored.Success && restored.Steps.SequenceEqual(open.Steps),"failed reopening");
            }
            file.WriteLine(JsonConvert.SerializeObject(new {
                seed, mass, cords=Units(a,line.A.Goods), stock.Ordinary, stock.Retained, stock.Available,
                aTender=Tender.For(a).ToString(), bTender=Tender.For(b).ToString(), purse=TradeSystem.GetDrams(b),
                spikes=spikes.Available, localNeeds=b.Parts.OfType<ICommercialNeed>().Count(n=>n.OpenUnits(load,0)>0),
                workshops=a.Parts.OfType<ILocalBatch>().Count(),
                hold=founding.Hold.ToString(), found=founding.State.ToString(), founding.Requests,
                steps=founding.Outward?.Steps.Count - 1, back=founding.Home?.Steps.Count - 1, blocked,
                reserved, actual=open.Refusal.ToString(), via=open.Steps.Select(p=>p.ZoneID).Distinct(),
                walk=open.Steps.Count-1, risk=open.ExposedVisits, home=back?.Success, homeRisk=back?.ExposedVisits
            }));
        }
    }
}
