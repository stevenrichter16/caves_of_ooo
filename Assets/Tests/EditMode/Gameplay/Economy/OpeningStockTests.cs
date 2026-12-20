using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class OpeningStockTests
    {
        DensityLootTestScope scope;
        EntityFactory previous;
        Zone sill;
        Entity keeper;
        const string Oil = "LampOil";

        [SetUp] public void Sill()
        {
            previous = TraderRestockSystem.Factory;
            scope = new DensityLootTestScope(); scope.Seed(64);
            TraderRestockSystem.Factory = scope.Factory;
            var world = OverworldZoneManager.CreateDetached(scope.Factory, 64, true);
            sill = world.GetZone("Overworld.10.10.0");
            TraderRestockSystem.RestockZone(sill, 0);
            keeper = sill.GetEntitiesWithTag("Creature").Single(i => i.BlueprintName == "Provisioner");
        }
        [TearDown] public void Restore() { TraderRestockSystem.Factory = previous; scope.Dispose(); }

        [Test] public void FirstTripKeepsThreeAfterSaleAndCannotRefreshThroughEntryOrSave()
        {
            var first = CommercialStock.Read(keeper, Oil);
            Assert.AreEqual(3, first.Ordinary); Assert.AreEqual(0, first.Available);
            Assert.True(OpeningStock.SillOil.Allocate(scope.Factory, keeper));
            var offer = CommercialStock.Read(keeper, Oil);
            Assert.AreEqual(1, offer.Available);
            var extra = offer.FindLot(1);
            Assert.AreEqual(1, BarterDeal.Units(extra));
            Assert.True(keeper.GetPart<InventoryPart>().RemoveObject(extra));
            var at = sill.GetEntityCell(keeper);
            using var data = new MemoryStream();
            var w = new SaveWriter(data); w.WriteEntityReference(keeper); w.WriteQueuedEntityBodies();
            data.Position = 0;
            var r = new SaveReader(data, scope.Factory);
            var saved = r.ReadEntityReference(); r.ReadEntityBodies();
            Assert.True(sill.RemoveEntity(keeper)); Assert.True(sill.AddEntity(saved, at.X, at.Y));
            for (int i = 0; i < 2; i++)
            {
                TraderRestockSystem.RestockZone(sill, 301 + i);
                Assert.False(OpeningStock.SillOil.Allocate(scope.Factory, saved));
                Assert.AreEqual(3, CommercialStock.Read(saved, Oil).Ordinary);
            }
        }

        [Test] public void ExistingSurplusClosesTheOpeningWithoutMintingASecondUnit()
        {
            var pack = keeper.GetPart<InventoryPart>();
            var extra = scope.Factory.CreateEntity(Oil);
            Assert.True(pack.AddRetrievedObject(extra));
            Assert.True(OpeningStock.SillOil.Allocate(scope.Factory, keeper));
            Assert.AreEqual(4, CommercialStock.Read(keeper, Oil).Ordinary);
            Assert.True(pack.RemoveObject(extra));
            Assert.False(OpeningStock.SillOil.Allocate(scope.Factory, keeper));
            Assert.AreEqual(3, CommercialStock.Read(keeper, Oil).Ordinary);
        }

        [Test] public void CapacityAndBudgetFailuresLeaveTheGrantAndStockIntact()
        {
            var pack = keeper.GetPart<InventoryPart>();
            var before = pack.Objects.ToArray();
            var underfunded = new OpeningStock(sill.ZoneID, "Provisioner", Oil, 2, 1);
            Assert.False(underfunded.Allocate(scope.Factory, keeper));
            int limit = pack.MaxWeight;
            pack.MaxWeight = 0;
            Assert.False(OpeningStock.SillOil.Allocate(scope.Factory, keeper));
            CollectionAssert.AreEqual(before, pack.Objects);
            pack.MaxWeight = limit;
            Assert.True(OpeningStock.SillOil.Allocate(scope.Factory, keeper));
            Assert.AreEqual(4, CommercialStock.Read(keeper, Oil).Ordinary);
        }
    }
}
