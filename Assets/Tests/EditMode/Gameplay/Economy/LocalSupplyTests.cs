using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class LocalSupplyTests : FiftyWorldFixture
    {
        EntityFactory savedTrader, savedStock, savedConversation;

        [SetUp]
        public void Begin()
        {
            savedTrader = TraderPart.Factory;
            savedStock = TraderRestockSystem.Factory;
            savedConversation = ConversationActions.Factory;
            TraderPart.Factory = null;
            TraderRestockSystem.Factory = ConversationActions.Factory = Factory;
            PlaceConditionCatalog.Reset();
        }

        [TearDown]
        public void End()
        {
            TraderPart.Factory = savedTrader;
            TraderRestockSystem.Factory = savedStock;
            ConversationActions.Factory = savedConversation;
            PlaceConditionCatalog.Reset();
        }

        Entity Shop(string goods)
        {
            bool oil = goods == "LampOil";
            Zone.ZoneID = oil ? "Overworld.10.10.0" : "Overworld.14.9.0";
            Entity merchant = Place(oil ? "Provisioner" : "Scribe");
            Assert.True(MerchantStockService.Reconcile(merchant, Zone, 10));
            return merchant;
        }

        static bool Attempt(Func<InventoryTransaction, bool> work)
        {
            var tx = new InventoryTransaction();
            try
            {
                if (!work(tx)) return false;
                tx.Commit();
                return true;
            }
            finally { if (!tx.IsCommitted) tx.Rollback(); }
        }

        LocalSupplyPart Open(string goods, int batches = 1)
        {
            var merchant = Shop(goods);
            int target = CommercialStock.Read(merchant, goods).Ordinary + 1;
            TradeSystem.SetDrams(merchant, 1000);
            var reserved = new TravelPoint(Zone.ZoneID, 10, 9);
            Assert.True(Attempt(tx => LocalSupplyPart.TrySetUp(Factory, merchant, goods, target, batches,
                tx, new[] { reserved })), "Open " + goods);
            var supply = merchant.GetPart<LocalSupplyPart>();
            Assert.NotNull(supply);
            Assert.AreNotEqual(Zone.GetCell(reserved.X, reserved.Y), Zone.GetEntityCell(supply.Worker));
            Assert.AreEqual(Zone.GetEntityCell(supply.Station), Zone.GetEntityCell(supply.Worker));
            Assert.False(supply.Station.HasPart<BotanicalInkDeskPart>());
            Assert.False(supply.Station.HasPart<OilStrainingPart>());
            return supply;
        }

        bool Produce(LocalSupplyPart supply) =>
            Attempt(tx => supply.TryProduce(Factory, WorldClock.CurrentTick, tx));

        [TestCase(0, 2), TestCase(1, 10), TestCase(2, 18)]
        public void StrainerUsesOwnOilFirstAndIsPaidOnlyForLaborAndPersonalInputs(int gathered, int fee)
        {
            var job = Open("LampOil", 0);
            var merchant = job.ParentEntity;
            var counter = merchant.GetPart<InventoryPart>();
            var worker = job.Worker.GetPart<InventoryPart>();
            for (int i = 0; i < gathered; i++) Assert.True(worker.AddObject(Factory.CreateEntity("FrogOil")));
            for (int i = 0; i < 2; i++) Assert.True(TradeSystem.SellToTrader(Actor, merchant, Carry("FrogOil")));
            int cash = TradeSystem.GetDrams(job.Worker);
            TradeSystem.SetDrams(merchant, fee);
            Assert.True(Produce(job));
            Assert.AreEqual(gathered, counter.Objects.Count(i => i.BlueprintName == "FrogOil"));
            Assert.IsEmpty(worker.Objects);
            Assert.AreEqual(cash + fee, TradeSystem.GetDrams(job.Worker));
            Assert.Zero(TradeSystem.GetDrams(merchant));
            Assert.AreEqual(job.Target, CommercialStock.Read(merchant, "LampOil").Ordinary);
        }

        [Test]
        public void ShopOilSurvivesShortageReservationCapacityFailureAndLateRollback()
        {
            var job = Open("LampOil", 0);
            var merchant = job.ParentEntity;
            var shop = merchant.GetPart<InventoryPart>();
            var worker = job.Worker.GetPart<InventoryPart>();
            var first = Carry("FrogOil");
            Assert.True(TradeSystem.SellToTrader(Actor, merchant, first));
            Assert.False(Produce(job));
            var second = Carry("FrogOil");
            Assert.True(TradeSystem.SellToTrader(Actor, merchant, second));
            var original = shop.Objects.ToArray();
            int cash = TradeSystem.GetDrams(merchant);
            var reservation = new LocalPorterReservationPart();
            second.AddPart(reservation);
            Assert.False(Produce(job));
            second.RemovePart(reservation);
            int max = worker.MaxWeight;
            worker.MaxWeight = 1;
            Assert.False(Produce(job));
            worker.MaxWeight = max;
            var tx = new InventoryTransaction();
            try
            {
                Assert.True(job.TryProduce(Factory, WorldClock.CurrentTick, tx));
                tx.BeforeCommit(() => false);
                Assert.Throws<InvalidOperationException>(tx.Commit);
            }
            finally { tx.Rollback(); }
            CollectionAssert.AreEqual(original, shop.Objects);
            Assert.IsEmpty(worker.Objects);
            Assert.AreSame(merchant, first.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(merchant, second.GetPart<PhysicsPart>().InInventory);
            Assert.Zero(job.BatchesMade);
            Assert.AreEqual(cash, TradeSystem.GetDrams(merchant));
            Assert.True(Produce(job));
        }

        void Day(int d) => Clock.RestoreSavedState(d * WorldClock.DayLengthTicks, true, Actor, Clock.GetSavedEntries());

        [TestCase("LampOil")]
        [TestCase("InkVial")]
        public void WorkshopOpensWithAHealthyProducer(string goods)
        {
            var worker = Open(goods).Worker;
            Assert.AreEqual("HP 20/20", HealthReadout.Describe(worker));
        }

        [TestCase("LampOil", 18, 2)]
        [TestCase("InkVial", 12, 3)]
        public void ThirtyDayFundedRunUsesFiniteInputsAndNeverRestocksForFree(string goods, int cost, int weight)
        {
            var supply = Open(goods, 30);
            var merchant = supply.ParentEntity;
            var worker = supply.Worker;
            var raw = worker.GetPart<InventoryPart>();
            var receiver = Place("Creature", 12, 10);
            TradeSystem.SetDrams(merchant, 30 * cost);
            int cash = TradeSystem.GetDrams(worker);
            Assert.AreEqual(30 * weight, raw.GetCarriedWeight());
            Assert.False(Attempt(tx => LocalSupplyPart.TryProvision(Factory, worker, goods, 1, tx)));

            for (int day = 0; day < 30; day++)
            {
                Day(day);
                Assert.True(Produce(supply), $"Day {day}");
                Assert.AreEqual(day + 1, supply.BatchesMade);
                Assert.AreEqual(supply.Target, CommercialStock.Read(merchant, goods).Ordinary);
                Assert.AreEqual((29 - day) * weight, raw.GetCarriedWeight());
                Assert.AreEqual((29 - day) * cost, TradeSystem.GetDrams(merchant));
                Assert.AreEqual(cash + (day + 1) * cost, TradeSystem.GetDrams(worker));
                var unit = merchant.GetPart<InventoryPart>().Objects.Last(i => i.BlueprintName == goods);
                Assert.AreEqual(1, BarterDeal.Units(unit));
                Assert.True(CommercialStock.Read(merchant, goods).Offers(unit, 1));
                Assert.True(Attempt(tx => CommercialExchange.MoveExact(merchant, receiver, unit, tx)));
                Assert.False(Produce(supply), "No second batch today");
            }
            Day(30);
            Assert.AreEqual(30, receiver.GetPart<InventoryPart>().Objects.Count(i => i.BlueprintName == goods));
            Assert.IsEmpty(raw.Objects);
            Assert.AreEqual(0, TradeSystem.GetDrams(merchant));
            Assert.True(Attempt(tx => { tx.DeferCurrencyTransfer(worker, merchant, cost); return true; }));
            Assert.False(Produce(supply), "Cash alone cannot replace exhausted ingredients");
            Assert.AreEqual(30, supply.BatchesMade);
            Assert.AreEqual(cost, TradeSystem.GetDrams(merchant));
        }

        [TestCase("LampOil")]
        [TestCase("InkVial")]
        public void MovedWorkerBeforeCommitRestoresExactIngredientsAndOutput(string goods)
        {
            var supply = Open(goods, 2);
            var merchant = supply.ParentEntity;
            var originals = supply.Worker.GetPart<InventoryPart>().Objects.ToArray();
            var before = originals.Select(BarterDeal.Units).ToArray();
            var tx = new InventoryTransaction();
            try
            {
                Assert.True(supply.TryProduce(Factory, WorldClock.CurrentTick, tx));
                Assert.False(Produce(supply));
                Assert.True(Zone.MoveEntity(supply.Worker, 17, 14));
                Assert.Throws<InvalidOperationException>(tx.Commit);
            }
            finally { tx.Rollback(); }
            Assert.AreEqual(0, supply.BatchesMade);
            Assert.AreEqual(-1, supply.LastDay);
            Assert.AreEqual(1000, TradeSystem.GetDrams(merchant));
            Assert.AreEqual(supply.Target - 1, CommercialStock.Read(merchant, goods).Ordinary);
            CollectionAssert.AreEqual(originals, supply.Worker.GetPart<InventoryPart>().Objects);
            CollectionAssert.AreEqual(before, originals.Select(BarterDeal.Units).ToArray());
            Assert.False(Produce(supply));
        }

        [TestCase("LampOil")]
        [TestCase("InkVial")]
        public void BusinessMustHaveRoomFundsAndAnAvailableWorker(string goods)
        {
            var supply = Open(goods, 2);
            var merchant = supply.ParentEntity;
            int raw = supply.Worker.GetPart<InventoryPart>().GetCarriedWeight();
            TradeSystem.SetDrams(merchant, supply.Price - 1);
            Assert.False(Produce(supply));
            TradeSystem.SetDrams(merchant, supply.Price);
            using (MerchantStockService.BeginView(merchant)) Assert.False(Produce(supply));
            var pack = merchant.GetPart<InventoryPart>();
            int capacity = pack.MaxWeight;
            pack.MaxWeight = pack.GetCarriedWeight();
            Assert.False(Produce(supply));
            pack.MaxWeight = capacity;
            Assert.True(Attempt(tx => WorkerCalendarPart.TryReserve(supply.Worker, "other", merchant.ID,
                0, 2, tx)));
            Assert.False(Produce(supply));
            Assert.True(Attempt(tx => WorkerCalendarPart.TryRelease(supply.Worker, "other", merchant.ID, tx)));
            Assert.AreEqual(0, supply.BatchesMade);
            Assert.AreEqual(raw, supply.Worker.GetPart<InventoryPart>().GetCarriedWeight());
            Assert.AreEqual(supply.Price, TradeSystem.GetDrams(merchant));
            Assert.True(Produce(supply));
            Day(1);
            TradeSystem.SetDrams(merchant, supply.Price);
            Assert.False(Produce(supply), "At target");
            Assert.AreEqual(1, supply.BatchesMade);
        }

        [TestCase("LampOil")]
        [TestCase("InkVial")]
        public void NoBenchNoWorkerNoMaterialsNoBusiness(string goods)
        {
            var supply = Open(goods);
            var ingredients = supply.Worker.GetPart<InventoryPart>().Objects;
            var first = ingredients[0];
            var reserved = new LocalPorterReservationPart();
            first.AddPart(reserved);
            Assert.False(Produce(supply), "Another claim owns a required unit");
            first.RemovePart(reserved);
            supply.Worker.GetStat("Hitpoints").BaseValue = 0;
            Assert.False(Produce(supply));
            supply.Worker.GetStat("Hitpoints").BaseValue = 20;
            Zone.RemoveEntity(supply.Station);
            Assert.False(Produce(supply));
            Assert.AreEqual(0, supply.BatchesMade);
            Assert.AreEqual(1000, TradeSystem.GetDrams(supply.ParentEntity));
        }

        [Test]
        public void ProtectedApproachesAndOverweightOpeningStockLeaveNoWorkshop()
        {
            var merchant = Shop("InkVial");
            var before = Zone.GetReadOnlyEntities().ToArray();
            Assert.False(Attempt(tx => LocalSupplyPart.TrySetUp(Factory, merchant, "InkVial", 2, 1,
                tx, TradePosts.Stances(merchant).ToArray())));
            Assert.False(Attempt(tx => LocalSupplyPart.TrySetUp(Factory, merchant, "InkVial", 2, 51, tx)));
            CollectionAssert.AreEquivalent(before, Zone.GetReadOnlyEntities());
            Assert.False(merchant.HasPart<LocalSupplyPart>());
        }
    }
}
