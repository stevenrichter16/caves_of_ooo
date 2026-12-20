using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;
using static CavesOfOoo.Core.TradeFounding;

namespace CavesOfOoo.Tests
{
    public sealed class GantryTradeTests
    {
        EntityFactory oldFactory;
        Entity oldWorld, world, player;
        TurnManager previous, clock;
        Zone oldZone;
        DensityLootTestScope scope;
        OverworldZoneManager map;
        const int Day = WorldClock.DayLengthTicks;
        TradeServicePart Line(string id) => world.Parts.OfType<TradeServicePart>().SingleOrDefault(p => p.ServiceID == id);
        EquipmentAppointmentPart Appointment(string use) => world.Parts.OfType<EquipmentAppointmentPart>().Single(p => p.Use == use);
        PaidCounterWorkPart Service(string use) => Appointment(use).Merchant.Parts.OfType<PaidCounterWorkPart>()
            .Single(job => job.Use == use);

        [SetUp] public void Begin()
        {
            oldWorld = TurnManager.World; previous = TurnManager.Active; oldZone = SettlementRuntime.ActiveZone;
            oldFactory = TraderRestockSystem.Factory;
            scope = new DensityLootTestScope();
            FactionManager.Initialize(File.ReadAllText(Path.Combine(Application.dataPath,"Resources/Content/Data/Factions.json")));
            TraderRestockSystem.Factory = scope.Factory;
        }

        void Open(bool share = false, int rounds = 15)
        {
            scope.Seed(64); TraderPart.Rng = null;
            clock = new TurnManager();
            TurnManager.World = world = new Entity { BlueprintName = "World", ID = "gantry-test" };
            world.SetTag("WorldEntity");
            map = OverworldZoneManager.CreateDetached(scope.Factory, 64, true);
            map.SetTurnProvider(() => clock.TickCount);
            var underground = new Zone("Overworld.10.10.1");
            map.SetActiveZone(underground);
            SettlementRuntime.ActiveZone = underground;
            player = scope.Factory.CreateEntity("Player");
            Assert.True(underground.AddEntity(player, 2, 2));
            clock.RestoreSavedState(0, true, player, new List<TurnManager.SavedTurnEntry>
                { new TurnManager.SavedTurnEntry { Entity = player, Energy = 1000 } });
            if (share) Assert.NotNull(Start(map, clock, world, true, rounds));
            StartGantry(map, clock, world, rounds);
            Assert.NotNull(Line(SpikeRoad), "spike " + world.GetProperty("RoadHold:" + SpikeRoad));
            Assert.NotNull(Line(OilRoad), "oil " + world.GetProperty("RoadHold:" + OilRoad));
        }

        [TearDown] public void End()
        {
            scope?.Dispose(); TraderRestockSystem.Factory = oldFactory;
            FactionManager.Reset(); TurnManager.World = oldWorld; SettlementRuntime.ActiveZone = oldZone;
            typeof(TurnManager).GetProperty("Active").SetValue(null, previous);
        }

        void Continue()
        {
            using var file = new MemoryStream();
            GameSessionState.Capture("gantry", "test", map, clock, player, world: world).Save(new SaveWriter(file));
            file.Position = 0;
            var restored = GameSessionState.Load(new SaveReader(file, scope.Factory));
            player = restored.Player; map = restored.ZoneManager; clock = restored.TurnManager;
            TurnManager.World = world = restored.World; SettlementRuntime.ActiveZone = map.ActiveZone;
        }

