using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public class SillWellRepairOwnershipTests
    {
        const string Sill = SettlementSiteDefinitions.StartingVillageZoneId;
        const string Site = SettlementSiteDefinitions.MainWellSiteId;
        const string Hand = "RebuiltByHand.MainWell";
        static readonly string Contract = SettlementManager.ContractCondition(Site);
        static readonly MethodInfo QueueRepair = typeof(SettlementManager).GetMethod("QueueManualWellRepair", BindingFlags.Instance | BindingFlags.NonPublic);
        EntityFactory factory;
        SettlementManager manager;
        Zone village;
        Entity actor, keeper, manual, sand;
        InventoryPart Pack => actor.GetPart<InventoryPart>();
        RepairableSiteState Well => manager.GetSite(Sill, Site);

        [OneTimeSetUp]
        public void LoadFactory()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
        }

        [SetUp]
        public void Start()
        {
            var poi = new PointOfInterest(POIType.Village, "Sill", "Villagers", 1);
            manager = new SettlementManager(() => 25, _ => poi);
            manager.GetOrCreateSettlement(Sill, poi);
            ConversationActions.Factory = factory;
            PlaceConditionCatalog.LoadFromJson(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/PlaceConditions.json")));
            village = new Zone(Sill);
            actor = factory.CreateEntity("Player");
            keeper = factory.CreateEntity("WellKeeper");
            village.AddEntity(actor, 5, 5);
            village.AddEntity(keeper, 6, 5);
            manual = factory.CreateEntity("WellMaintenanceManual");
            sand = factory.CreateEntity("SilverSand");
            Assert.True(Pack.AddObject(manual));
            Assert.True(Pack.AddObject(sand));
        }

        [TearDown]
        public void CleanUp()
        {
            SettlementManager.ResetCurrent();
            PlaceConditionCatalog.Reset();
            ConversationActions.Factory = null;
        }

        bool Queue(InventoryTransaction tx, Func<bool> live = null) =>
            (bool)QueueRepair.Invoke(manager, new object[] { Sill, actor, manual, sand, tx, live });

        [Test]
        public void HandRebuildChangesPricesAndStocksTheKeeperWithoutTakingAConcern()
        {
            sand.GetPart<StackerPart>().StackCount = 2;
            Assert.AreEqual(1d, PlaceConsequences.PriceModifier(keeper));
            Assert.AreEqual(0, ConcernItems.CountCarried(keeper, "Waterskin"));
            var stock = factory.CreateEntity("Waterskin");
            int oldQuote = TradeSystem.GetBuyPrice(stock, .1, keeper);
            Assert.True(manager.ApplyRepairMethod(Sill, Site, RepairMethodId.ManualRepair, actor));
            Assert.AreEqual(1, sand.GetPart<StackerPart>().StackCount);
            Assert.Contains(manual, Pack.Objects);
            Assert.True(manager.HasExistingCondition(Sill, Hand));
            Assert.False(manager.HasExistingCondition(Sill, Contract));
            Assert.AreEqual(.97, PlaceConsequences.PriceModifier(keeper), .00001);
            Assert.Less(TradeSystem.GetBuyPrice(stock, .1, keeper), oldQuote);
            PlaceConsequences.OnZoneEntered(actor, village, arriving: true);
            Assert.AreEqual(2, ConcernItems.CountCarried(keeper, "Waterskin"));
            Assert.False(manager.ApplyRepairMethod(Sill, Site, RepairMethodId.ManualRepair, actor));
            Assert.AreEqual(1, sand.GetPart<StackerPart>().StackCount);
        }

        [TestCase("missing-manual")]
        [TestCase("replacement-sand")]
        [TestCase("moved")]
        [TestCase("new-site-state")]
        [TestCase("reserved")]
        public void PendingRepairChecksTheOriginalTermsAtSettlement(string change)
        {
            var tx = new InventoryTransaction();
            bool here = true;
            try
            {
                Assert.True(Queue(tx, () => here));
                switch (change)
                {
                    case "missing-manual": Pack.RemoveObject(manual); break;
                    case "replacement-sand":
                        Pack.RemoveObject(sand);
                        var replacement = factory.CreateEntity("SilverSand");
                        replacement.ID = sand.ID;
                        Assert.True(Pack.AddObject(replacement));
                        break;
                    case "moved": here = false; break;
                    case "new-site-state": Well.Stage = RepairStage.TemporarilyPurified; break;
                    case "reserved": sand.AddPart(new LocalPorterReservationPart()); break;
                }
                Assert.Throws<InvalidOperationException>(() => tx.Commit());
            }
            finally { tx.Rollback(); }
            Assert.False(manager.HasExistingCondition(Sill, Hand));
            Assert.AreNotEqual(RepairStage.StableRepair, Well.Stage);
            Assert.AreEqual(1, Pack.Objects.Count(item => item.BlueprintName == "SilverSand"));
            Assert.AreEqual(change != "replacement-sand", Pack.Objects.Contains(sand));
        }

        [Test]
        public void QueuingTwiceInOneTransactionCannotChargeTwiceOrPublishAnUndoneRepair()
        {
            sand.GetPart<StackerPart>().StackCount = 2;
            int notifications = 0;
            manager.SiteStateChanged += (_, __) => notifications++;
            var tx = new InventoryTransaction();
            try
            {
                Assert.True(Queue(tx));
                Assert.True(Queue(tx));
                Assert.Throws<InvalidOperationException>(() => tx.Commit());
            }
            finally { tx.Rollback(); }
            Assert.False(manager.HasExistingCondition(Sill, Hand));
            Assert.AreEqual(RepairStage.Fouled, Well.Stage);
            Assert.AreEqual(0, notifications);
            Assert.AreEqual(2, sand.GetPart<StackerPart>().StackCount);
            Assert.Contains(sand, Pack.Objects);
            Assert.Contains(manual, Pack.Objects);
        }

        [TestCase("reserved")]
        [TestCase("crafting")]
        [TestCase("foreign")]
        [TestCase("nested")]
        public void MaterialsMustBeLooseAndAvailableInTheActorsOwnPack(string reason)
        {
            if (reason == "reserved") sand.AddPart(new LocalPorterReservationPart());
            if (reason == "crafting") sand.AddPart(new CraftingMarkPart());
            if (reason == "foreign")
            {
                Pack.RemoveObject(sand);
                Assert.True(keeper.GetPart<InventoryPart>().AddObject(sand));
            }
            if (reason == "nested")
            {
                var bag = factory.CreateEntity("FieldSatchel");
                Assert.True(Pack.AddObject(bag));
                Pack.RemoveObject(sand);
                Assert.True(bag.GetPart<ContainerPart>().AddItem(sand));
            }
            Assert.False(manager.ApplyRepairMethod(Sill, Site, RepairMethodId.ManualRepair, actor));
            Assert.AreEqual(RepairStage.Fouled, Well.Stage);
            Assert.False(manager.HasExistingCondition(Sill, Hand));
        }

        [TestCase(RepairMethodId.Contracted)]
        [TestCase(RepairMethodId.ManualRepair)]
        public void FreeTeachingKeepsWhoRebuiltTheWell(RepairMethodId builder)
        {
            Assert.True(manager.ApplyRepairMethod(Sill, Site, builder, actor));
            var goods = Pack.Objects.ToArray();
            Assert.True(manager.ApplyRepairMethod(Sill, Site, RepairMethodId.TeachCaretaker, actor));
            CollectionAssert.AreEqual(goods, Pack.Objects);
            Assert.AreEqual(RepairStage.ImprovedWithCaretaker, Well.Stage);
            Assert.AreEqual(builder == RepairMethodId.Contracted, PlaceSites.ResolvedBy("Sill:MainWell:Contracted"));
            Assert.AreEqual(builder == RepairMethodId.ManualRepair, PlaceSites.ResolvedBy("Sill:MainWell:ManualRepair"));
            Assert.AreEqual(builder == RepairMethodId.Contracted ? 1.04 : .97, PlaceConsequences.PriceModifier(keeper), .00001);
        }

        [TestCase(RepairMethodId.ManualRepair, RepairStage.StableRepair, false, true)]
        [TestCase(RepairMethodId.TeachCaretaker, RepairStage.ImprovedWithCaretaker, false, false)]
        [TestCase(RepairMethodId.TeachCaretaker, RepairStage.ImprovedWithCaretaker, true, false)]
        public void RestoreUsesSavedEvidenceForTheCivicCondition(RepairMethodId lastMethod, RepairStage stage,
            bool contracted, bool hand)
        {
            Well.Stage = stage;
            Well.ResolvedByMethod = lastMethod;
            manager.SetCondition(Sill, Contract, contracted);
            if (contracted) manager.SetCondition(Sill, Hand, true);
            var serializer = typeof(SaveGraphSerializer);
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            using (var stream = new MemoryStream())
            {
                serializer.GetMethod("SaveSettlementManager", flags).Invoke(null, new object[] { manager, new SaveWriter(stream) });
                stream.Position = 0;
                manager = (SettlementManager)serializer.GetMethod("LoadSettlementManager", flags)
                    .Invoke(null, new object[] { new SaveReader(stream, null) });
            }
            typeof(SettlementManager).GetMethod("Activate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(manager, null);
            Assert.AreEqual(hand, manager.HasExistingCondition(Sill, Hand));
            Assert.AreEqual(contracted, manager.HasExistingCondition(Sill, Contract));
            Assert.AreEqual(hand, PlaceSites.ResolvedBy("Sill:MainWell:ManualRepair"));
            Assert.AreEqual(contracted, PlaceSites.ResolvedBy("Sill:MainWell:Contracted"));
        }
    }
}
