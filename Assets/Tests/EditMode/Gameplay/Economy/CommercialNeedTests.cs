using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class CommercialNeedTests : FiftyWorldFixture
    {
        private EntityFactory oldTrader, oldStock;
        private const string Quench = WorkshopQuenchStock.Purpose;
        [SetUp] public void Begin()
        {
            oldTrader = TraderPart.Factory; oldStock = TraderRestockSystem.Factory;
            TraderPart.Factory = null; TraderRestockSystem.Factory = Factory;
            Zone.ZoneID = "Overworld.14.9.0";
        }
        [TearDown] public void End()
        { TraderPart.Factory = oldTrader; TraderRestockSystem.Factory = oldStock; }

        Entity Smith()
        {
            var smith = Place("Weaponsmith"); smith.GetPart<InventoryPart>().MaxWeight = 1000;
            TradeSystem.SetDrams(smith, 100);
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10));
            return smith;
        }
        [Test] public void EachValidAlternativeCompetesForOneOpeningAndDuplicateReportsCountOnce()
        {
            var smith = Smith();
            var pack = smith.GetPart<InventoryPart>();
            Assert.True(pack.AddObject(Factory.CreateEntity("FireMoss")));
            var reserved = new InboundFixture();
            smith.AddPart(reserved);
            var carrying = new InboundFixture();
            smith.AddPart(carrying);
            foreach (var material in WorkshopQuenchStock.Supported)
                Assert.AreEqual(1, CommercialNeed.Room(smith, Quench, Factory.CreateEntity(material.Blueprint), 11));
            var spoiled = Factory.CreateEntity("FrostLichen");
            spoiled.GetPart<ReagentPart>().PropertiesRaw = "cold:2, heat:2";
            Assert.Zero(CommercialNeed.Room(smith, Quench, spoiled, 11));
            Assert.True(pack.AddObject(Factory.CreateEntity("SparkRoot")));
            Assert.Zero(WorkshopQuenchStock.Room(smith));
            Assert.Zero(WorkshopQuenchStock.InTransit(smith));
            smith.RemovePart(reserved);
            Assert.Zero(WorkshopQuenchStock.Room(smith));
            carrying.Outstanding = 0;
            Assert.True(pack.AddObject(Factory.CreateEntity("FrostLichen")));
            Assert.AreEqual(3, WorkshopQuenchStock.Held(smith));
            Assert.Zero(WorkshopQuenchStock.Room(smith));
        }

        [Test] public void ARemoteClaimDoesNotFreezeTheSmithsOre()
        {
            var smith = Smith();
            smith.AddPart(new InboundFixture { Outstanding = 3 });
            var ore = Factory.CreateEntity("ChoirIron");
            Assert.True(smith.GetPart<InventoryPart>().AddObject(ore));
            Assert.Zero(WorkshopQuenchStock.Room(smith));
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks));
            Assert.True(smith.GetPart<MerchantStockPart>().Specials.Any(item => item.HasPart<EnhancementChoirIron>()));
            Assert.False(smith.GetPart<InventoryPart>().Objects.Contains(ore));
            Assert.Zero(WorkshopQuenchStock.Room(smith));
        }

        [Test] public void MissingFullAndExpiredSitesStayUntouched()
        {
            Zone.ZoneID = "Overworld.13.7.0";
            var buyer = Place("Quartermaster");
            var need = new PlaceDemandPart { Place = "Tine", SiteId = "Weir", Wants = "SalvagedTimber" };
            buyer.AddPart(need);
            var timber = Factory.CreateEntity("SalvagedTimber");
            var settlements = new SettlementManager();
            int Room() => CommercialNeed.Room(buyer, "site.Weir", timber, 100);
            for (int i = 0; i < 3; i++) Assert.Zero(Room());
            Assert.False(settlements.TryGetExistingSite(Zone.ZoneID, "Weir", out _));
            settlements.GetOrCreateSettlement(Zone.ZoneID, new PointOfInterest(POIType.Village, "Tine", "Palimpsest", 2));
            Assert.True(settlements.TryGetExistingSite(Zone.ZoneID, "Weir", out var site));
            site.Stage = RepairStage.Fouled;
            Assert.AreEqual(4, Room());
            need.Units = 4;
            for (int i = 0; i < 3; i++) Assert.Zero(Room());
            Assert.AreEqual(RepairStage.Fouled, site.Stage); Assert.Zero(need.Rounds); Assert.False(need.Staked);
            site.Stage = RepairStage.TemporarilyPurified; site.RelapseAtTurn = 99;
            need.Staked = true;
            for (int i = 0; i < 3; i++) Assert.Zero(Room());
            Assert.AreEqual(RepairStage.TemporarilyPurified, site.Stage); Assert.AreEqual(99, site.RelapseAtTurn);
            Assert.AreEqual(4, need.Units); Assert.True(need.Staked); Assert.Zero(need.Rounds);
        }

        private sealed class InboundFixture : Part, IInboundStock
        {
            public string Allocation => "fixture-1";
            public string Purpose => Quench;
            public int Outstanding { get; set; } = 1;
        }
    }
}
