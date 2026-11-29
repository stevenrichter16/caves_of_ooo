using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class GleanersClayBuyerTests : FiftyWorldFixture
    {
        private const string Book = "GleanersClayBook:";
        private const string Cancel = "GleanersClayCancel:";
        private const string Payout = "GleanersClayPayout:";
        private const string Release = "GleanersClayRelease:";
        private const int Price = 16;
        private const int StartingDrams = 4;

        private HaulingContentScope content;
        private Entity marker, well, box, cargo, steward;
        private Part purchase;
        private Cell post, home;

        [SetUp]
        public void SetUpGleaners()
        {
            content = new HaulingContentScope();
            content.Seed(64);
            Clock = new TurnManager();
            MessageLog.TickProvider = () => Clock.TickCount;
            var manager = OverworldZoneManager.CreateDetached(content.Factory, 64, true);
            Zone = manager.GetZone(GleanersDistrict.SurfaceID);
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            // Model a cleared glade before testing the scheduled trip. The
            // authored raiders can make the steward pause work within sight.
            foreach (var raider in Zone.GetReadOnlyEntities().Where(e => e.HasTag("Creature")
                && e.GetTag("Faction") == "OutlandRaiders").ToArray())
                Assert.That(Zone.RemoveEntity(raider), Is.True);
            marker = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "GleanersLoadingMarker");
            well = Zone.GetReadOnlyEntities().Single(e => e.GetProperty(GleanersDistrict.RoleKey) == "well");
            post = Zone.GetEntityCell(marker);
            Actor = content.Factory.CreateEntity("Player");
            var sellerCell = OpenNeighbor(post);
            Assert.That(Zone.AddEntity(Actor, sellerCell.X, sellerCell.Y), Is.True);
            Pack.MaxWeight = 200;
            TradeSystem.SetDrams(Actor, StartingDrams);
        }

        [TearDown]
        public void TearDownGleaners() => content?.Dispose();

        [Test]
        public void GeneratedMarkerOffersOneBoundedPaidPurchase()
        {
            Assert.That(WorldInteractionSystem.ResolveTarget(post, Actor), Is.SameAs(marker));
            Assert.That(Rows(marker, Book), Is.Empty);
            var booking = PackOneMeasureAndReadBooking();

            Assert.That(booking.Time, Is.EqualTo(ActionTime.OneAction));
            Assert.That(booking.Display + " " + booking.Hint, Does.Contain("16"));
            Assert.That(State<int>("Budget"), Is.EqualTo(Price));
            Assert.That(State<int>("Escrow"), Is.Zero);
            Assert.That(State<int>("Payout"), Is.Zero);
            Assert.That(box.HasPart<StackerPart>(), Is.False);
            Assert.That(Zone.GetEntityCell(box), Is.SameAs(post));

            Assert.That(Choose(marker, booking), Is.True);
            AssertBookingHeld();
            Assert.That(Choose(marker, booking), Is.False);
            Assert.That(Rows(marker, Book), Is.Empty);
            Assert.That(State<int>("Escrow"), Is.EqualTo(Price));
            Assert.That(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(box, cargo), Actor, Zone).Success, Is.False);
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(cargo));
        }

        [Test]
        public void PurchaseWalksSettlesOnceAndHandsOverTheExactMeasures()
        {
            var booking = PackOneMeasureAndReadBooking();
            var stock = State<Entity>("Stock");
            Assert.That(stock, Is.Not.Null.And.Not.SameAs(cargo));
            Assert.That(Choose(marker, booking), Is.True);
            AssertBookingHeld();

            StartClock();
            var previous = home;
            bool walkedEmpty = false;
            for (int step = 0; step < 40 && Zone.GetEntityCell(box) == post; step++)
            {
                Assert.That(State<int>("Payout"), Is.Zero);
                Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(StartingDrams));
                WorkTurn();
                var here = Zone.GetEntityCell(steward);
                Assert.That(Distance(previous, here), Is.LessThanOrEqualTo(1));
                walkedEmpty |= here != home && Zone.GetEntityCell(box) == post;
                previous = here;
            }
            Assert.That(walkedEmpty, Is.True);
            Assert.That(box.GetPart<PhysicsPart>().InInventory, Is.SameAs(steward), PickupFailure());
            Assert.That(Distance(Zone.GetEntityCell(steward), post), Is.LessThanOrEqualTo(1));
            Assert.That(steward.GetPart<InventoryPart>().Objects, Does.Contain(box));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(cargo));
            Assert.That(State<int>("Escrow"), Is.Zero);
            Assert.That(State<int>("Payout"), Is.EqualTo(Price));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(StartingDrams));

            var payout = Row(marker, Payout);
            Assert.That(Choose(marker, payout), Is.True);
            Assert.That(Choose(marker, payout), Is.False);
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(StartingDrams + Price));
            Assert.That(State<int>("Payout"), Is.Zero);
            Assert.That(Rows(steward, Release), Is.Empty);

            for (int step = 0; step < 40 && Zone.GetEntityCell(steward) != home; step++)
            {
                previous = Zone.GetEntityCell(steward);
                WorkTurn();
                Assert.That(Distance(previous, Zone.GetEntityCell(steward)), Is.LessThanOrEqualTo(1));
            }
            Assert.That(Zone.GetEntityCell(steward), Is.SameAs(home));
            Assert.That(box.GetPart<PhysicsPart>().InInventory, Is.SameAs(steward));
            Assert.That(Rows(marker, Book), Is.Empty);

            WorkTurn();
            var atWell = OpenNeighbor(home, Zone.GetEntityCell(well));
            Assert.That(Zone.MoveEntity(Actor, atWell.X, atWell.Y), Is.True);
            var release = Row(steward, Release);
            Assert.That(Choose(steward, release), Is.True);
            Assert.That(Choose(steward, release), Is.False);
            Assert.That(Pack.Objects, Does.Contain(stock));
            Assert.That(Pack.Objects, Does.Contain(cargo));
            Assert.That(stock.GetPart<PhysicsPart>().InInventory, Is.SameAs(Actor));
            Assert.That(cargo.GetPart<PhysicsPart>().InInventory, Is.SameAs(Actor));
            Assert.That(stock.GetPart<StackerPart>()?.StackCount ?? 1, Is.EqualTo(1));
            Assert.That(cargo.GetPart<StackerPart>()?.StackCount ?? 1, Is.EqualTo(1));
            Assert.That(box.GetPart<ContainerPart>().Contents, Is.Empty);

            Assert.That(well.GetPart<RepairablePart>().Repaired, Is.False);
            Assert.That(Choose(well, Row(well, RepairablePart.RepairCommand)), Is.True);
            Assert.That(well.GetPart<WellPart>().IsUsable, Is.True);
            Assert.That(Pack.Objects.Contains(stock), Is.False);
            Assert.That(Pack.Objects.Contains(cargo), Is.False);
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(StartingDrams + Price));
        }

        [Test]
        public void DeliveredStewardReturnsToTheWellAfterBeingDisplaced()
        {
            Assert.That(Choose(marker, PackOneMeasureAndReadBooking()), Is.True);
            StartClock();
            for (int step = 0; step < 80 && State<object>("Phase").ToString() != "Delivered"; step++) WorkTurn();
            Assert.That(State<object>("Phase").ToString(), Is.EqualTo("Delivered"), PickupFailure());
            Assert.That(Zone.GetEntityCell(steward), Is.SameAs(home));
            Assert.That(State<int>("Payout"), Is.EqualTo(Price));
            var payout = Row(marker, Payout);

            // Resume at the position where a higher-priority movement goal left the steward.
            var displaced = OpenNeighbor(home);
            Assert.That(Zone.MoveEntity(steward, displaced.X, displaced.Y), Is.True);
            Assert.That(Zone.GetEntityCell(steward), Is.SameAs(displaced));
            var previous = displaced;
            for (int step = 0; step < 4 && Zone.GetEntityCell(steward) != home; step++)
            {
                WorkTurn();
                var here = Zone.GetEntityCell(steward);
                Assert.That(Distance(previous, here), Is.LessThanOrEqualTo(1));
                Assert.That(State<object>("Phase").ToString(), Is.EqualTo("Delivered"));
                previous = here;
            }

            Assert.That(Zone.GetEntityCell(steward), Is.SameAs(home), "Ordinary idle turns should return the steward to the well post.");
            Assert.That(box.GetPart<PhysicsPart>().InInventory, Is.SameAs(steward));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(cargo));
            Assert.That(cargo.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            Assert.That(State<int>("Budget"), Is.Zero);
            Assert.That(State<int>("Escrow"), Is.Zero);
            Assert.That(State<int>("Payout"), Is.EqualTo(Price));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(StartingDrams));
            Assert.That(Row(marker, Payout).Command, Is.EqualTo(payout.Command));
        }

        [Test]
        public void CancellationBeforePickupRestoresFiniteEscrow()
        {
            var booking = PackOneMeasureAndReadBooking();
            Assert.That(Choose(marker, booking), Is.True);
            AssertBookingHeld();

            var cancel = Row(marker, Cancel);
            Assert.That(Choose(marker, cancel), Is.True);
            Assert.That(Choose(marker, cancel), Is.False);
            AssertPurchaseUnpaidAndCargoUntouched(Price, 0);
            Assert.That(Choose(marker, booking), Is.False);
            Assert.That(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(box, cargo), Actor, Zone).Success, Is.True);
            Assert.That(Pack.Objects, Does.Contain(cargo));
            Assert.That(InventorySystem.ExecuteCommand(new PutInContainerCommand(box, cargo), Actor, Zone).Success, Is.True);
            Assert.That(Choose(marker, Row(marker, Book)), Is.True);
            AssertBookingHeld();
        }

        [Test]
        public void BrokenWellBeforePickupRestoresFiniteEscrow()
        {
            Assert.That(Choose(marker, PackOneMeasureAndReadBooking()), Is.True);
            AssertBookingHeld();
            Assert.That(Zone.RemoveEntity(well), Is.True);

            StartClock();
            WorkTurn();
            AssertPurchaseUnpaidAndCargoUntouched(Price, 0);
            Assert.That(Rows(marker, Book), Is.Empty);
        }

        [Test]
        public void BlockedHomeBeforePickupCannotSettle()
        {
            Assert.That(Choose(marker, PackOneMeasureAndReadBooking()), Is.True);
            AssertBookingHeld();
            StartClock();
            WorkTurn();
            Assert.That(Zone.GetEntityCell(steward), Is.Not.SameAs(home));
            Assert.That(Zone.GetEntityCell(box), Is.SameAs(post));

            var obstacle = content.Factory.CreateEntity("Player");
            Assert.That(Zone.AddEntity(obstacle, home.X, home.Y), Is.True);
            for (int step = 0; step < 40; step++) WorkTurn();

            int budget = State<int>("Budget"), escrow = State<int>("Escrow");
            Assert.That(budget + escrow, Is.EqualTo(Price));
            AssertPurchaseUnpaidAndCargoUntouched(budget, escrow);
            Assert.That(Zone.GetEntityCell(obstacle), Is.SameAs(home));
        }

        [Test]
        public void SaleBoxRefusesTwoMeasuresWhileThePublicBoxStillAcceptsThem()
        {
            var saleBox = post.Objects.Single(e => e.BlueprintName == "GleanersSaleBox");
            var publicBox = post.Objects.Single(e => e.BlueprintName == "LiningClayParcel");
            var two = content.Factory.CreateEntity("PreparedLiningClay");
            two.GetPart<StackerPart>().StackCount = 2;
            Assert.That(Pack.AddObject(two), Is.True);

            var rejected = InventorySystem.ExecuteCommand(new PutInContainerCommand(saleBox, two), Actor, Zone);
            Assert.That(rejected.Success, Is.False);
            Assert.That(Pack.Objects, Does.Contain(two));
            Assert.That(two.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
            Assert.That(saleBox.GetPart<ContainerPart>().Contents, Is.Empty);
            Assert.That(InventorySystem.ExecuteCommand(new PutInContainerCommand(publicBox, two), Actor, Zone).Success, Is.True);
            Assert.That(publicBox.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(two));
            Assert.That(two.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
            Assert.That(Rows(marker, Book), Is.Empty);

            var first = content.Factory.CreateEntity("PreparedLiningClay");
            Assert.That(Pack.AddObject(first), Is.True);
            Assert.That(InventorySystem.ExecuteCommand(new PutInContainerCommand(saleBox, first), Actor, Zone).Success, Is.True);
            var second = content.Factory.CreateEntity("FireClay");
            Assert.That(Pack.AddObject(second), Is.True);
            Assert.That(InventorySystem.ExecuteCommand(new PutInContainerCommand(saleBox, second), Actor, Zone).Success, Is.False);
            Assert.That(saleBox.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(first));
            Assert.That(Pack.Objects, Does.Contain(second));
        }

        [Test]
        public void StewardDeathSpillsTheExactBoxAndPreservesOnlyTheSellersPayout()
        {
            Assert.That(Choose(marker, PackOneMeasureAndReadBooking()), Is.True);
            var stock = State<Entity>("Stock");
            StartClock();
            for (int step = 0; step < 40 && Zone.GetEntityCell(box) == post; step++) WorkTurn();
            Assert.That(box.GetPart<PhysicsPart>().InInventory, Is.SameAs(steward), PickupFailure());
            Assert.That(box.HasPart<LocalPorterReservationPart>(), Is.True);
            Assert.That(State<int>("Payout"), Is.EqualTo(Price));
            var deathCell = Zone.GetEntityCell(steward);

            CombatSystem.HandleDeath(steward, null, Zone);

            Assert.That(Clock.IsRegistered(steward), Is.False);
            Assert.That(Zone.GetEntityCell(steward), Is.Null);
            Assert.That(Zone.GetEntityCell(box), Is.SameAs(deathCell));
            Assert.That(Zone.GetEntityCell(stock), Is.SameAs(deathCell));
            Assert.That(box.GetPart<PhysicsPart>().InInventory, Is.Null);
            Assert.That(box.HasPart<LocalPorterReservationPart>(), Is.False);
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(cargo));
            Assert.That(cargo.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            Assert.That(State<int>("Budget"), Is.Zero);
            Assert.That(State<int>("Escrow"), Is.Zero);
            Assert.That(State<int>("Payout"), Is.EqualTo(Price));

            var payout = Row(marker, Payout);
            var stranger = content.Factory.CreateEntity("Player");
            int strangerDrams = TradeSystem.GetDrams(stranger);
            var nearPost = OpenNeighbor(post);
            Assert.That(Zone.AddEntity(stranger, nearPost.X, nearPost.Y), Is.True);
            Assert.That(WorldInteractionSystem.GatherCellActions(marker, post, stranger)
                .Any(row => row.Command?.StartsWith(Payout, StringComparison.Ordinal) == true), Is.False);
            Assert.That(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(marker, payout.Command), stranger, Zone).Success, Is.False);
            Assert.That(TradeSystem.GetDrams(stranger), Is.EqualTo(strangerDrams));
            Assert.That(Choose(marker, payout), Is.True);
            Assert.That(Choose(marker, payout), Is.False);
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(StartingDrams + Price));

            var nearSpill = OpenNeighbor(deathCell);
            Assert.That(Zone.MoveEntity(Actor, nearSpill.X, nearSpill.Y), Is.True);
            Assert.That(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(box, cargo), Actor, Zone).Success, Is.True);
            Assert.That(Pack.Objects, Does.Contain(cargo));
        }

        private InventoryAction PackOneMeasureAndReadBooking()
        {
            // On the prior runtime the real freight box exercises the same physical input
            // and the old marker has no paid-purchase row.
            box = post.Objects.FirstOrDefault(e => e.BlueprintName == "GleanersSaleBox")
                ?? post.Objects.Single(e => e.BlueprintName == "LiningClayParcel");
            cargo = content.Factory.CreateEntity("PreparedLiningClay");
            Assert.That(Pack.AddObject(cargo), Is.True);
            var packed = InventorySystem.ExecuteCommand(new PutInContainerCommand(box, cargo), Actor, Zone);
            Assert.That(packed.Success, Is.True, packed.ErrorMessage);
            var booking = Row(marker, Book);
            Assert.That(box.BlueprintName, Is.EqualTo("GleanersSaleBox"));
            purchase = marker.Parts.Single(p => p.GetType().Name == "GleanersClayBuyerPart");
            steward = State<Entity>("Buyer");
            Assert.That(steward.BlueprintName, Is.EqualTo("GleanersWellSteward"));
            home = Zone.GetCell(State<int>("HomeX"), State<int>("HomeY"));
            Assert.That(Zone.GetEntityCell(steward), Is.SameAs(home));
            return booking;
        }

        private void AssertBookingHeld()
        {
            AssertPurchaseUnpaidAndCargoUntouched(0, Price);
            Assert.That(Zone.GetEntityCell(steward), Is.SameAs(home));
            Assert.That(State<Entity>("Seller"), Is.SameAs(Actor));
            Assert.That(State<Entity>("Cargo"), Is.SameAs(cargo));
        }

        private void AssertPurchaseUnpaidAndCargoUntouched(int budget, int escrow)
        {
            Assert.That(State<int>("Budget"), Is.EqualTo(budget));
            Assert.That(State<int>("Escrow"), Is.EqualTo(escrow));
            Assert.That(State<int>("Payout"), Is.Zero);
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(StartingDrams));
            Assert.That(Rows(marker, Payout), Is.Empty);
            Assert.That(Zone.GetEntityCell(box), Is.SameAs(post));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(cargo));
            Assert.That(cargo.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
        }

        private T State<T>(string name) => (T)purchase.GetType().GetField(name).GetValue(purchase);

        private string PickupFailure() => $"Steward at {Zone.GetEntityPosition(steward)}, loading post at {(post.X, post.Y)}, "
            + $"purchase phase {State<object>("Phase")}. {State<string>("Note")}";

        private InventoryAction[] Rows(Entity target, string prefix)
            => WorldInteractionSystem.GatherCellActions(target, Zone.GetEntityCell(target), Actor)
                .Where(row => row.Command?.StartsWith(prefix, StringComparison.Ordinal) == true).ToArray();

        private InventoryAction Row(Entity target, string prefix)
        {
            var rows = Rows(target, prefix);
            Assert.That(rows, Has.Length.EqualTo(1), $"{target.BlueprintName} should offer one {prefix} world action.");
            return rows[0];
        }

        private bool Choose(Entity target, InventoryAction row)
            => InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(row.Via ?? target, row.Command), Actor, Zone).Success;

        private void StartClock()
        {
            var brain = steward.GetPart<BrainPart>();
            brain.CurrentZone = Zone;
            brain.StartingCellX = home.X;
            brain.StartingCellY = home.Y;
            brain.Rng = new Random(64);
            Clock.AddEntity(Actor);
            Clock.AddEntity(steward);
            Assert.That(Clock.ProcessUntilPlayerTurn(), Is.SameAs(Actor));
        }

        private void WorkTurn()
        {
            Clock.EndTurn(Actor, Zone);
            Assert.That(Clock.ProcessUntilPlayerTurn(), Is.SameAs(Actor));
        }

        private Cell OpenNeighbor(Cell target, Cell alsoNear = null)
        {
            return Enumerable.Range(-1, 3).SelectMany(dx => Enumerable.Range(-1, 3)
                    .Select(dy => Zone.GetCell(target.X + dx, target.Y + dy)))
                .First(cell => cell != null && cell != target && (alsoNear == null || Distance(cell, alsoNear) <= 1)
                    && !cell.BlocksMovement() && !cell.Objects.Any(e => e.HasTag("Creature")));
        }

        private static int Distance(Cell left, Cell right)
            => Math.Max(Math.Abs(left.X - right.X), Math.Abs(left.Y - right.Y));
    }
}
