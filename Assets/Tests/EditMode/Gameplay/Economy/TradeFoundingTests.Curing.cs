using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        LocalDryingPart Curer => world.GetPart<LocalDryingPart>();
        GatheringShiftPart RabbitShift => world.Parts.OfType<GatheringShiftPart>().Single(s => s.Worker == Curer.Worker);
        TendedPenPart Rabbits => RabbitShift.Source.GetPart<TendedPenPart>();
        BreedingPenPart Herd => RabbitShift.Source.GetPart<BreedingPenPart>();
        DryingRackPart Rack => Curer.Rack.GetPart<DryingRackPart>();
        InventoryPart RackStock => Curer.Rack.GetPart<InventoryPart>();
        InventoryPart CurerStock => Curer.Worker.GetPart<InventoryPart>();

        void AtRabbitGate()
        {
            clock.AdvanceClock(RabbitShift.NextTick - clock.TickCount);
            for (int i = 0; i < 120 && Curer.Worker.GetPart<JourneyPart>()?.PendingVisit < 0; i++)
            {
                Assert.IsEmpty(CurerStock.Objects);
                clock.AdvanceClock(10);
            }
            Assert.True(Curer.Worker.GetPart<JourneyPart>()?.PendingVisit >= 0);
            Assert.True(Rabbits.CanReach(Curer.Worker));
        }

        [Test]
        public void CuringFollowsOneAnimalOnePortionAndOneSaleThroughContinue()
        {
            Open(64, true, 50, true, renewable: true);
            var funds = Money();
            Assert.AreSame(Supply.Seller, Curer.Worker);
            Assert.IsEmpty(CurerStock.Objects);
            var pair = Rabbits.Stock().Where(a => a.HasTag("Breeder")).Select(a => a.ID).ToArray();
            Assert.AreEqual(2, pair.Length);
            string surplus = Rabbits.HarvestStock().Single().ID;
            Assert.False(BusinessAction.Try(t => RabbitShift.Crop.TryGather(Curer.Worker, 1, clock.TickCount, t)));
            AtRabbitGate();
            Reload();
            Assert.AreEqual(surplus, Herd.YoungID);
            Assert.IsEmpty(CurerStock.Objects);
            Assert.True(Rabbits.CanReach(Curer.Worker));
            clock.AdvanceClock(10);
            Assert.AreEqual(1, Herd.Culled);
            Assert.IsNull(Herd.YoungID);
            Assert.AreEqual(1, RabbitShift.Crop.Gathered);
            CollectionAssert.AreEquivalent(pair, Rabbits.Stock().Select(a => a.ID));
            var raw = CurerStock.Objects.Single();
            Assert.AreEqual("RawMeat", raw.BlueprintName);
            Reload();
            clock.AdvanceClock(Curer.NextTick - 1 - clock.TickCount);
            Assert.True(RabbitShift.Source.GetPart<DoorPart>().IsClosed);
            Assert.False(WorkerCalendarPart.Booked(Curer.Worker));
            Assert.AreEqual(raw.ID, CurerStock.Objects.Single().ID);
            Assert.IsEmpty(RackStock.Objects);
            Assert.False(BusinessAction.Try(t => Curer.TryDry(clock.TickCount, t)));
            clock.AdvanceClock(1);
            Assert.IsEmpty(CurerStock.Objects);
            Assert.True(Rack.Loaded);
            Assert.AreEqual(raw.ID, Rack.LotID);
            int ready = Rack.ReadyAt;
            Assert.Greater(ready, clock.TickCount);
            Reload();
            clock.AdvanceClock(ready - 1 - clock.TickCount);
            Assert.AreEqual(raw.ID, RackStock.Objects.Single().ID);
            Assert.AreSame(Curer.Rack, RackStock.Objects.Single().GetPart<PhysicsPart>().InInventory);
            Assert.Zero(Curer.Batches);
            clock.AdvanceClock(1);
            Assert.AreEqual(1, Curer.Batches);
            Assert.IsEmpty(RackStock.Objects);
            var meal = CurerStock.Objects.Single();
            Assert.AreEqual("DriedMeat", meal.BlueprintName);
            clock.AdvanceClock(Supply.NextTick - clock.TickCount);
            Assert.AreEqual(1, Supply.Sold);
            Assert.True(Supply.Buyer.GetPart<InventoryPart>().Objects.Contains(meal));
            Assert.IsEmpty(CurerStock.Objects);
            Assert.AreEqual(Supply.Price, TradeSystem.GetDrams(Supply.Seller));
            clock.AdvanceClock(RabbitShift.NextTick - clock.TickCount);
            Assert.AreEqual(1, Herd.Births);
            string kit = Herd.YoungID;
            Assert.NotNull(kit);
            Assert.AreNotEqual(surplus, kit);
            Assert.IsEmpty(Rabbits.HarvestStock());
            Reload();
            Assert.AreEqual(kit, Herd.YoungID);
            clock.AdvanceClock(3 * RenewalDay - 1 - clock.TickCount);
            Assert.AreEqual(2, Herd.Culled);
            Assert.AreEqual(2, Curer.Batches);
            Assert.AreEqual(2, Supply.Sold);
            CollectionAssert.AreEquivalent(pair, Rabbits.Stock().Select(a => a.ID));
            Assert.AreEqual(funds, Money());
        }

        [TestCase(false), TestCase(true)]
        public void CuringRejoinsTheExactStepAfterFleeingSeveralTiles(bool carrying)
        {
            Open(64, true, 50, true, renewable: true);
            AtRabbitGate();
            if (carrying) clock.AdvanceClock(10);
            var trip = Curer.Worker.GetPart<JourneyPart>();
            int stop = trip.Cursor;
            var retreat = trip.Steps[stop - 5];
            var zone = Curer.Worker.SpatialZone;
            Assert.True(zone.MoveEntity(Curer.Worker, retreat.X, retreat.Y));
            Reload();
            clock.AdvanceClock(10);
            Assert.AreEqual(stop, Curer.Worker.GetPart<JourneyPart>().Cursor);
            Assert.AreEqual(carrying ? 1 : 0, Herd.Culled);
            Assert.False(Rabbits.CanReach(Curer.Worker));
            clock.AdvanceClock(Supply.NextTick - clock.TickCount);
            Assert.AreEqual(1, Supply.Sold);
            Assert.AreEqual(1, Curer.Batches);
            Assert.AreEqual(1, Herd.Culled);
            Assert.True(RabbitShift.Source.GetPart<DoorPart>().IsClosed);
            Assert.False(Curer.Worker.HasPart<JourneyPart>());
        }

        [Test]
        public void CuringRollsBackTheAnimalIfTheInventoryCommitIsVetoed()
        {
            Open(64, true, 50, true, renewable: true);
            AtRabbitGate();
            var animal = Rabbits.HarvestStock().Single();
            var zone = animal.SpatialZone;
            var at = zone.GetEntityCell(animal);
            bool removed = false;
            Assert.False(BusinessAction.Try(tx =>
            {
                Assert.True(Herd.StageCull(Curer.Worker, Rabbits, animal, tx));
                tx.ApplyAtCommit(() =>
                {
                    removed = zone.GetEntityCell(animal) == null;
                    throw new System.InvalidOperationException("Late veto");
                }, () => { });
                return true;
            }));
            Assert.True(removed);
            Assert.AreSame(at, zone.GetEntityCell(animal));
            Assert.AreSame(animal, Rabbits.HarvestStock().Single());
            Assert.Zero(Herd.Culled);
            Assert.IsEmpty(CurerStock.Objects);
            clock.AdvanceClock(10);
            Assert.AreEqual(1, Herd.Culled);
            Assert.AreEqual("RawMeat", CurerStock.Objects.Single().BlueprintName);
        }

        [TestCase(6), TestCase(16), TestCase(20), TestCase(1729), TestCase(64)]
        public void CuringRestartsAfterLossAndReturnOfABreeder(int seed)
        {
            Open(seed, false, 50, true, renewable: true);
            var funds = Money();
            var adult = Rabbits.Stock().First(a => a.HasTag("Breeder"));
            var zone = adult.SpatialZone;
            var at = zone.GetEntityCell(adult);
            Assert.True(zone.RemoveEntity(adult));
            clock.AdvanceClock(6 * RenewalDay - 1);
            Assert.Zero(Supply.Sold);
            Assert.Zero(Herd.Culled);
            Assert.Zero(Herd.Births);
            Assert.True(zone.AddEntity(adult, at.X, at.Y));
            var carrier = Line(TradeFounding.RationRoad).Worker;
            var post = zone.GetEntityPosition(carrier);
            if (seed == 1729)
            {
                clock.AdvanceClock(RabbitShift.NextTick + 100 - clock.TickCount);
                Assert.True(carrier.HasPart<ClearAislePart>());
                Assert.AreNotEqual(post, zone.GetEntityPosition(carrier));
                Reload();
                carrier = Line(TradeFounding.RationRoad).Worker;
                Assert.AreSame(Curer.Worker, carrier.GetPart<ClearAislePart>().Supplier);
            }
            clock.AdvanceClock(14 * RenewalDay - 1 - clock.TickCount);
            Assert.False(carrier.HasPart<ClearAislePart>());
            Assert.AreEqual(post, carrier.SpatialZone.GetEntityPosition(carrier));
            Assert.AreEqual(4, Supply.Sold);
            Assert.AreEqual(Supply.Sold, Curer.Batches);
            Assert.AreEqual(Curer.Batches, Herd.Culled);
            Assert.AreEqual(Herd.Births, Herd.Culled);
            Assert.AreEqual(3, Rabbits.Stock().Count());
            Assert.AreEqual(funds, Money());
        }

        [Test]
        public void CuringStopsAtABrokenRackAndResumesWithTheSamePortion()
        {
            Open(64, true, 50, true, renewable: true);
            clock.AdvanceClock(Curer.NextTick);
            Assert.True(Rack.Loaded);
            var raw = Rack.LotID;
            Assert.True(Curer.Rack.ApplyEffect(new BrokenEffect()));
            clock.AdvanceClock(4 * RenewalDay);
            Assert.Zero(Curer.Batches);
            Assert.Zero(Supply.Sold);
            Assert.AreEqual(1, Herd.Culled);
            Assert.AreEqual(1, Herd.Births);
            Assert.AreEqual(raw, RackStock.Objects.Single().ID);
            Assert.True(Curer.Rack.RemoveEffect<BrokenEffect>());
            clock.AdvanceClock(Supply.NextTick + RenewalDay - clock.TickCount);
            Assert.AreEqual(1, Supply.Sold);
            Assert.AreEqual(1, Curer.Batches);
            Assert.IsEmpty(RackStock.Objects);
        }

        [Test]
        public void CuringDoesNotCreditASubstitutedPortionWithElapsedTime()
        {
            Open(64, true, 50, true, renewable: true);
            clock.AdvanceClock(Curer.NextTick);
            var first = RackStock.Objects.Single();
            Assert.True(RackStock.RemoveObject(first));
            var other = scope.Factory.CreateEntity("RawMeat");
            Assert.True(RackStock.AddRetrievedObject(other));
            Assert.False(Rack.Loaded);
            clock.AdvanceClock(Rack.ReadyAt - clock.TickCount);
            Assert.Zero(Curer.Batches);
            Assert.AreSame(other, RackStock.Objects.Single());
            Assert.True(RackStock.RemoveObject(other));
            clock.AdvanceClock(5 * RenewalDay);
            Assert.Greater(Curer.Batches, 0);
            Assert.AreEqual(Curer.Batches + 1, Herd.Culled);
        }

        [Test]
        public void CuringDoesNotCullWhenAPlayerFilledTheBidDuringTheWalk()
        {
            Open(64, true, 50, true, renewable: true);
            AtRabbitGate();
            var initial = Herd.YoungID;
            var unit = scope.Factory.CreateEntity("DriedMeat");
            Assert.True(player.GetPart<InventoryPart>().AddObject(unit));
            var away = player.SpatialZone;
            Meet(Supply.Buyer);
            Assert.True(Respond(SupplyAction("accept")));
            Assert.True(Respond(SupplyAction("deliver")));
            Assert.True(Supply.Buyer.SpatialZone.TryTransferEntityTo(player, away, 2, 2));
            map.SetActiveZone(away);
            SettlementRuntime.ActiveZone = away;
            clock.AdvanceClock(Supply.NextTick - clock.TickCount);
            Assert.AreEqual(1, Supply.Sold);
            Assert.AreEqual(initial, Herd.YoungID);
            Assert.Zero(Herd.Culled);
            Assert.Zero(Curer.Batches);
            Assert.IsEmpty(CurerStock.Objects);
            Assert.True(RabbitShift.Source.GetPart<DoorPart>().IsClosed);
            Assert.AreEqual(player.ID, Supply.Buyer.GetPart<MarketRequestPart>().LastProviderID);
        }

        [Test]
        public void CuringWithoutADownstreamMarketHasNoInventedBusiness()
        {
            Open(11, false, 50, true, renewable: true);
            var gate = map.GetZone(TradeFounding.Sill).GetReadOnlyEntitiesWithPart<BreedingPenPart>().Single();
            Assert.AreEqual(3, gate.GetPart<TendedPenPart>().Stock().Count());
            Assert.False(gate.HasPart<LocalYieldPart>());
            Assert.IsNull(Curer);
            Assert.False(world.Parts.OfType<MarketSupplyPart>().Any(m => m.Goods == "DriedMeat"));
        }
    }
}
