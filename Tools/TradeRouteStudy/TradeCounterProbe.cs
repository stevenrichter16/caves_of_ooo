using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Core.TradeFounding;

namespace CavesOfOoo.Tests
{
    // Copy beside TradeFoundingTests in a private, disposable project only.
    // Every inspectable corridor zone is materialized. No replacement is
    // enrolled, no grant is made and no elapsed trade is being asserted.
    public sealed partial class TradeFoundingTests
    {
        [Test]
        public void CounterOptions()
        {
            using var output = new StreamWriter(Environment.GetEnvironmentVariable("STUDY_OPTIONS")
                ?? "options.csv") { AutoFlush = true };
            output.WriteLine("seed,leg,live,desk,role,at,tender,open,origin,coins,capacity,held,floor,available,rawMeat,frogOil,allowsIn,allowsOut,stances,clear,borders,partner,agrees,outcome,steps,risk,backRisk,strictSteps,strictBack,slots,budget,via,exposed");
            foreach (int seed in (Environment.GetEnvironmentVariable("STUDY_SEEDS") ?? "20,16,13").Split(',').Select(int.Parse))
            {
                Open(seed,false,50,true);
                var actor = scope.Factory.CreateEntity("GleanersPorter");
                var roads = world.GetPart<EstablishedRoadPart>();
                var food = world.Parts.OfType<TradeServicePart>().FirstOrDefault(t=>t.RoadID==RationRoad);
                var salt = world.GetPart<BarterCircuitPart>();
                var avoid = new HashSet<TravelPoint>();
                if (roads!=null)
                    foreach (var road in roads.Published) { avoid.UnionWith(road.Outward); avoid.UnionWith(road.Home); }
                var start = Explicit(Sill);
                var end = Explicit(Tally);
                var exchange = Explicit(Wellmeet);
                var tally = food?.Away ?? end.FirstOrDefault(s=>s.BlueprintName=="Merchant");
                Check(tally!=null,"Tally merchant missing");
                Probe(RationRoad,start,new[] {tally},food?.Home,0,
                    Sill,At(10,11),At(10,12),At(10,13),Tally);
                Probe(SaltRoad,new[]{tally},exchange,salt?.Away,1,
                    Tally,At(9,14),At(8,14),At(8,15),Wellmeet);

                string At(int x,int y) => WorldMap.ToZoneID(x,y);
                void Check(bool test,string why) => Assert.True(test,seed+" "+why);
                Entity[] Explicit(string place) => map.GetZone(place).GetEntitiesWithTag("Creature")
                    .Where(e=>e.GetPart<TraderPart>()!=null && e.BlueprintName!="Villager")
                    .OrderBy(e=>e.BlueprintName,StringComparer.Ordinal).ToArray();

                void Probe(string leg, Entity[] from, Entity[] to, Entity live, int returning, params string[] spine)
                {
                    bool sell = leg==RationRoad;
                    string goods = sell ? "DriedMeat" : "PaleSalt";
                    var sample = scope.Factory.CreateEntity(goods);
                    var ids = RoadFounding.Corridor(map.WorldMap,spine)
                        .Where(id=>TravelPlanner.CanSurveyTerrain(map.WorldMap,id) && map.GetZone(id)!=null).ToArray();
                    var loaded = new WalkRules { ExtraWeight=2 };
                    var mask = ids.ToDictionary(id=>id,id=>new TravelGround(map,id,actor,loaded));
                    var homeMask = ids.ToDictionary(id=>id,id=>new TravelGround(map,id,actor,new WalkRules{ExtraWeight=returning}));
                    WalkRules Strict(Dictionary<string,TravelGround> cells,int weight) => new WalkRules{
                        ExtraWeight=weight,DangerAt=p=>cells[p.ZoneID].Read(p,false).Risk==WalkRisk.Exposed
                            ? WalkRisk.Immediate : WalkRisk.Clear };
                    var strict = Strict(mask,2);
                    var strictHome = Strict(homeMask,returning);
                    string Position(TravelPoint p) => p.ZoneID+"@"+p.X+"/"+p.Y;
                    var receiver = to.Select(d=>(entity:d,goals:TradePosts.Stances(d).ToArray())).ToArray();
                    foreach (var a in from)
                    foreach (var pair in receiver)
                    {
                        var b = pair.entity;
                        var desk = sell ? a : b;
                        var zone = desk.SpatialZone;
                        var here = zone.GetEntityCell(desk);
                        if (here==null) continue;
                        var item = CommercialStock.Read(desk,goods);
                        var pack = desk.GetPart<InventoryPart>();
                        var stances = TradePosts.Stances(desk).ToArray();
                        var starts = TradePosts.Stances(a).ToArray();
                        if (!sell && food!=null && roads.TryGet(RationRoad,out var prior))
                            starts = starts.Where(p=>!prior.Outward.Contains(p)&&!prior.Home.Contains(p)).ToArray();
                        var direct = TravelPlanner.Plan(map,actor,ids,starts,pair.goals,loaded);
                        var safe = direct.Success && direct.ExposedVisits==0 ? direct
                            : TravelPlanner.Plan(map,actor,ids,starts,pair.goals,strict);
                        WalkPlan Return(WalkPlan plan,WalkRules rules) => plan.Success ?
                            TravelPlanner.Plan(map,actor,ids,new[]{plan.Steps[plan.Steps.Count-1]},new[]{plan.Steps[0]},rules) : null;
                        var back = Return(direct,new WalkRules {ExtraWeight=returning});
                        var safeBack = Return(safe,strictHome);
                        bool Clear(TravelPoint p) => mask[p.ZoneID].Read(p,false).Passable &&
                            mask[p.ZoneID].Read(p,false).Risk==WalkRisk.Clear;
                        var exits = new List<string>();
                        foreach (string side in new[]{"n","s","e","w"})
                        {
                            var edge = from x in Enumerable.Range(0,Zone.Width)
                                       from y in Enumerable.Range(0,Zone.Height)
                                       where side=="n" ? y==0 : side=="s" ? y==Zone.Height-1 : side=="w" ? x==0 : x==Zone.Width-1
                                       select new TravelPoint(zone.ZoneID,x,y);
                            if (TravelPlanner.Plan(map,actor,new[]{zone.ZoneID},stances,edge,strict).Success) exits.Add(side);
                        }
                        bool Spare(TravelPoint p)
                        {
                            var c = zone.GetCell(p.X,p.Y);
                            return Clear(p) && !avoid.Contains(p) && !safe.Steps.Contains(p)
                                && !(safeBack?.Steps.Contains(p)??false) && !c.IsFoundation
                                && !c.HasObjectWithTag("ExcludeZoneArrival")
                                && !c.Occupants.Any(e=>e.HasPart<DoorPart>()||e.HasTag("Furniture"));
                        }
                        int grants = Math.Max(0,(sell ? 1 : 2)-item.Available);
                        output.WriteLine(string.Join(",",new object[]{seed,leg,live?.BlueprintName,
                            zone.ZoneID,desk.BlueprintName,here.X+"/"+here.Y,Tender.For(desk),
                            MerchantStockService.CounterAvailable(desk),!string.IsNullOrEmpty(desk.GetProperty(TraderRestockSystem.StockOrigin)),
                            TradeSystem.GetDrams(desk),pack.MaxWeight<0 ? -1 : pack.MaxWeight-pack.GetCarriedWeight(),
                            item.Ordinary,item.Retained,item.Available,CommercialStock.Read(desk,"RawMeat").Available,
                            CommercialStock.Read(desk,"FrogOil").Available,TradeSystem.AllowsTraderItem(desk,sample,false),
                            TradeSystem.AllowsTraderItem(desk,sample,true),stances.Length,stances.Count(Clear),string.Join("",exits),
                            (sell ? b : a).BlueprintName,CommercialExchange.Willing(a,b),direct.Refusal,direct.Steps.Count-1,
                            direct.ExposedVisits,back?.ExposedVisits,safe.Steps.Count-1,safeBack?.Success,stances.Count(Spare),grants,
                            string.Join("|",safe.Steps.Select(p=>p.ZoneID).Distinct()),
                            string.Join("|",direct.Steps.Where(p=>!Clear(p)).Select(Position))}));
                    }
                }
            }
        }
    }
}
