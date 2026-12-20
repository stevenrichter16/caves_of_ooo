using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class GeneratedShopStockTests
    {
        private DensityLootTestScope scope;
        private EntityFactory oldFactory;

        [SetUp]
        public void SetUp()
        {
            oldFactory = TraderRestockSystem.Factory;
            scope = new DensityLootTestScope();
            TraderRestockSystem.Factory = scope.Factory;
            TraderPart.Rng = null;
        }

        [TearDown]
        public void TearDown()
        {
            TraderRestockSystem.Factory = oldFactory;
            scope.Dispose();
        }

        private Entity Restore(Entity actor)
        {
            using var stream = new MemoryStream();
            var writer = new SaveWriter(stream);
            writer.WriteEntityReference(actor);
            writer.WriteQueuedEntityBodies();
            stream.Position = 0;
            var reader = new SaveReader(stream, scope.Factory);
            var result = reader.ReadEntityReference();
            reader.ReadEntityBodies();
            return result;
        }

        [Test]
        public void ScribeStockSurvivesAnExtraPorterAndAnEarlierVisit()
        {
            var ordinary = OverworldZoneManager.CreateDetached(scope.Factory, 64, true);
            var first = Scribe(ordinary);
            Assert.NotNull(scope.Factory.CreateEntity("GleanersPorter"));
            var changed = OverworldZoneManager.CreateDetached(scope.Factory, 64, true);
            var gantry = WorldMapAuthoring.Places.Single(p => p.Name == "Gantry");
            var before = changed.GetZone(WorldMap.ToZoneID(gantry.X, gantry.Y));
            Assert.NotNull(before);
            TraderRestockSystem.RestockZone(before, 0);
            var second = Scribe(changed);
            Assert.AreNotEqual(first.ID, second.ID);
            Assert.AreEqual(first.GetProperty(TraderRestockSystem.StockOrigin),
                second.GetProperty(TraderRestockSystem.StockOrigin));
            Assert.AreEqual(Shelf(first), Shelf(second));
            Assert.AreEqual(first.GetPart<MerchantStockPart>().SelectionRaw, second.GetPart<MerchantStockPart>().SelectionRaw);
        }

        private static Entity Scribe(OverworldZoneManager map)
        {
            var town = WorldMapAuthoring.Places.Single(p => p.Name == "Quillhold");
            var zone = map.GetZone(WorldMap.ToZoneID(town.X, town.Y));
            TraderRestockSystem.RestockZone(zone, 0);
            var shop = zone.GetEntitiesWithTag("Creature").Single(e => e.BlueprintName == "Scribe");
            Assert.IsNotEmpty(shop.GetProperty(TraderRestockSystem.StockOrigin));
            Assert.NotNull(shop.GetPart<MerchantStockPart>());
            return shop;
        }

        private static string[] Shelf(Entity shop) => shop.GetPart<InventoryPart>().Objects
            .Select(i => $"{i.BlueprintName}|{BarterDeal.Units(i)}|{MerchantStockService.IsSpecial(shop, i)}|" +
                $"{i.GetPart<GrimoirePart>()?.SkillClassName}|{i.GetPart<InkVialPart>()?.InkAmount}|{i.GetPart<ReadableDocumentPart>()?.DocumentId}")
            .OrderBy(k => k, System.StringComparer.Ordinal).ToArray();

        [TestCase("Provisioner")]
        [TestCase("Armorer")]
        [TestCase("Weaponsmith")]
        [TestCase("Farmer")]
        [TestCase("Scribe")]
        public void IndependentOfAllocationAndStableThroughMovementAndSave(string role)
        {
            // Bind the same generated role twice with different allocation histories.
            var site = role == "Scribe" ? "Overworld.14.9.0" : "Market";
            var a = new Zone(site);
            var b = new Zone(site);
            var first = Place(a, role);
            Assert.NotNull(scope.Factory.CreateEntity("GleanersPorter"));
            var other = Place(b, role);
            Assert.AreNotEqual(first.ID, other.ID);
            Assert.True(MerchantStockService.Reconcile(first, a, 0));
            Assert.True(MerchantStockService.Reconcile(other, b, 0));
            string selected = first.GetPart<MerchantStockPart>().SelectionRaw;
            Assert.IsNotEmpty(selected);
            var restored = Restore(other);
            Assert.AreEqual(other.ID, restored.ID);
            Assert.AreEqual(selected, restored.GetPart<MerchantStockPart>().SelectionRaw);
            Assert.AreEqual(first.GetProperty(TraderRestockSystem.StockOrigin),
                restored.GetProperty(TraderRestockSystem.StockOrigin));
            foreach (var item in restored.GetPart<MerchantStockPart>().Specials)
                CollectionAssert.Contains(restored.GetPart<InventoryPart>().Objects, item);
            Assert.True(b.RemoveEntity(other));
            Assert.True(b.AddEntity(restored, 12, 11));
            Assert.True(MerchantStockService.Reconcile(first, a, WorldClock.DayLengthTicks));
            Assert.True(MerchantStockService.Reconcile(restored, b, WorldClock.DayLengthTicks));
            var next = restored.GetPart<MerchantStockPart>().SelectionRaw;
            Assert.AreNotEqual(selected, next);
            Assert.AreEqual(first.GetPart<MerchantStockPart>().SelectionRaw, next);
        }

        private Entity Place(Zone site, string role)
        {
            var actor = scope.Factory.CreateEntity(role);
            actor.GetPart<InventoryPart>().MaxWeight = 1000;
            TradeSystem.SetDrams(actor, 1000);
            Assert.True(site.AddEntity(actor, 10, 10));
            TraderRestockSystem.BindGeneratedShops(site, 64);
            Assert.IsNotEmpty(actor.GetProperty(TraderRestockSystem.StockOrigin));
            return actor;
        }

        [Test]
        public void EmptyShelfRefillIgnoresIdAndOriginIsNeverRetrofitOnLoad()
        {
            TraderPart.Factory = null;
            var unbound = scope.Factory.CreateEntity("Merchant");
            var legacy = Restore(unbound);
            Assert.IsNull(legacy.GetProperty(TraderRestockSystem.StockOrigin));
            Assert.AreEqual(unbound.ID, legacy.ID);
            string[] Refill()
            {
                var zone = new Zone("Market");
                var merchant = Place(zone, "Merchant");
                var pack = merchant.GetPart<InventoryPart>();
                foreach (var item in pack.Objects.ToArray()) Assert.True(pack.RemoveObject(item));
                TraderRestockSystem.RestockZone(zone, 10);
                Assert.IsNotEmpty(pack.Objects);
                return Shelf(merchant);
            }
            CollectionAssert.AreEqual(Refill(), Refill());
        }
    }
}
