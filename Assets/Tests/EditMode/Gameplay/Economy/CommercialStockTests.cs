using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class CommercialStockTests : FiftyWorldFixture
    {
        EntityFactory savedTrader, savedStock, savedConversation;

        [SetUp] public void Begin()
        {
            savedTrader = TraderPart.Factory; savedStock = TraderRestockSystem.Factory;
            savedConversation = ConversationActions.Factory;
            TraderPart.Factory = null; TraderRestockSystem.Factory = ConversationActions.Factory = Factory;
            Zone.ZoneID = "Overworld.10.10.0";
            PlaceConditionCatalog.Reset();
        }
        [TearDown] public void End()
        {
            TraderPart.Factory = savedTrader; TraderRestockSystem.Factory = savedStock;
            ConversationActions.Factory = savedConversation; PlaceConditionCatalog.Reset();
        }
        Entity Shop(string role = "Provisioner")
        {
            var owner = Place(role);
            owner.GetPart<InventoryPart>().MaxWeight = 1000;
            TradeSystem.SetDrams(owner, 100);
            Assert.True(MerchantStockService.Reconcile(owner, Zone, 10));
            return owner;
        }

        [Test] public void TwoBuyersSeeTheSameOneAndAPlayerViewHasPriority()
        {
            var shop = Shop();
            var oil = shop.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == "LampOil");
            var stack = oil.GetPart<StackerPart>();
            Assert.AreEqual(3, stack.StackCount);
            stack.StackCount++;
            for (int i = 0; i < 2; i++)
            {
                var reading = CommercialStock.Read(shop, "LampOil", 2);
                Assert.AreEqual(3, reading.Retained); Assert.AreEqual(1, reading.Available);
                Assert.AreSame(oil, reading.FindLot(1)); Assert.IsNull(reading.FindLot(2));
            }
            using (MerchantStockService.BeginView(shop))
                Assert.AreEqual(0, CommercialStock.Read(shop, "LampOil").Available);
            Assert.AreEqual(4, stack.StackCount);
            Assert.AreEqual(1, CommercialStock.Read(shop, "LampOil").Available);
            Assert.AreEqual(0, CommercialStock.Read(shop, "LampOil", 4).Available);
        }

        [Test] public void OneLotWithOverlappingExclusionsIsNeverCounted()
        {
            var shop = Shop();
            var pack = shop.GetPart<InventoryPart>();
            var state = shop.GetPart<MerchantStockPart>();
            var oil = pack.Objects.Single(i => i.BlueprintName == "LampOil");
            oil.GetPart<StackerPart>().StackCount = 4;
            var special = Factory.CreateEntity("LampOil");
            Assert.True(pack.AddRetrievedObject(special));
            state.Specials.Add(special); state.SpecialKeys.Add("protected");
            Assert.True(MerchantStockService.IsSpecial(shop, special));
            Assert.AreEqual(1, CommercialStock.Read(shop, "LampOil").Available);
            special.AddPart(new LocalPorterReservationPart());
            Assert.AreEqual(1, CommercialStock.Read(shop, "LampOil").Available);
            oil.AddPart(new LocalPorterReservationPart());
            Assert.AreEqual(0, CommercialStock.Read(shop, "LampOil").Available);
        }

        [Test] public void NoTradeEventsDuringInspection()
        {
            var shop = Shop();
            var oil = shop.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == "LampOil");
            oil.GetPart<StackerPart>().StackCount = 5;
            var probe = new CommercialStockProbe(); oil.AddPart(probe);
            for (int i = 0; i < 5; i++) CommercialStock.Read(shop, "LampOil");
            Assert.AreEqual(0, probe.Queries);
            Assert.False(TradeSystem.CanBeTraded(oil, Actor, shop, "Buy"));
            Assert.AreEqual(1, probe.Queries);
        }

        [Test] public void LitArchiveGrantFillsTheRetailMinimumOnce()
        {
            Zone.ZoneID = "Overworld.14.9.0";
            var shop = Shop("Scribe");
            var pack = shop.GetPart<InventoryPart>();
            Assert.AreEqual(1, CommercialStock.Read(shop, "InkVial").Retained);
            var manager = SettlementManager.Current ?? new SettlementManager();
            manager.GetOrCreateSettlement(Zone.ZoneID, new PointOfInterest(POIType.Village, "Quillhold", "Palimpsest", 2))
                .SetCondition("Quillhold.DesksLit", true);
            Assert.AreEqual(3, CommercialStock.Read(shop, "InkVial").Retained);
            PlaceConsequences.OnZoneEntered(Actor, Zone, true);
            var full = CommercialStock.Read(shop, "InkVial", 1);
            Assert.AreEqual(3, full.Ordinary); Assert.AreEqual(0, full.Available);
            var extra = Factory.CreateEntity("InkVial"); Assert.True(pack.AddRetrievedObject(extra));
            Assert.AreEqual(1, CommercialStock.Read(shop, "InkVial").Available);
            extra.GetPart<InkVialPart>().InkAmount = 2;
            Assert.AreEqual(0, CommercialStock.Read(shop, "InkVial").Available);
        }
    }

    public sealed class CommercialStockProbe : Part
    {
        public int Queries;
        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID != "CanBeTraded") return true;
            Queries++; return false;
        }
    }
}