        string State()
        {
            return string.Join(", ",world.Parts.OfType<TradeServicePart>().Select(line =>
                $"{line.ServiceID} {line.Departures}/{line.Windows}, {line.Hold}, " +
                $"worker {line.Worker.SpatialZone?.ZoneID} {line.Worker.GetPart<JourneyPart>()?.Cursor}, " +
                $"produced {line.Home.GetPart<LocalSupplyPart>()?.BatchesMade}, " +
                $"payer {TradeSystem.GetDrams(line.Away)}")) +
                $" case {Service(CaseRepair).Completed} light {Service(LampRefill).Completed}";
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BothServicesOperateWithoutAPlayerPurchase(bool share)
        {
            Open(share);
            var buyer = Appointment(CaseRepair).Customer;
            var pack = buyer.GetPart<InventoryPart>();
            Assert.AreEqual(15, pack.Objects.Count(item => item.GetPart<ContainerPart>()?.NeedsRepair == true));
            Assert.AreEqual(480, TradeSystem.GetDrams(buyer));
            Assert.AreEqual(3, CommercialStock.Read(Line(SpikeRoad).Home, "IronSpikeComponent").Ordinary);
            Assert.AreEqual(share ? 2 : 1, Line(OilRoad).Home.GetIntProperty("OpeningStock:LampOil"));
            clock.AdvanceClock(2 * Day);
            TestContext.WriteLine(State());
            Continue();
            clock.AdvanceClock(28 * Day);
            TestContext.WriteLine(State());
            Assert.AreEqual(15, Service(CaseRepair).Completed, State());
            Assert.AreEqual(15, Service(LampRefill).Completed, State());
            Assert.AreSame(Appointment(CaseRepair).Merchant, Appointment(LampRefill).Merchant);
            Assert.AreSame(Appointment(CaseRepair).Customer, Appointment(LampRefill).Customer);
            buyer = Appointment(CaseRepair).Customer;
            pack = buyer.GetPart<InventoryPart>();
            Assert.AreEqual(Service(CaseRepair).Completed,
                pack.Objects.Count(item => item.GetPart<ContainerPart>()?.IsLocked == false));
            Assert.AreEqual(Service(LampRefill).Completed * 25, pack.Objects.Sum(o=>o.GetPart<FuelPart>()?.FuelMass ?? 0));
            Assert.AreEqual(480 - Service(CaseRepair).Earned - Service(LampRefill).Earned, TradeSystem.GetDrams(buyer));
            Assert.AreEqual(0, TradeSystem.GetDrams(buyer));
            Assert.AreEqual(15, Line(SpikeRoad).Home.GetPart<LocalSupplyPart>().BatchesMade);
            Assert.AreEqual(share ? 30 : 15, Line(OilRoad).Home.GetPart<LocalSupplyPart>().BatchesMade);
            Assert.AreEqual(15, Line(SpikeRoad).Departures);
            Assert.AreEqual(15, Line(OilRoad).Departures);
            Assert.AreEqual(30, Appointment(CaseRepair).Merchant.Parts.OfType<CommercialOrderPart>()
                .Count(order => order.Phase == CommercialPhase.Accepted && order.UsedAt >= order.ReceivedAt
                    && order.ConsumedBy == buyer.ID));
            clock.AdvanceClock(3 * Day);
            Assert.AreEqual(15, Line(SpikeRoad).Departures);
            Assert.AreEqual(15, Line(OilRoad).Departures);
            Assert.AreEqual(0, TradeSystem.GetDrams(buyer));
            Assert.AreEqual("Overworld.10.10.1", player.SpatialZone.ZoneID);
        }

        void TrialTerms()
        {
            var cases = Appointment(CaseRepair);
            var repair = ShopSupplyPart.Find(cases.Merchant, CaseRepair);
            var lights = ShopSupplyPart.Find(cases.Merchant, LampRefill);
            repair.ContractPrice = 8; repair.LandedLimit = Service(CaseRepair).Fee = 10;
            lights.ContractPrice = 6; lights.LandedLimit = Service(LampRefill).Fee = 8;
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void OlderRepairCanWinTheLastTenDramsUnlessTheSupplierCannotShip(bool reverse, bool unavailable)
        {
            Open();
            TrialTerms();
            var spike = Line(SpikeRoad);
            var oil = Line(OilRoad);
            var exchange = spike.Away;
            var repair = Appointment(CaseRepair);
            TradeSystem.SetDrams(exchange, 0);
            if (reverse) { world.RemovePart(spike); world.AddPart(spike); }
            spike.NextTick = 0;
            spike.Review(0);
            Assert.AreEqual(ServiceHold.Funds, spike.Hold);
            Assert.AreEqual(0, spike.WaitingSince);
            // Trial starting inventory for one separate walk-in repair.
            var spare = scope.Factory.CreateEntity("IronSpikeComponent");
            Assert.True(exchange.GetPart<InventoryPart>().AddRetrievedObject(spare));
            int cash = TradeSystem.GetDrams(repair.Customer);
            Assert.True(BusinessAction.Try(tx => repair.TryServe(0, tx)));
            Assert.AreEqual(cash - 10, TradeSystem.GetDrams(repair.Customer));
            Assert.AreEqual(10, TradeSystem.GetDrams(exchange));
            if (unavailable)
            {
                var lot = CommercialStock.Read(spike.Home, "IronSpikeComponent").FindLot(1);
                Assert.True(BusinessAction.Try(tx => CommercialExchange.MoveExact(spike.Home, spike.Worker, lot, tx)));
            }
            oil.NextTick = 1;
            spike.NextTick = reverse ? 110 : 50;
            clock.AdvanceClock(1);
            Assert.AreEqual(unavailable ? ServiceHold.None : ServiceHold.OlderOrder, oil.Hold, State());
            Assert.AreEqual(unavailable ? 2 : 10, TradeSystem.GetDrams(exchange));
            Continue();
            clock.AdvanceClock(120);
            Assert.AreEqual(unavailable ? 0 : 1, Line(SpikeRoad).Departures, State());
            Assert.AreEqual(unavailable ? 1 : 0, Line(OilRoad).Departures, State());
            Assert.AreEqual(unavailable ? 2 : 0, TradeSystem.GetDrams(Line(OilRoad).Away));
            if (unavailable) return;
            // The next two payments come only from the delivered work.
            // Oil has waited longest at the second window. On the third,
            // a renewed ten-dram purse must again reach the older repair.
            clock.AdvanceClock(2 * Day);
            Assert.AreEqual(1, Line(SpikeRoad).Departures, State());
            Assert.AreEqual(1, Line(OilRoad).Departures, State());
            clock.AdvanceClock(2 * Day);
            Assert.AreEqual(2, Line(SpikeRoad).Departures, State());
            Assert.AreEqual(1, Line(OilRoad).Departures, State());
        }

        [Test]
        public void OneSillExportCannotBePromisedTwiceAndOldAgeSurvivesContinue()
        {
            Open(true);
            clock.AdvanceClock(Day);
            var supplier = Line(OilRoad).Home;
            var archive = Line(FirstRoad);
            var remaining = CommercialStock.Read(supplier,"LampOil");
            Assert.AreEqual(2, remaining.Available, State());
            var lot = remaining.FindLot(1);
            var maker = supplier.GetPart<LocalSupplyPart>().Worker;
            Assert.True(BusinessAction.Try(tx => CommercialExchange.MoveExact(supplier, maker, lot, tx)));
            Assert.AreEqual(1, CommercialStock.Read(supplier,"LampOil").Available);
            foreach (var appointment in world.Parts.OfType<CounterSchedulePart>()) appointment.Paused = true;
            archive.WaitingSince = Day-1;
            Continue();
            clock.AdvanceClock(3000);
            Assert.AreEqual(ServiceHold.OlderOrder, Line(OilRoad).Hold, State());
            Assert.AreEqual(0, Line(OilRoad).Departures);
            clock.AdvanceClock(Day);
            Assert.AreEqual(2, Line(FirstRoad).Departures, State());
            Assert.AreEqual(0, CommercialStock.Read(Line(OilRoad).Home, "LampOil").Available);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FailedServiceRestoresPaymentStockAndEquipment(bool repair)
        {
            Open();
            var wear = new RoadWearPart();
            world.AddPart(wear);
            var appointment = Appointment(repair ? CaseRepair : LampRefill);
            var client = appointment.Customer;
            var shop = appointment.Merchant;
            bool Filings() => TradePosts.Stances(shop).Any(p => wear.Sign(p, clock.TickCount) == RoadSign.Repair);
            int before = TradeSystem.GetDrams(client);
            var item = scope.Factory.CreateEntity(repair ? "IronSpikeComponent" : "LampOil");
            Assert.True(shop.GetPart<InventoryPart>().AddRetrievedObject(item));
            var tx = new InventoryTransaction();
            try
            {
                Assert.True(appointment.TryServe(clock.TickCount, tx));
                tx.ApplyAtCommit(() => throw new System.InvalidOperationException(), () => {});
                Assert.Throws<System.InvalidOperationException>(tx.Commit);
            }
            finally { tx.Rollback(); }
            Assert.AreEqual(before, TradeSystem.GetDrams(client));
            Assert.AreEqual(0, Service(appointment.Use).Completed);
            Assert.False(Filings());
            Assert.AreSame(shop, item.GetPart<PhysicsPart>().InInventory);
            var pack = client.GetPart<InventoryPart>();
            Assert.AreEqual(15, pack.Objects.Count(e => e.GetPart<ContainerPart>()?.NeedsRepair == true));
            Assert.AreEqual(0, pack.Objects.Sum(e => e.GetPart<FuelPart>()?.FuelMass ?? 0));
            Assert.True(BusinessAction.Try(t => appointment.TryServe(clock.TickCount, t)));
            Assert.AreEqual(1, Service(appointment.Use).Completed);
            Assert.AreEqual(repair, Filings());
        }

        [Test]
        public void LongRunAllotmentsFitAndCannotBeIssuedAgain()
        {
            Open(true, 50);
            void Weigh(Entity source, int pounds)
            {
                var pack = source.GetPart<LocalSupplyPart>().Worker.GetPart<InventoryPart>();
                Assert.AreEqual(pounds, pack.GetCarriedWeight());
                Assert.LessOrEqual(pounds, pack.MaxWeight);
                Assert.LessOrEqual(pounds, pack.GetMaxCarryWeight());
            }
            Weigh(Line(SpikeRoad).Home, 166);
            Weigh(Line(OilRoad).Home, 200);
            Weigh(Line(FirstRoad).Away, 150);
            var customer = Appointment(LampRefill).Customer;
            Assert.AreEqual(1600, TradeSystem.GetDrams(customer));
            Assert.AreEqual(125, customer.GetPart<InventoryPart>().GetCarriedWeight());
            StartGantry(map, clock, world, 50);
            Assert.AreSame(customer, Appointment(CaseRepair).Customer);
        }

        [Test]
        public void SmithRetainsTheHammerAndCannotDressAPointWithoutIt()
        {
            Open();
            var shop = Line(SpikeRoad).Home;
            var supply = shop.GetPart<LocalSupplyPart>();
            var pack = supply.Worker.GetPart<InventoryPart>();
            var hammer = pack.Objects.Single(e => e.BlueprintName == "Warhammer");
            Assert.True(pack.RemoveObject(hammer));
            clock.AdvanceClock(2*Day);
            Assert.AreEqual(0, supply.BatchesMade);
            Assert.AreEqual(15, pack.Objects.Where(e => e.BlueprintName == "RecoveredIronBlank").Sum(BarterDeal.Units));
            Assert.True(pack.AddRetrievedObject(hammer));
            Assert.True(BusinessAction.Try(tx => supply.TryProduce(scope.Factory, clock.TickCount, tx)));
            Assert.AreEqual(1, supply.BatchesMade);
            Assert.AreSame(supply.Worker, hammer.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(14, pack.Objects.Where(e => e.BlueprintName == "RecoveredIronBlank").Sum(BarterDeal.Units));
            Assert.AreEqual(10, TradeSystem.GetDrams(supply.Worker));
        }
    }
}
