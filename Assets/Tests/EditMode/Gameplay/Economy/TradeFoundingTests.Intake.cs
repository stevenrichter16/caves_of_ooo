using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        PreservationPart Intake => world.GetPart<PreservationPart>();
        GatheringShiftPart IntakeShift => world.Parts.OfType<GatheringShiftPart>().Single(s => s.Worker == Intake.Customer);
        BreedingPenPart IntakeHerd => IntakeShift.Source.GetPart<BreedingPenPart>();
        PurchaseReceiptPart IntakeSalt => ForwardStockPart.Unused(Intake.Counter, Intake.Purpose);
        LocalExportPart IntakeSale => LocalExportPart.Find(Intake.Counter, Intake.Sale);
        Entity IntakeMeat => Intake.Customer.GetPart<InventoryPart>().Objects.SingleOrDefault(i => i.BlueprintName == "RawMeat");

        void ReachIntakeGate()
        {
            clock.AdvanceClock(IntakeShift.NextTick - clock.TickCount);
            Assert.IsNull(IntakeSalt);
            Assert.False(Intake.Customer.HasPart<JourneyPart>());
            Assert.Zero(IntakeHerd.Culled);
            clock.AdvanceClock(IntakeShift.NextTick - clock.TickCount);
            Assert.NotNull(IntakeSalt);
            for (int i = 0; i < 150 && Intake.Customer.GetPart<JourneyPart>()?.PendingVisit < 0; i++)
            {
                Assert.IsNull(IntakeMeat);
                clock.AdvanceClock(10);
            }
            Assert.True(Intake.Customer.GetPart<JourneyPart>()?.PendingVisit >= 0);
            Assert.True(IntakeShift.Source.GetPart<TendedPenPart>().CanReach(Intake.Customer));
            Assert.IsNull(IntakeMeat);
        }

        [TestCase(64)]
        [TestCase(18)] // The first open counter stance is boxed in on all four sides.
        public void IntakePenPaidLotWaitsForTheRoundTripAcrossContinue(int seed)
        {
            Open(seed, true, 50, true, renewable: true);
            var funds = Money();
            Assert.IsNull(IntakeMeat);
            Assert.AreEqual(700, TradeSystem.GetDrams(Intake.Customer));
            Assert.AreSame(Intake.Rack, IntakeShift.Workplace);
            Assert.AreNotSame(RabbitShift.Source, IntakeShift.Source);
            Assert.False(BusinessAction.Try(tx => IntakeShift.Crop.TryGather(Intake.Customer, 1, clock.TickCount, tx)));
            string rabbit = IntakeHerd.YoungID;
            ReachIntakeGate();
            string salt = IntakeSalt.LotID;
            Reload();
            Assert.AreEqual(salt, IntakeSalt.Cargo.ID);
            Assert.AreEqual(rabbit, IntakeHerd.YoungID);
            clock.AdvanceClock(10);
            Assert.IsNull(IntakeHerd.YoungID);
            Assert.AreEqual(1, IntakeHerd.Culled);
            Assert.Zero(Intake.Batches);
            var meat = IntakeMeat.ID;
            Reload();
            clock.AdvanceClock(Intake.NextTick - clock.TickCount - 1);
            Assert.AreEqual(meat, IntakeMeat.ID);
            Assert.True(LocalLabor.AtStation(Intake.Customer, Intake.Rack));
            Assert.True(IntakeShift.Source.GetPart<DoorPart>().IsClosed);
            Assert.False(Intake.Customer.HasPart<JourneyPart>());
            clock.AdvanceClock(1);
            Assert.IsNull(IntakeMeat);
            Assert.IsNull(IntakeSalt);
            Assert.AreEqual(1, Intake.Batches);
            Assert.AreEqual(salt, IntakeSale.LastInput);
            Assert.AreEqual(1, IntakeSale.Sold);
            Assert.AreEqual("DriedMeat", IntakeSale.Lot.BlueprintName);
            Assert.AreEqual(funds, Money());
        }

        [Test]
        public void IntakePenLostDeliveryDuringTheWalkSparesTheRabbit()
        {
            Open(64, true, 50, true, renewable: true);
            ReachIntakeGate();
            var receipt = IntakeSalt;
            var cargo = receipt.Cargo;
            var pack = Intake.Counter.GetPart<InventoryPart>();
            Assert.True(pack.RemoveObject(cargo));
            var other = scope.Factory.CreateEntity("PaleSalt");
            Assert.True(pack.AddRetrievedObject(other));
            clock.AdvanceClock(10);
            Assert.IsNull(IntakeMeat);
            Assert.Zero(IntakeHerd.Culled);
            Assert.True(pack.RemoveObject(other));
            Assert.True(pack.AddRetrievedObject(cargo));
            clock.AdvanceClock(Intake.NextTick - clock.TickCount);
            Assert.Zero(Intake.Batches);
            Assert.AreSame(receipt, IntakeSalt);
            clock.AdvanceClock(RenewalDay);
            Assert.AreEqual(1, Intake.Batches);
            Assert.AreEqual(receipt.LotID, IntakeSale.LastInput);
        }

        [Test]
        public void IntakePenRackLostAtCommitKeepsMeatSaltAndMoney()
        {
            Open(64, true, 50, true, renewable: true);
            clock.AdvanceClock(2 * RenewalDay - 2);
            var salt = IntakeSalt;
            var raw = IntakeMeat;
            var charge = Intake.Counter.GetPart<PaidCounterWorkPart>();
            int funds = TradeSystem.GetDrams(Intake.Customer), till = TradeSystem.GetDrams(Intake.Counter);
            var zone = Intake.Customer.SpatialZone;
            var rack = Intake.Rack;
            var at = zone.GetEntityCell(rack);
            bool staged = false;
            Assert.False(BusinessAction.Try(tx =>
            {
                staged = Intake.TryPreserve(clock.TickCount, tx);
                Assert.True(zone.RemoveEntity(rack));
                return staged;
            }));
            Assert.True(staged);
            clock.AdvanceClock(RenewalDay + 1);
            Assert.Zero(Intake.Batches);
            Assert.Zero(charge.Completed);
            Assert.Zero(IntakeSale.Sold);
            Assert.AreSame(raw, IntakeMeat);
            Assert.AreSame(salt, IntakeSalt);
            Assert.AreEqual(funds, TradeSystem.GetDrams(Intake.Customer));
            Assert.AreEqual(till, TradeSystem.GetDrams(Intake.Counter));
            Assert.True(zone.AddEntity(rack, at.X, at.Y));
            clock.AdvanceClock(RenewalDay);
            Assert.AreEqual(1, Intake.Batches);
            Assert.AreEqual(1, IntakeHerd.Culled);
            Assert.AreEqual(salt.LotID, IntakeSale.LastInput);
        }

