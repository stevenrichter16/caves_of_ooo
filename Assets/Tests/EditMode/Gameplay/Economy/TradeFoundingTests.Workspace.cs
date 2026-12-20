using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        [TestCase(9,6), TestCase(10,4), TestCase(13,6), TestCase(16,6), TestCase(20,4)]
        public void OrdinaryFirstWeekKeepsThePlayerAndAllEligibleDeliveries(int seed, int expected)
        {
            scope.Seed(seed);
            TraderPart.Rng = null;
            TurnManager.World = world = new Entity { BlueprintName="World" };
            world.SetTag("WorldEntity");
            map = OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            player = scope.Factory.CreateEntity("Player");
            Assert.True(FreshGameStart.TryPlace(map,player,"",out var zone));
            map.SetActiveZone(zone);
            SettlementRuntime.ActiveZone = zone;
            var spawn = zone.GetEntityCell(player);
            clock = new TurnManager();
            map.SetTurnProvider(()=>clock.TickCount);
            Assert.True(TradeFounding.Enroll(map,clock,world,watches:true,rounds:50));
            Assert.AreSame(spawn,zone.GetEntityCell(player));
            Assert.AreSame(zone,map.ActiveZone);
            int enrolled = world.Parts.OfType<TradeServicePart>().Count() + (world.HasPart<BarterCircuitPart>() ? 1 : 0);
            Assert.That(enrolled,Is.InRange(1,6),Report());
            foreach (var entry in TradeFounding.Lines)
            {
                bool Active(string key) => world.Parts.OfType<TradeServicePart>().Any(s=>s.ServiceID==key)
                    || world.GetPart<BarterCircuitPart>()?.RoadID==key;
                if (Active(entry.Name) || entry.Requires!=null && !Active(entry.Requires)) continue;
                Assert.That(world.GetProperty("RoadHold:"+entry.Name),Is.EqualTo("Danger").Or.EqualTo("NoWalk")
                    .Or.EqualTo("No counter space"),Report());
            }
#if NET8_0_OR_GREATER
            // Archive expectations describe the standalone generator only.
            Assert.AreEqual(expected,enrolled,Report());
#endif
            foreach (var actor in zone.GetEntitiesWithTag("Creature")) clock.AddEntity(actor);
            long initial = Money();
            clock.AdvanceClock(7 * WorldClock.DayLengthTicks);
            Assert.AreEqual(initial,Money(),Report());
            int deliveries = world.Parts.OfType<TradeServicePart>().Count(s=>
                s.Away.Parts.OfType<CommercialOrderPart>().Any(o=>
                    o.Purpose==s.Use && o.Seller==s.Home && o.Phase==CommercialPhase.Accepted));
            if (world.GetPart<BarterCircuitPart>()?.Home.GetPart<ForwardStockPart>()?.Returns>0) deliveries++;
            TestContext.WriteLine($"Seed {seed} {Report()}");
            Assert.AreEqual(enrolled,deliveries,Report());
        }

        [TestCase(16), TestCase(11)]
        public void WellmeetOnlyUsesACounterWithSafeRoundTrip(int seed)
        {
            Open(seed, false, 50);
            var active = world.GetPart<BarterCircuitPart>();
#if NET8_0_OR_GREATER
            if (seed==16) Assert.AreEqual("Farmer",active?.Away.BlueprintName,Report());
#endif
            if (active!=null)
            {
                Assert.True(world.GetPart<EstablishedRoadPart>().TryGet(active.RoadID,out var road));
                Assert.True(new SparseTravelSurvey(map,active.Worker,2).Confirmed(road.Outward));
                Assert.True(new SparseTravelSurvey(map,active.Worker,1).Confirmed(road.Home));
                Assert.True(world.HasPart<PreservationPart>());
                if (active.Away.BlueprintName!="Farmer") return;
            }
            else
            {
                Assert.False(world.HasPart<PreservationPart>());
                Assert.That(world.GetProperty("RoadHold:"+TradeFounding.SaltRoad),Is.EqualTo("Danger").Or.EqualTo("NoWalk"));
                Assert.False(world.GetPart<EstablishedRoadPart>().TryGet(TradeFounding.SaltRoad,out _));
                Assert.False(world.Parts.OfType<MarketSupplyPart>().Any(m=>m.Goods=="PaleSalt"));
            }
            var actor = active?.Worker ?? scope.Factory.CreateEntity("GleanersPorter");
            var shop = Line(TradeFounding.RationRoad).Away;
            Assert.True(world.GetPart<EstablishedRoadPart>().TryGet(TradeFounding.RationRoad,out var food));
            var from = TradePosts.Stances(shop).Where(p=>!food.Outward.Contains(p) && !food.Home.Contains(p)).ToArray();
            var ids = RoadFounding.Corridor(map.WorldMap,TradeFounding.Tally,WorldMap.ToZoneID(9,14),
                WorldMap.ToZoneID(8,14),WorldMap.ToZoneID(8,15),TradeFounding.Wellmeet)
                .Where(id=>TravelPlanner.CanSurveyTerrain(map.WorldMap,id) && map.GetZone(id)!=null).ToArray();
            var rules = new WalkRules { ExtraWeight=2 };
            var ground = ids.ToDictionary(id=>id,id=>new TravelGround(map,id,actor,rules));
            var strict = new WalkRules { ExtraWeight=2, DangerAt=p=>
                ground[p.ZoneID].Read(p,false).Risk==WalkRisk.Exposed ? WalkRisk.Immediate : WalkRisk.Clear };
            var market = map.GetZone(TradeFounding.Wellmeet);
            var rejected = active==null ? new[] { "Quartermaster", "Merchant", "Farmer", "WellKeeper" }
                : new[] { "Quartermaster", "Merchant" };
            foreach (string role in rejected)
            {
                var counter = market.GetEntitiesWithTag("Creature").Single(e=>e.BlueprintName==role);
                Assert.AreEqual(-1,counter.GetIntProperty("OpeningStock:PaleSalt",-1));
                Assert.False(counter.HasPart<BarterDemandPart>());
                var goals = TradePosts.Stances(counter).ToArray();
                var trial = TravelPlanner.Plan(map,actor,ids,from,goals,rules);
                if (trial.Success) Assert.Greater(trial.ExposedVisits,0);
                Assert.False(TravelPlanner.Plan(map,actor,ids,from,goals,strict).Success);
            }
            if (active==null) return;
            int wheat = CommercialStock.Read(active.Away,"EmberwheatSeed").Ordinary;
            long cash = Money();
            clock.AdvanceClock(100*WorldClock.DayLengthTicks-1);
            Assert.AreEqual(50,world.GetPart<PreservationPart>().Batches,Report());
            Assert.AreEqual(50,active.Away.GetPart<BarterDemandPart>().Consumed);
            Assert.AreEqual(wheat,CommercialStock.Read(active.Away,"EmberwheatSeed").Ordinary);
            Assert.AreEqual(cash,Money());
        }

        [TestCase(10,"Danger"), TestCase(20,"NoWalk")]
        public void OrdinaryRationMerchantKeepsTheSouthernWorkWhenOilIsCutOff(int seed, string reason)
        {
            Open(seed, false, 50, true);
            var oil = world.Parts.OfType<TradeServicePart>().Where(s=>
                s.RoadID==TradeFounding.FirstRoad || s.RoadID==TradeFounding.OilRoad).ToArray();
#if NET8_0_OR_GREATER
            Assert.IsEmpty(oil);
            Assert.AreEqual(reason, world.GetProperty("RoadHold:"+TradeFounding.FirstRoad));
            Assert.AreEqual(reason, world.GetProperty("RoadHold:"+TradeFounding.OilRoad));
#endif
            var south = world.Parts.OfType<TradeServicePart>().SingleOrDefault(s=>s.RoadID==TradeFounding.RationRoad);
#if NET8_0_OR_GREATER
            Assert.NotNull(south,Report());
#endif
            if (south==null)
            {
                Assert.False(world.HasPart<BarterCircuitPart>());
                Assert.False(world.HasPart<PreservationPart>());
                Assert.That(world.GetProperty("RoadHold:"+TradeFounding.RationRoad),
                    Is.EqualTo("NoWalk").Or.EqualTo("Danger").Or.EqualTo("No counter space"));
                Assert.False(world.GetPart<EstablishedRoadPart>().TryGet(TradeFounding.RationRoad,out _));
                var actors=map.GetZone(TradeFounding.Sill).GetEntitiesWithTag("Creature");
                Assert.False(actors.Any(e=>e.GetIntProperty("OpeningStock:DriedMeat",-1)>=0));
                var ids=RoadFounding.Corridor(map.WorldMap,TradeFounding.Sill,WorldMap.ToZoneID(10,11),
                    WorldMap.ToZoneID(10,12),WorldMap.ToZoneID(10,13),TradeFounding.Tally)
                    .Where(id=>TravelPlanner.CanSurveyTerrain(map.WorldMap,id) && map.GetZone(id)!=null).ToArray();
                var to=map.GetZone(TradeFounding.Tally).GetEntitiesWithTag("Creature").Single(e=>e.BlueprintName=="Merchant");
                var probe=scope.Factory.CreateEntity("GleanersPorter");
                foreach (string role in new[] { "Provisioner","Merchant","Innkeeper" })
                {
                    var counter=actors.Single(e=>e.BlueprintName==role);
                    var trial=TravelPlanner.Plan(map,probe,ids,TradePosts.Stances(counter),TradePosts.Stances(to),
                        new WalkRules{ExtraWeight=2});
                    if (!trial.Success || trial.ExposedVisits>0) continue;
                    var back=TravelPlanner.Plan(map,probe,ids,new[] {trial.Steps[trial.Steps.Count-1]},new[] {trial.Steps[0]});
                    Assert.True(!back.Success || back.ExposedVisits>0 ||
                        world.GetProperty("RoadHold:"+TradeFounding.RationRoad)=="No counter space");
                }
                return;
            }
            Assert.AreEqual(TenderKind.Drams,Tender.For(south.Home));
            var old = south.Home.SpatialZone.GetEntitiesWithTag("Creature").Single(e=>e.BlueprintName=="Provisioner");
            if (south.Home!=old)
            {
                Assert.That(south.Home.BlueprintName,Is.EqualTo("Merchant").Or.EqualTo("Innkeeper"));
                Assert.AreEqual(-1,old.GetIntProperty("OpeningStock:DriedMeat",-1));
            }
            int untouched = CommercialStock.Read(old,"DriedMeat").Ordinary;
            var budget = south.Home.GetIntProperty("OpeningStock:DriedMeat",-1);
            Assert.That(budget, Is.InRange(0,1));
            Assert.True(world.GetPart<EstablishedRoadPart>().TryGet(south.RoadID,out var road));
            Assert.True(new SparseTravelSurvey(map,south.Worker,2).Confirmed(road.Outward));
            Assert.True(new SparseTravelSurvey(map,south.Worker,0).Confirmed(road.Home));
            Assert.True(world.Parts.OfType<MarketSupplyPart>().Any(m=>m.Buyer==south.Home && m.Goods=="DriedMeat"));
            // Recheck every boundary, even ones outside the advertised corridors.
            // Ignore the carrier itself when the open approach is already in use.
            var actor = oil.FirstOrDefault()?.Worker ?? south.Worker;
            var terrain = new TravelGround(map, TradeFounding.Sill, actor, new WalkRules { ExtraWeight=1 });
            bool Clear(TravelPoint at) => terrain.Read(at,false).Risk==WalkRisk.Clear;
            var boundary = from x in Enumerable.Range(0, Zone.Width)
                           from y in Enumerable.Range(0, Zone.Height)
                           where x==0 || y==0 || x==Zone.Width-1 || y==Zone.Height-1
                           select new TravelPoint(TradeFounding.Sill,x,y);
            bool open = TravelPlanner.Plan(map,actor,new[] { TradeFounding.Sill },
                TradePosts.Stances(old).Where(Clear),boundary,new WalkRules
                { ExtraWeight=1, MayTraverse=(_,to)=>Clear(to) }).Success;
#if NET8_0_OR_GREATER
            Assert.False(open);
#endif
            if (!open)
            {
                Assert.IsEmpty(oil);
                Assert.AreNotSame(old,south.Home);
            }
            foreach (var line in oil)
            {
                Assert.AreSame(old,line.Home);
                Assert.True(world.GetPart<EstablishedRoadPart>().TryGet(line.RoadID,out var oilRoad));
                Assert.True(new SparseTravelSurvey(map,line.Worker,1).Confirmed(oilRoad.Outward));
                Assert.True(new SparseTravelSurvey(map,line.Worker,line.ReturnWeight).Confirmed(oilRoad.Home));
            }
            foreach (var id in new[] { TradeFounding.FirstRoad, TradeFounding.OilRoad })
                if (!oil.Any(line=>line.RoadID==id))
                    Assert.That(world.GetProperty("RoadHold:"+id),Is.EqualTo("Danger").Or.EqualTo("NoWalk"));
            long money = Money();
            for(int i=1; i<=50; i++)
            {
                clock.AdvanceClock(i*2*WorldClock.DayLengthTicks-1-clock.TickCount);
                Assert.AreEqual(i,world.GetPart<PreservationPart>().Batches,Report());
                Assert.AreEqual(i,south.Departures);
                if (south.Home!=old) Assert.AreEqual(untouched,CommercialStock.Read(old,"DriedMeat").Ordinary);
                Assert.AreEqual(money,Money());
            }
        }

        [TestCase("protected"), TestCase("overweight"), TestCase("withdrawn")]
        public void AWorkshopCannotClaimTheShopHammerAfterAFailedOpening(string reason)
        {
            Open(13,false);
            var zone = map.GetZone(TradeFounding.Cinderhold);
            var shop = zone.GetEntitiesWithTag("Creature").Single(e=>e.BlueprintName=="Weaponsmith");
            MerchantStockService.Reconcile(shop,zone,0);
            var hammer = CommercialStock.Read(shop,"Warhammer").FindLot(1);
            Assert.NotNull(hammer);
            var before = shop.GetPart<InventoryPart>().Objects.ToArray();
            int size = zone.GetReadOnlyEntities().Count();
            if (reason=="protected") hammer.SetTag("Owned");
            bool staged = false;
            Assert.False(BusinessAction.Try(tx =>
            {
                staged = LocalSupplyPart.TrySetUp(scope.Factory,shop,"IronSpikeComponent",3,
                    reason=="overweight" ? 100 : 50,tx,shopTool:hammer);
                return staged && reason!="withdrawn";
            }));
            Assert.AreEqual(reason=="withdrawn",staged);
            Assert.AreSame(shop,hammer.GetPart<PhysicsPart>().InInventory);
            CollectionAssert.AreEqual(before,shop.GetPart<InventoryPart>().Objects);
            Assert.False(shop.HasPart<LocalSupplyPart>());
            Assert.AreEqual(size,zone.GetReadOnlyEntities().Count());
        }

        [TestCase(9), TestCase(13)]
        public void ConstrainedCountersKeepTheStandingOrdersAndTheirRetailFloors(int seed)
        {
            Open(seed, false, 50);
            const int day = WorldClock.DayLengthTicks;
            long money = Money();
            var salt = world.GetPart<BarterCircuitPart>();
            var smith = Line(TradeFounding.SpikeRoad)?.Home;
            Assert.NotNull(smith, Report());
#if NET8_0_OR_GREATER
            Assert.NotNull(salt, Report());
            Assert.AreEqual(5,world.Parts.OfType<TradeServicePart>().Count());
#endif
            if (salt==null)
            {
                Assert.That(world.GetProperty("RoadHold:"+TradeFounding.SaltRoad),Is.EqualTo("Danger").Or.EqualTo("NoWalk"));
                Assert.False(world.HasPart<PreservationPart>());
            }
            else Assert.NotNull(world.GetPart<PreservationPart>(), Report());
            var producer = smith.GetPart<LocalSupplyPart>();
            var hammer = producer.Worker.GetPart<InventoryPart>().Objects.Single(x=>x.BlueprintName=="Warhammer");
            if (seed==9 && salt!=null)
            {
#if NET8_0_OR_GREATER
                Assert.AreEqual("Merchant",salt.Away.BlueprintName);
#endif
                Assert.That(salt.Away.BlueprintName,Is.EqualTo("Quartermaster").Or.EqualTo("Merchant")
                    .Or.EqualTo("Farmer").Or.EqualTo("WellKeeper"));
                var crew = world.Parts.OfType<MarketSupplyPart>().Single(m=>m.Buyer==salt.Away).Seller;
                Assert.True(CommercialExchange.Beside(crew,salt.Away));
                Assert.True(world.GetPart<EstablishedRoadPart>().TryGet(salt.RoadID,out var road));
                var at = crew.SpatialZone.GetEntityCell(crew);
                var spot = new TravelPoint(crew.SpatialZone.ZoneID,at.X,at.Y);
                Assert.False(road.Outward.Contains(spot) || road.Home.Contains(spot));
            }
            bool issued = smith.GetIntProperty("OpeningStock:IronSpikeComponent",-1)==-1;
#if NET8_0_OR_GREATER
            if (seed==13) Assert.True(issued);
#endif
            if (issued)
            {
                Assert.AreEqual(150,smith.GetPart<InventoryPart>().MaxWeight);
                Assert.AreEqual(0,CommercialStock.Read(smith,"Warhammer").Available);
                Assert.AreEqual(0,CommercialStock.Read(smith,"IronSpikeComponent").Available);
                Assert.AreEqual(0,producer.BatchesMade);
                int purse = TradeSystem.GetDrams(smith);
                clock.AdvanceClock(1);
                Assert.AreEqual(1,producer.BatchesMade);
                Assert.AreEqual(purse-10,TradeSystem.GetDrams(smith));
                Assert.AreEqual(1,CommercialStock.Read(smith,"IronSpikeComponent").Available);
            }
            for (int i=1; i<=50; i++)
            {
                clock.AdvanceClock(i*2*day-1-clock.TickCount);
                var state = Report();
                if (salt!=null)
                {
                    Assert.AreEqual(i,salt.Home.GetPart<ForwardStockPart>().Returns,state);
                    Assert.AreEqual(i,world.GetPart<PreservationPart>().Batches,state);
                    Assert.GreaterOrEqual(CommercialStock.Read(salt.Away,"PaleSalt").Ordinary,1);
                }
                foreach (var s in world.Parts.OfType<TradeServicePart>())
                {
                    bool stranded = salt==null && s.RoadID==TradeFounding.RationRoad;
                    Assert.AreEqual(stranded ? 1 : i,s.Departures,state);
                    var receipt = FreightStopsPart.Order(s.Away,s.LastOrderID);
                    Assert.AreEqual(CommercialPhase.Accepted,receipt.Phase,state);
                    if (stranded) Assert.Less(receipt.UsedAt,0,state);
                    else Assert.GreaterOrEqual(receipt.UsedAt,receipt.ReceivedAt,state);
                }
                Assert.GreaterOrEqual(CommercialStock.Read(smith,"IronSpikeComponent").Ordinary,2);
                Assert.AreEqual(money,Money(),state);
                Assert.AreSame(producer.Worker,hammer.GetPart<PhysicsPart>().InInventory);
            }
            Assert.AreEqual(50,producer.BatchesMade);
        }
    }
}
