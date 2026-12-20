using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        Entity SaltPan => world.GetPart<EvaporationCyclePart>().Source;
        EvaporationBedPart SaltBed => SaltPan.GetPart<EvaporationBedPart>();
        LiquidPoolPart PanBrine => SaltPan.GetPart<LiquidPoolPart>();
        GatheringShiftPart SaltShift => world.Parts.OfType<GatheringShiftPart>().Single(s => s.Source == SaltPan);
        MarketSupplyPart SaltSupply => world.Parts.OfType<MarketSupplyPart>().Single(s => s.Goods == "PaleSalt");
        BarterDemandPart SaltOffer => SaltSupply.Buyer.GetPart<BarterDemandPart>();
        InventoryPart PanPack => SaltShift.Worker.GetPart<InventoryPart>();

        void AtPan()
        {
            clock.AdvanceClock(RenewalDay + RenewalDay / 2 - clock.TickCount);
            Assert.AreEqual(1, SaltOffer.Received);
            Assert.Zero(SaltOffer.Consumed);
            Assert.True(SaltBed.Crusted);
            Assert.False(SaltBed.CanReach(SaltShift.Worker));
            for (int i = 0; i < 180 && SaltShift.Worker.GetPart<JourneyPart>()?.PendingVisit < 0; i++)
            {
                Assert.IsEmpty(PanPack.Objects);
                clock.AdvanceClock(10);
            }
            Assert.True(SaltShift.Worker.GetPart<JourneyPart>()?.PendingVisit >= 0);
            Assert.True(SaltBed.CanReach(SaltShift.Worker));
            Assert.IsEmpty(PanPack.Objects);
        }

        [Test]
        public void SaltPanRequiresTheTripAndTheSameMeasureReturnsToTallyAfterContinue()
        {
            Open(64, true, 50, true, renewable: true);
            var funds = Money();
            Assert.AreSame(SaltShift.Worker, SaltSupply.Seller);
            Assert.AreEqual(4, PanBrine.Volume);
            Assert.True(SaltPan.SpatialZone.TileState.HasCoating(SaltBed.X, SaltBed.Y, "brine"));
            Assert.IsEmpty(PanPack.Objects);
            clock.AdvanceClock(SaltShift.NextTick);
            Assert.Zero(PanBrine.Volume);
            Assert.False(SaltPan.SpatialZone.TileState.HasCoating(SaltBed.X, SaltBed.Y, "brine"));
            Assert.True(SaltBed.Crusted);
            Assert.False(SaltShift.Worker.HasPart<JourneyPart>(), "No delivery yet");
            AtPan();
            string payment = SaltOffer.LastReceived.ID;
            Reload();
            Assert.AreEqual(payment, SaltOffer.LastReceived.ID);
            Assert.AreEqual(1, SaltBed.Dried);
            Assert.True(SaltBed.CanReach(SaltShift.Worker));
            Assert.False(BusinessAction.Try(tx => SaltShift.Crop.TryGather(SaltShift.Worker, 1, clock.TickCount, tx)));
            clock.AdvanceClock(10);
            Assert.AreEqual(1, SaltShift.Crop.Gathered);
            Assert.False(SaltBed.Crusted);
            var salt = PanPack.Objects.Single();
            Assert.AreEqual("PaleSalt", salt.BlueprintName);
            Assert.Zero(SaltSupply.Sold);
            Reload();
            clock.AdvanceClock(SaltSupply.NextTick - 1 - clock.TickCount);
            Assert.AreEqual(salt.ID, PanPack.Objects.Single().ID);
            Assert.False(WorkerCalendarPart.Booked(SaltShift.Worker));
            Assert.True(CommercialStock.Read(SaltSupply.Buyer, "DriedMeat").Offers(SaltOffer.LastReceived, 1));
            clock.AdvanceClock(1);
            Assert.AreEqual(1, SaltSupply.Sold);
            Assert.IsEmpty(PanPack.Objects);
            Assert.AreEqual(1, SaltOffer.Consumed);
            Assert.AreEqual(salt.ID, SaltOffer.Export.ID);
            Assert.True(CommercialStock.Read(SaltSupply.Buyer, "PaleSalt").Offers(SaltOffer.Export, 1));
            Reload();
            var route = world.GetPart<BarterCircuitPart>();
            clock.AdvanceClock(route.NextTick - clock.TickCount);
            Assert.AreEqual(salt.ID, route.Worker.GetPart<ExchangeDutyPart>().Taken.ID);
            clock.AdvanceClock(4 * RenewalDay - 1 - clock.TickCount);
            Assert.AreEqual(salt.ID, route.Home.GetPart<ForwardStockPart>().LastReturnedID);
            Assert.AreEqual(2, SaltSupply.Sold);
            Assert.AreEqual(funds, Money());
        }

        [Test]
        public void SaltPanKeepsTheCrustIfTheInventoryCommitFails()
        {
            Open(64, true, 50, true, renewable: true);
            AtPan();
            bool scraped = false;
            Assert.False(BusinessAction.Try(tx =>
            {
                Assert.True(SaltBed.StageScrape(SaltShift.Worker, SaltShift.Goods, tx));
                tx.ApplyAtCommit(() =>
                {
                    scraped = !SaltBed.Crusted;
                    throw new System.InvalidOperationException("Late veto");
                }, () => { });
                return true;
            }));
            Assert.True(scraped);
            Assert.True(SaltBed.Crusted);
            Assert.IsEmpty(PanPack.Objects);
            clock.AdvanceClock(10);
            Assert.False(SaltBed.Crusted);
            Assert.AreEqual(1, SaltShift.Crop.Gathered);
        }

        [Test]
        public void SaltPanFiniteControlKeepsItsOpeningKitAndNoRenewal()
        {
            Open(64, true, 3, true, renewable: false);
            Assert.IsNull(world.GetPart<EvaporationCyclePart>());
            var stock = SaltSupply.Seller.GetPart<InventoryPart>();
            Assert.AreEqual(3, stock.Objects.Sum(BarterDeal.Units));
            clock.AdvanceClock(8 * RenewalDay - 1);
            Assert.AreEqual(3, SaltSupply.Sold);
            Assert.IsEmpty(stock.Objects);
        }

        [TestCase(false), TestCase(true)]
        public void SaltPanMissingReceiptNeverConsumesAnotherMeal(bool alreadyCarrying)
        {
            Open(64, true, 50, true, renewable: true);
            AtPan();
            if (alreadyCarrying) clock.AdvanceClock(10);
            var pack = SaltSupply.Buyer.GetPart<InventoryPart>();
            var meal = SaltOffer.LastReceived;
            Assert.True(pack.RemoveObject(meal));
            var spare = scope.Factory.CreateEntity("DriedMeat");
            Assert.True(pack.AddRetrievedObject(spare));
            clock.AdvanceClock(4 * RenewalDay - 1 - clock.TickCount);
            Assert.False(WorkerCalendarPart.Booked(SaltShift.Worker));
            Assert.AreEqual(alreadyCarrying ? 1 : 0, SaltShift.Crop.Gathered);
            Assert.AreEqual(alreadyCarrying ? 1 : 0, PanPack.Objects.Count);
            Assert.Zero(SaltSupply.Sold);
            Assert.Zero(SaltOffer.Consumed);
            Assert.True(pack.Objects.Contains(spare));
            Assert.True(pack.AddRetrievedObject(meal));
            clock.AdvanceClock(RenewalDay);
            Assert.AreEqual(1, SaltShift.Crop.Gathered);
            Assert.AreEqual(1, SaltSupply.Sold);
            Assert.AreEqual(1, SaltOffer.Consumed);
            Assert.IsEmpty(PanPack.Objects);
            Assert.True(pack.Objects.Contains(spare));
        }

        [Test]
        public void SaltPanPlayerCanDrawBrineAndDelayProductionWithoutDrainingWells()
        {
            bool initialize = !LiquidRegistry.IsInitialized;
            if (initialize) LiquidRegistry.Initialize(System.IO.File.ReadAllText(System.IO.Path.Combine(
                UnityEngine.Application.dataPath, "Resources/Content/Data/LiquidDefinitions/brine.json")));
            try
            {
                Open(64, true, 50, true, renewable: true);
                var cell = Meet(SaltPan);
                Assert.False(SaltPan.HasPart<WellPart>());
                var drinkingWater = map.ActiveZone.GetReadOnlyEntitiesWithPart<WellPart>().ToDictionary(
                    well => well, well => (well.GetPart<WellPart>().Stock, well.GetPart<LiquidPoolPart>()?.Volume));
                Assert.IsNotEmpty(drinkingWater);
                var flask = scope.Factory.CreateEntity("PhysicalObject");
                flask.SetTag("Item");
                flask.GetPart<PhysicsPart>().Takeable = true;
                flask.AddPart(new LiquidVesselPart());
                Assert.True(player.GetPart<InventoryPart>().AddObject(flask));
                for (int i = 0; i < 2; i++)
                {
                    SaltPan.GetPart<TileStateSourcePart>().Seed(map.ActiveZone, cell.X, cell.Y);
                    var fill = InventorySystem.GetActions(player, flask).Single(a => a.Name == "FillLiquid" && a.VisibleWorldTarget == SaltPan);
                    Assert.True(InventorySystem.PerformAction(player, flask, fill.Command, map.ActiveZone));
                    Assert.Zero(PanBrine.Volume);
                    Assert.IsEmpty(SaltPan.GetPart<TileStateSourcePart>().EffectiveCoating);
                    Assert.False(map.ActiveZone.TileState.HasCoating(cell.X, cell.Y, "brine"));
                    clock.AdvanceClock((i + 1) * RenewalDay - 1 - clock.TickCount);
                    Assert.Zero(SaltBed.Dried);
                    Assert.Zero(SaltSupply.Sold);
                    clock.AdvanceClock(1);
                    Assert.AreEqual(4, PanBrine.Volume);
                }
                foreach (var entry in drinkingWater)
                {
                    Assert.AreEqual(entry.Value.Stock, entry.Key.GetPart<WellPart>().Stock);
                    Assert.AreEqual(entry.Value.Item2, entry.Key.GetPart<LiquidPoolPart>()?.Volume);
                }
                Assert.AreEqual(8, flask.GetPart<LiquidVesselPart>().Volume);
                Assert.AreEqual("brine", flask.GetPart<LiquidVesselPart>().LiquidId);
                Assert.AreEqual(1, SaltOffer.Received);
                Assert.Zero(SaltOffer.Consumed);
                player.SpatialZone.RemoveEntity(player);
                map.SetActiveZone(map.CachedZones["Overworld.10.10.1"]);
                SettlementRuntime.ActiveZone = map.ActiveZone;
                Assert.True(map.ActiveZone.AddEntity(player, 2, 2));
                Reload();
                clock.AdvanceClock(RenewalDay - 1);
                Assert.AreEqual(1, SaltSupply.Sold);
                Assert.AreEqual(12, SaltBed.Supplied);
                Assert.AreEqual(1, SaltBed.Dried);
            }
            finally { if (initialize) LiquidRegistry.ResetForTests(); }
        }

        [TestCase(true), TestCase(false)]
        public void SaltPanBlockedRimPreservesTheDeliveryAndRetries(bool byPlayer)
        {
            Open(64, true, 50, true, renewable: true);
            var origin = player.SpatialZone;
            var zone = SaltPan.SpatialZone;
            var rim = SaltBed.Approach(zone.GetEntityCell(SaltPan));
            var blocker = byPlayer ? player : scope.Factory.CreateEntity("Wall");
            if (byPlayer)
            {
                Assert.True(origin.TryTransferEntityTo(player, zone, rim.X, rim.Y));
                map.SetActiveZone(zone);
                SettlementRuntime.ActiveZone = zone;
            }
            else Assert.True(zone.AddEntity(blocker, rim.X, rim.Y));
            clock.AdvanceClock(4 * RenewalDay - 1);
            Assert.AreSame(zone.GetCell(rim.X, rim.Y), zone.GetEntityCell(blocker));
            Assert.AreSame(zone.GetEntityCell(SaltShift.Workplace), zone.GetEntityCell(SaltShift.Worker));
            Assert.True(SaltBed.Crusted);
            Assert.AreEqual(1, SaltBed.Dried);
            Assert.Zero(SaltShift.Crop.Gathered);
            Assert.AreEqual(1, SaltOffer.Received);
            Assert.Zero(SaltOffer.Consumed);
            if (byPlayer)
            {
                Assert.True(zone.TryTransferEntityTo(player, origin, 2, 2));
                map.SetActiveZone(origin);
                SettlementRuntime.ActiveZone = origin;
            }
            else zone.RemoveEntity(blocker);
            clock.AdvanceClock(RenewalDay);
            Assert.AreEqual(1, SaltSupply.Sold);
            Assert.AreEqual(1, SaltOffer.Consumed);
        }

        [Test]
        public void SaltPanDoesNotDryFrozenOrContaminatedLiquid()
        {
            Open(64, true, 50, true, renewable: true);
            var heat = SaltPan.GetPart<ThermalPart>();
            heat.Temperature = heat.FreezeTemperature;
            clock.AdvanceClock(WorldClock.BandLengthTicks);
            Assert.Zero(SaltBed.Dried);
            heat.Temperature = 15;
            var intruder = scope.Factory.CreateEntity("BrinePool");
            intruder.GetPart<LiquidPoolPart>().LiquidId = "oil";
            var zone = SaltPan.SpatialZone;
            Assert.True(zone.AddEntity(intruder, SaltBed.X, SaltBed.Y));
            clock.AdvanceClock(RenewalDay);
            Assert.Zero(SaltBed.Dried);
            Assert.AreEqual(4, PanBrine.Volume);
            zone.RemoveEntity(intruder);
            clock.AdvanceClock(RenewalDay);
            Assert.AreEqual(1, SaltBed.Dried);
            Assert.Zero(PanBrine.Volume);
            Assert.True(SaltBed.Crusted);
            Assert.Zero(SaltSupply.Sold);
            clock.AdvanceClock(RenewalDay / 2);
            Assert.AreEqual(1, SaltShift.Crop.Gathered);
        }

        [Test]
        public void SaltPanIdleTownKeepsOneDepositWithoutCreatingAWorker()
        {
            Open(11, false, 50, true, renewable: true);
            Assert.IsNull(world.GetPart<BarterCircuitPart>());
            Assert.False(SaltPan.HasPart<LocalYieldPart>());
            clock.AdvanceClock(12 * RenewalDay);
            Assert.True(SaltBed.Crusted);
            Assert.AreEqual(4, SaltBed.Supplied);
            Assert.AreEqual(1, SaltBed.Dried);
            Assert.IsFalse(world.Parts.OfType<MarketSupplyPart>().Any(s => s.Goods == "PaleSalt"));
        }
    }
}