#if UNITY_EDITOR
        [Test]
        public void IntakePenRackIsVisibleOnlyAtTheCurrentWorksite()
        {
            Open(64, true, 50, true, renewable: true);
            ReachIntakeGate();
            var at = Meet(Intake.Rack);
            var zone = at.ParentZone;
            using var art = new CavesOfOoo.Rendering.FlatPixelGreyboxCatalog();
            Assert.True(art.TryResolvePresentation(zone, at.X, at.Y, out var frame));
            Assert.True(frame.NativeForeground);
            Assert.True(art.TryGetPresentationSubjectSprite(zone, Intake.Rack, at.X, at.Y, out var sprite, out _));
            Assert.AreSame(frame.ForegroundTile.sprite, sprite);
            Assert.AreSame(UnityEngine.Resources.Load<UnityEngine.Texture2D>("Sprites/Live16x24/stockyard"), sprite.texture);
            at.IsVisible = false;
            if (art.TryGetPresentationSubjectSprite(zone, Intake.Rack, at.X, at.Y, out var hidden, out _))
                Assert.AreNotSame(sprite, hidden);
            Assert.Zero(IntakeHerd.Culled);
        }
#endif

        [Test]
        public void IntakePenOnlyAVisibleCommittedBatchSignalsSalting()
        {
            Open(64, true, 50, true, renewable: true);
            clock.AdvanceClock(2 * RenewalDay - 10);
            var at = Meet(Intake.Rack);
            var previous = EntityVisualHooks.ToolCallback;
            int signals = 0;
            try
            {
                EntityVisualHooks.ToolCallback = (actor, zone, cell, gesture, material) =>
                {
                    if (gesture != ToolGesture.SaltMeat) return;
                    signals++;
                    Assert.AreSame(Intake.Customer, actor);
                    Assert.AreSame(at, cell);
                    Assert.AreEqual("PaleSalt", material);
                };
                bool staged = false;
                Assert.False(BusinessAction.Try(tx =>
                {
                    staged = Intake.TryPreserve(clock.TickCount, tx);
                    tx.BeforeCommit(() => false);
                    return staged;
                }));
                Assert.True(staged);
                Assert.Zero(signals);
                Assert.True(BusinessAction.Try(tx => Intake.TryPreserve(clock.TickCount, tx)));
                Assert.AreEqual(1, signals);
                EntityVisualHooks.EmitTool(player, at.ParentZone, at, ToolGesture.SaltMeat, "PaleSalt");
                EntityVisualHooks.EmitTool(Intake.Customer, at.ParentZone, at, ToolGesture.SaltMeat, "RawMeat");
                Assert.AreEqual(1, signals);
            }
            finally { EntityVisualHooks.ToolCallback = previous; }
        }

        [Test]
        public void IntakePenNurseryNeedsRealTurfAfterFounding()
        {
            Open(64, true, 50, true, renewable: true);
            var zone = Intake.Customer.SpatialZone;
            var pen = IntakeShift.Source.GetPart<TendedPenPart>();
            var nest = zone.GetEntityCell(pen.HarvestStock().Single());
            Assert.False(nest.IsInterior || nest.IsFoundation || zone.GenReservedCells.Contains((nest.X, nest.Y)));
            var turf = nest.Objects.Single(e => e.BlueprintName == "Grass");
            clock.AdvanceClock(2 * RenewalDay - 1);
            Assert.True(zone.RemoveEntity(turf));
            clock.AdvanceClock(4 * RenewalDay);
            Assert.AreEqual(1, Intake.Batches);
            Assert.Zero(IntakeHerd.Births);
            Assert.NotNull(IntakeSalt);
            Assert.True(zone.AddEntity(turf, nest.X, nest.Y));
            clock.AdvanceClock(RenewalDay);
            Assert.AreEqual(1, IntakeHerd.Births);
            Assert.IsEmpty(pen.HarvestStock());
            Assert.AreEqual(1, Intake.Batches);
            clock.AdvanceClock(RenewalDay);
            Assert.AreEqual(2, Intake.Batches);
            Assert.AreEqual(2, pen.Stock().Count(a => a.HasTag("Breeder")));
        }

        [Test]
        public void IntakePenNoSaltRoadLeavesTheMatureRabbitAlone()
        {
            Open(64, true, 50, true, renewable: true);
            var stock = IntakeHerd.YoungID;
            Assert.True(TradeOperations.SetEnabled(world, TradeFounding.IntakeRoad, false));
            clock.AdvanceClock(6 * RenewalDay - 1);
            Reload();
            Assert.AreEqual(stock, IntakeHerd.YoungID);
            Assert.Zero(IntakeHerd.Births);
            Assert.Zero(IntakeHerd.Culled);
            Assert.IsNull(IntakeMeat);
            Assert.True(TradeOperations.SetEnabled(world, TradeFounding.IntakeRoad, true));
            clock.AdvanceClock(10 * RenewalDay);
            Assert.Greater(Intake.Batches, 1);
            Assert.AreEqual(Intake.Batches, IntakeHerd.Culled);
        }

        [Test]
        public void IntakePenFiniteControlKeepsItsOpeningStock()
        {
            Open(64, true, 3, true, renewable: false);
            Assert.IsNull(Intake.Rack);
            Assert.False(Intake.Customer.HasTag("IntakeProvisioner"));
            Assert.AreEqual(3, Intake.Customer.GetPart<InventoryPart>().Objects
                .Where(i => i.BlueprintName == "RawMeat").Sum(BarterDeal.Units));
            Assert.False(world.Parts.OfType<GatheringShiftPart>().Any(s => s.Worker == Intake.Customer));
        }
    }
}
