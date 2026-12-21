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

        string ReadRabbitWork(Entity subject, bool full = false)
        {
            var zone = subject.SpatialZone;
            var at = zone.GetEntityCell(subject);
            if (!full) return subject.GetPart<ExaminablePart>().BuildWorldExamineLine(zone, at, player);
            return string.Join(" ", ExamineDocumentBuilder.BuildWorld(subject, zone, at, player).Sections.Select(s => s.Text));
        }

        [Test]
        public void CuringResidentLeadsOnlyOnTheirOwnUnclutteredRack()
        {
            Open(64, true, 50, true, renewable: true);
            var at = Meet(Curer.Worker);
            Entity Subject() => WorldInteractionSystem.WorkingResident(at, player);
            Assert.True(WorldInteractionSystem.IsPileCell(at, player));
            Assert.AreSame(Curer.Worker, Subject());
            Assert.That(WorldInteractionSystem.BuildTargetPickerActions(at, player).Select(a => a.Command),
                Does.Contain(WorldInteractionSystem.PickTargetCommandPrefix + Curer.Rack.ID));
            at.IsVisible = false;
            Assert.IsNull(Subject());
            at.IsVisible = true;
            var worker = Curer.Worker;
            Curer.Worker = Supply.Buyer;
            Assert.IsNull(Subject());
            Curer.Worker = worker;
            Assert.True(at.ParentZone.AddEntity(scope.Factory.CreateEntity("DriedMeat"), at.X, at.Y));
            Assert.IsNull(Subject());
        }

        [Test]
        public void CuringAfterASkippedRoundShowsTheNextDayWithoutPromisingWork()
        {
            Open(64, true, 50, true, renewable: true);
            Supply.Target = 0;
            clock.AdvanceClock(RabbitShift.NextTick);
            Assert.False(Curer.Worker.HasPart<JourneyPart>());
            Assert.Zero(Herd.Culled);
            Meet(Curer.Worker);
            Assert.That(ReadRabbitWork(Curer.Worker), Does.Contain("tomorrow").And.Contain("Dark"));
            Assert.Zero(Herd.Culled);
        }

        [Test]
        public void CuringWorkerShowsTheNightWalkAndOnlyTheRackInSight()
        {
            Open(64, true, 50, true, renewable: true);
            Meet(Curer.Worker);
            string read = ReadRabbitWork(Curer.Worker, true);
            Assert.That(read, Does.Contain("Dark").And.Contain("rabbit pen").And.Contain("rack is empty"));
            Assert.That(read, Does.Not.Contain("regular customer"));
            RabbitShift.Crop.Closed = true;
            Assert.That(ReadRabbitWork(Curer.Worker), Does.Not.Contain("Dark"));
            Curer.Rack.GetPart<RenderPart>().Visible = false;
            Assert.That(ReadRabbitWork(Curer.Worker), Does.Not.Contain("rack is empty"));
        }

        [Test]
        public void CuringVisibleLoadSurvivesContinueAndDisappearsOnRemoval()
        {
            Open(64, true, 50, true, renewable: true);
            AtRabbitGate();
            clock.AdvanceClock(10);
            Reload();
            var at = Meet(Curer.Worker);
            Assert.That(ReadRabbitWork(Curer.Worker), Does.Contain("raw meat").And.Not.Contain("rack is empty").And.Not.Contain("may visit"));
            at.IsVisible = false;
            Assert.That(ReadRabbitWork(Curer.Worker), Does.Not.Contain("raw meat"));
            at.IsVisible = true;
            Assert.True(CurerStock.RemoveObject(CurerStock.Objects.Single()));
            Assert.That(ReadRabbitWork(Curer.Worker, true), Does.Not.Contain("raw meat"));
        }

        [Test]
        public void CuringRackSharesItsActualHangingPortionWithTheWorkersReader()
        {
            Open(64, true, 50, true, renewable: true);
            clock.AdvanceClock(Curer.NextTick);
            Assert.True(Rack.Loaded);
            Meet(Curer.Worker);
            Assert.That(ReadRabbitWork(Curer.Worker), Does.Contain("hangs from the rack").And.Not.Contain("raw meat").And.Not.Contain("may visit"));
            Rack.LotID = "some other strip";
            Assert.That(ReadRabbitWork(Curer.Worker), Does.Not.Contain("hangs from the rack"));
        }

        Cell ShowRabbitPen(Entity gate)
        {
            var at = Meet(gate);
            foreach (var animal in gate.GetPart<TendedPenPart>().Stock())
            {
                var cell = gate.SpatialZone.GetEntityCell(animal);
                cell.IsVisible = cell.Explored = true;
            }
            return at;
        }

        [TestCase(64)]
        [TestCase(11)]
        public void CuringGateCountsOnlyVisibleBreedersAndAMatureExtra(int seed)
        {
            Open(seed, false, 50, true, renewable: true);
            var zone = map.GetZone(TradeFounding.Sill);
            var gate = zone.GetReadOnlyEntitiesWithPart<BreedingPenPart>().Single();
            var pen = gate.GetPart<TendedPenPart>();
            var at = ShowRabbitPen(gate);
            string Look() => string.Join(" ", LookQueryService.BuildSnapshot(player, zone, at.X, at.Y).DetailLines);
            Assert.That(Look(), Does.Contain("breeding pair").And.Contain("third"));
            var third = pen.HarvestStock().Single();
            string read = ReadRabbitWork(gate, true);
            Assert.That(read, Does.Contain("breeding pair").And.Contain("third").And.Not.Contain("ready for gathering"));
            if (seed == 11) Assert.That(read, Does.Not.Contain("Dark").And.Not.Contain("curer"));
            var nest = zone.GetEntityCell(third);
            nest.IsVisible = false;
            Assert.That(Look(), Does.Not.Contain("third"));
            Assert.That(ReadRabbitWork(gate), Does.Not.Contain("third").And.Not.Contain("ready for gathering"));
            nest.IsVisible = true;
            var adult = pen.Stock().First(a => a.HasTag("Breeder"));
            adult.GetPart<RenderPart>().Visible = false;
            Assert.That(ReadRabbitWork(gate), Does.Not.Contain("breeding pair").And.Not.Contain("third"));
            adult.GetPart<RenderPart>().Visible = true;
            Assert.True(zone.RemoveEntity(adult));
            Assert.That(ReadRabbitWork(gate), Does.Not.Contain("breeding pair").And.Not.Contain("third"));
        }

        [Test]
        public void CuringGateDistinguishesANewKitFromTheEarlierMatureRabbit()
        {
            Open(64, true, 50, true, renewable: true);
            clock.AdvanceClock(RabbitShift.NextTick);
            clock.AdvanceClock(RabbitShift.NextTick - clock.TickCount);
            Assert.AreEqual(1, Herd.Births);
            ShowRabbitPen(RabbitShift.Source);
            Assert.That(ReadRabbitWork(RabbitShift.Source), Does.Contain("breeding pair").And.Contain("kit").And.Not.Contain("third"));
        }

        [Test]
        public void CuringHealthAtTheRackDistinguishesOldWoundsFromTheGenericCeiling()
        {
            Open(64, true, 50, true, renewable: true);
            string first = HealthReadout.Describe(Curer.Worker);
            string Restore(int value, int maximum)
            {
                var health = Curer.Worker.GetStat("Hitpoints");
                health.BaseValue = value;
                health.Max = maximum;
                Reload();
                return HealthReadout.Describe(Curer.Worker);
            }
            string wounded = Restore(13, 999);
            string raised = Restore(24, 999);
            string individual = Restore(16, 34);
            Assert.AreEqual("HP 20/20, HP 13/20, HP 24/24, HP 16/34",
                string.Join(", ", first, wounded, raised, individual));
        }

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
        public void CuringCannotHarvestAtAPendingVisitWithoutTheCurer()
        {
            Open(64, true, 50, true, renewable: true);
            AtRabbitGate();
            var worker = Curer.Worker;
            var trip = worker.GetPart<JourneyPart>();
            var zone = worker.SpatialZone;
            var gate = zone.GetEntityCell(worker);
            var animal = Rabbits.HarvestStock().Single();
            var shift = RabbitShift;

            Assert.True(zone.RemoveEntity(worker));
            Assert.False(Rabbits.CanReach(worker));
            Assert.False(BusinessAction.Try(tx => shift.Crop.TryGather(worker, shift.Limit, clock.TickCount, tx, trip)));
            clock.AdvanceClock(10);
            Assert.AreSame(animal, Rabbits.HarvestStock().Single());
            Assert.Zero(Herd.Culled);
            Assert.Zero(shift.Crop.Gathered);
            Assert.IsEmpty(CurerStock.Objects);
            Assert.IsEmpty(RackStock.Objects);
            Assert.Zero(Supply.Sold);

            Assert.True(zone.AddEntity(worker, gate.X, gate.Y));
            clock.AdvanceClock(10);
            Assert.AreEqual(1, Herd.Culled);
            Assert.AreEqual(1, shift.Crop.Gathered);
            Assert.AreEqual("RawMeat", CurerStock.Objects.Single().BlueprintName);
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
