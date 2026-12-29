using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        FieldKitchenPart Kitchen => world.GetPart<FieldKitchenPart>();
        GatheringShiftPart KitchenShift => world.Parts.OfType<GatheringShiftPart>().Single(s => s.Worker == Kitchen.Cook);
        BreedingPenPart KitchenHerd => KitchenShift.Source.GetPart<BreedingPenPart>();
        TendedPenPart KitchenPen => KitchenShift.Source.GetPart<TendedPenPart>();
        InventoryPart Provisions => Kitchen.Cook.GetPart<InventoryPart>();
        Entity Portion => Provisions.Objects.SingleOrDefault(i => i.BlueprintName == "RawMeat");

        [Test]
        public void KitchenPenCookWalksBackWithTheOnlyPortionThroughContinue()
        {
            Open(64, true, 50, true, renewable: true);
            var funds = Money();
            var cook = Kitchen.Cook;
            var stock = KitchenHerd.YoungID;
            Assert.IsNull(Portion);
            Assert.AreNotSame(RabbitShift.Source, KitchenShift.Source);
            Assert.AreSame(Kitchen.Hearth, KitchenShift.Workplace);
            Assert.False(BusinessAction.Try(t => KitchenShift.Crop.TryGather(cook, 1, clock.TickCount, t)));
            clock.AdvanceClock(KitchenShift.NextTick);
            for (int i = 0; i < 150 && cook.GetPart<JourneyPart>()?.PendingVisit < 0; i++)
            {
                Assert.IsNull(Portion);
                clock.AdvanceClock(10);
            }
            Assert.True(cook.GetPart<JourneyPart>()?.PendingVisit >= 0);
            Assert.True(KitchenPen.CanReach(cook));
            Reload();
            Assert.AreEqual(stock, KitchenHerd.YoungID);
            Assert.True(KitchenPen.CanReach(Kitchen.Cook));
            Assert.IsNull(Portion);
            clock.AdvanceClock(10);
            string lot = Portion.ID;
            Assert.AreEqual(1, KitchenShift.Crop.Gathered);
            Assert.AreEqual(1, KitchenHerd.Culled);
            Assert.IsNull(KitchenHerd.YoungID);
            Assert.AreEqual(2, KitchenPen.Stock().Count(a => a.HasTag("Breeder")));
            Assert.Zero(Kitchen.Roasts);
            Reload();
            clock.AdvanceClock(2 * RenewalDay - 1 - clock.TickCount);
            Assert.AreEqual(lot, Portion.ID);
            Assert.True(KitchenShift.Source.GetPart<DoorPart>().IsClosed);
            Assert.False(Kitchen.Cook.HasPart<JourneyPart>());
            var zone = Kitchen.Cook.SpatialZone;
            Assert.AreSame(zone.GetEntityCell(Kitchen.Hearth), zone.GetEntityCell(Kitchen.Cook));
            Assert.AreEqual(1, KitchenHerd.Births);
            Assert.IsEmpty(KitchenPen.HarvestStock());
            clock.AdvanceClock(Kitchen.NextTick - clock.TickCount);
            Assert.IsNull(Portion);
            Assert.AreEqual(1, Kitchen.Roasts);
            Assert.AreEqual(1, LocalExportPart.Find(Kitchen.Counter, Kitchen.FoodExport).Sold);
            Assert.AreEqual(funds, Money());
        }

        [TestCase("gate")]
        [TestCase("breeder")]
        [TestCase("hearth")]
        public void KitchenPenShortagePreservesThePaidRefillUntilRecovery(string cause)
        {
            Open(64, true, 50, true, renewable: true);
            var capital = Money();
            var zone = Kitchen.Cook.SpatialZone;
            var gate = KitchenShift.Source;
            var hearth = Kitchen.Hearth;
            var breeder = KitchenPen.Stock().First(a => a.HasTag("Breeder"));
            var space = zone.GetEntityCell(breeder);
            var path = KitchenPen.Approach(zone.GetEntityCell(gate));
            var wall = scope.Factory.CreateEntity("Wall");
            if (cause == "gate") Assert.True(zone.AddEntity(wall, path.X, path.Y));
            if (cause == "breeder") Assert.True(zone.RemoveEntity(breeder));
            clock.AdvanceClock(2 * RenewalDay - 1);
            var position = zone.GetEntityCell(hearth);
            if (cause == "hearth") Assert.True(zone.RemoveEntity(hearth));
            var work = Kitchen.Counter.Parts.OfType<PaidCounterWorkPart>().Single(job => job.Use == Kitchen.Heating);
            float Fuel() => Provisions.Objects.Sum(item => item.GetPart<FuelPart>()?.FuelMass ?? 0);
            var fuel = Fuel();
            Assert.GreaterOrEqual(fuel, TorchRefuelPart.FuelPerMeasure);
            Assert.AreEqual(1, work.Completed);
            clock.AdvanceClock(3 * RenewalDay);
            Assert.Zero(Kitchen.Roasts);
            Assert.AreEqual(cause == "hearth" ? 1 : 0, KitchenHerd.Culled);
            Assert.AreEqual(fuel, Fuel());
            Assert.AreEqual(1, work.Completed);
            if (cause == "gate") Assert.True(zone.RemoveEntity(wall));
            if (cause == "breeder") Assert.True(zone.AddEntity(breeder, space.X, space.Y));
            if (cause == "hearth") Assert.True(zone.AddEntity(hearth, position.X, position.Y));
            clock.AdvanceClock(8 * RenewalDay);
            Assert.Greater(Kitchen.Roasts, 1);
            Assert.AreEqual(Kitchen.Roasts + (Portion == null ? 0 : 1), KitchenHerd.Culled);
            Assert.AreEqual(Kitchen.Roasts, LocalExportPart.Find(Kitchen.Counter, Kitchen.FoodExport).Sold);
            Assert.AreEqual(capital, Money());
        }

        [Test]
        public void KitchenPenEarlyRefillCannotAccelerateMaturity()
        {
            Open(12, true, 50, true, renewable: true);
            clock.AdvanceClock(2 * RenewalDay + 100);
            Assert.AreEqual(1, KitchenHerd.Births);
            Assert.AreEqual(1, KitchenHerd.Culled);
            Assert.AreEqual(1, Kitchen.Roasts);
            Assert.IsNull(Portion);
            var kit = KitchenPen.Stock().Single(a => !a.HasTag("Breeder"));
            Assert.Greater(kit.GetIntProperty("MatureAt", 0), clock.TickCount);
            clock.AdvanceClock(RenewalDay);
            Assert.IsNull(kit.SpatialZone);
            Assert.AreEqual(2, KitchenHerd.Culled);
            Assert.AreEqual(2, Kitchen.Roasts);
        }

        [Test]
        public void KitchenPenNoFuelContractLeavesTheRepairCustomerAlone()
        {
            Open(1729, false, 50, true, renewable: true);
            Assert.IsNull(Kitchen.Heating);
            Assert.IsNull(Kitchen.Hearth);
            Assert.False(Kitchen.Cook.HasTag("FieldCook"));
            Assert.False(world.Parts.OfType<GatheringShiftPart>().Any(s => s.Worker == Kitchen.Cook));
            clock.AdvanceClock(8 * RenewalDay);
            Assert.Greater(Kitchen.Reclaimed, 0);
            Assert.Zero(Kitchen.Roasts);
        }
    }
}
