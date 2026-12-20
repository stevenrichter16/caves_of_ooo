using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class MerchantPickupTests
    {
        private const string Book = "MerchantPickupBook|";
        private const string Pay = "MerchantPickupPay|";
        private const string Cancel = "MerchantPickupCancel|";
        private const string Schedule = "MerchantPickupSchedule|";
        private const string Stop = "MerchantPickupStop|";
        private Zone zone;
        private Entity seller, buyer, worker, box, moss, spare;
        private MerchantPickupPart order;
        private TurnManager previousClock;

        [SetUp]
        public void SetUp()
        {
            var factory = CinderholdCompositionTests.Factory();
            previousClock = TurnManager.Active;
            _ = new TurnManager();
            zone = new Zone("MerchantPickupTest");
            seller = CinderholdCompositionTests.Player();
            seller.ID = "pickup-seller";
            seller.AddPart(new PhysicsPart { Solid = true, Takeable = false });
            buyer = factory.CreateEntity("Weaponsmith");
            worker = factory.CreateEntity("CinderholdWorkshopPorter");
            box = factory.CreateEntity("CampBox");
            moss = factory.CreateEntity("FireMoss");
            spare = factory.CreateEntity("SalvagedTimber");
            moss.GetPart<StackerPart>().StackCount = 3;
            Assert.IsTrue(zone.AddEntity(seller, 9, 10));
            Assert.IsTrue(zone.AddEntity(buyer, 10, 10));
            Assert.IsTrue(zone.AddEntity(worker, 12, 10));
            Assert.IsTrue(zone.AddEntity(box, 17, 10));
            order = new MerchantPickupPart { Worker = worker, MaterialBlueprint = "FireMoss", MaterialName = "fire-moss", MaxUnits = 3 };
            buyer.AddPart(order);
            worker.AddPart(new MerchantPickupCarrierPart { Buyer = buyer });
            if (box.GetPart<InstallablePart>() is not { } installation)
                box.AddPart(installation = new InstallablePart());
            installation.State = InstallablePart.Installed;
            installation.Mode = InstallablePart.Portable;
            if (box.GetPart<InstallationMarkerPart>() is not { } marker)
                box.AddPart(marker = new InstallationMarkerPart());
            marker.Origin = HeldFixtureActions.PlayerOrigin;
            marker.InstallationId = "player:" + box.ID;
            box.GetPart<PackableFixturePart>().SetTick = 0;
            box.GetPart<PhysicsPart>().Solid = true;
            box.GetPart<PhysicsPart>().Takeable = false;
            Assert.IsTrue(box.GetPart<ContainerPart>().AddItem(moss));
            Assert.IsTrue(box.GetPart<ContainerPart>().AddItem(spare));
            TradeSystem.SetDrams(seller, 4);
            TradeSystem.SetDrams(buyer, 25);
            TradeSystem.SetDrams(worker, 0);
            foreach (var cell in new[] { zone.GetEntityCell(buyer), zone.GetEntityCell(worker) })
            {
                cell.IsVisible = true;
                cell.Explored = true;
            }
        }

        [TearDown]
        public void TearDown()
        {
            typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, previousClock);
        }

        [TestCase("SaltCuredPerch", false, 4, 13)]
        [TestCase("SaltCuredPerch", true, 4, 13)]
        [TestCase("LakePerch", false, 2, 8)]
        [TestCase("RoastedLakePerch", false, 4, 10)]
        [TestCase("DriedMeat", false, 3, 12)]
        public void APorterUsesOnlyTheServingTheSellerSetAsideAtAnOwnedFitting(string food, bool cancel, int min, int max)
        {
            var meal = CinderholdCompositionTests.Factory().CreateEntity(food);
            var boxCell = zone.GetEntityCell(box);
            boxCell.Explored = boxCell.IsVisible = true;
            Assert.True(box.GetPart<ContainerPart>().AddItem(meal));
            Assert.True(zone.MoveEntity(seller, 16, 11));
            var offer = Rows(box, "PorterMealOffer|").SingleOrDefault();
            Assert.That(offer, Is.Not.Null, "a visible porter and a healing meal in a placed box");
            Assert.That(offer.Time, Is.EqualTo(ActionTime.Free), "the C menu dispatches declared actions");
            Assert.That(offer.Hint, Does.Contain($"heal {min} to {max} HP"));
            Assert.True(Act(box, offer.Command));
            Assert.False(Act(box, offer.Command), "stale offer");
            if (cancel) Assert.True(Act(box, Row(box, "PorterMealCancel|").Command));
            Assert.True(zone.MoveEntity(seller, 9, 10));
            var health = worker.GetStat("Hitpoints");
            health.BaseValue = 2;
            Assert.True(Act(buyer, Row(buyer, Book).Command));
            Assert.AreEqual(2, health.Value, "no meal is eaten at a distance");
            WalkUntil(MerchantPickupPhase.Delivered);
            Assert.That(buyer.GetPart<InventoryPart>().Objects, Does.Contain(moss));
            if (cancel) Assert.AreEqual(2, health.Value);
            else Assert.That(health.Value, Is.InRange(2 + min, 2 + max));
            Assert.AreEqual(cancel, box.GetPart<ContainerPart>().Contents.Contains(meal));
            Assert.True(box.GetPart<ContainerPart>().Contents.Contains(spare), "private timber stayed in place");
            Assert.AreEqual(4, TradeSystem.GetDrams(seller));
        }

        [TestCase("healthy")]
        [TestCase("different item")]
        [TestCase("other job's food")]
        [TestCase("new placement")]
        [TestCase("different worker")]
        [TestCase("ordinary food")]
        public void AMealPromiseAppliesToOneRealServingOneWorkerAndOnePlace(string situation)
        {
            var factory = CinderholdCompositionTests.Factory();
            var meal = factory.CreateEntity("DriedMeat");
            var pack = box.GetPart<ContainerPart>();
            Assert.True(pack.AddItem(meal));
            zone.GetEntityCell(box).Explored = zone.GetEntityCell(box).IsVisible = true;
            Assert.True(zone.MoveEntity(seller, 16, 11));
            Assert.True(Act(box, Row(box, "PorterMealOffer|").Command));
            if (situation == "different item")
            {
                Assert.True(pack.RemoveItem(meal));
                Assert.True(pack.AddItem(factory.CreateEntity("DriedMeat")));
            }
            else if (situation == "other job's food") meal.AddPart(new LocalPorterReservationPart { OrderID = "another contract" });
            else if (situation == "new placement") box.GetPart<PackableFixturePart>().PlacementSerial++;
            else if (situation == "different worker") worker.ID += "-different";
            Assert.True(zone.MoveEntity(seller, 9, 10));
            var hp = worker.GetStat("Hitpoints");
            hp.BaseValue = situation == "healthy" ? hp.Max : 2;
            int before = hp.Value;
            Assert.True(Act(buyer, Row(buyer, Book).Command));
            WalkUntil(MerchantPickupPhase.Delivered);
            if (situation == "ordinary food")
            {
                Assert.That(hp.Value - before, Is.InRange(3, 12));
                Assert.That(box.GetProperty("PorterMealSlip"), Does.Contain("dried meat"));
                Assert.False(pack.Contents.Contains(meal));
            }
            else
            {
                Assert.AreEqual(before, hp.Value);
                Assert.True(pack.Contents.Any(e => e.BlueprintName == "DriedMeat"));
                Assert.IsNull(box.GetProperty("PorterMealSlip"));
            }
        }

        [Test]
        public void SellerCanFeedAWoundedWorkshopPorterWithoutRedirectingTheDelivery()
        {
            var meal = CinderholdCompositionTests.Factory().CreateEntity("SaltCuredPerch");
            Assert.True(seller.GetPart<InventoryPart>().AddObject(meal));
            Assert.True(Act(buyer, Row(buyer, Book).Command));
            Assert.True(zone.MoveEntity(seller, 12, 11));
            worker.GetStat("Hitpoints").BaseValue = 1;
            InventoryAction Offer() => InventorySystem.GetActions(seller, meal)
                .SingleOrDefault(row => row.Command.StartsWith("ShareMeal|"));
            var offered = Offer();
            Assert.NotNull(offered);
            var reservation = new LocalPorterReservationPart { OrderID = "another delivery" };
            meal.AddPart(reservation);
            Assert.IsNull(Offer(), "A parcel promised for delivery is not lunch.");
            Assert.False(Act(meal, offered.Command));
            meal.RemovePart(reservation);
            order.Seller = buyer;
            Assert.False(Act(meal, offered.Command), "The active seller must still be the one offering food.");
            order.Seller = seller;
            worker.GetStat("Hitpoints").BaseValue = worker.GetStat("Hitpoints").Max;
            Assert.IsNull(Offer(), "Travel alone costs no provisions.");
            worker.GetStat("Hitpoints").BaseValue = 1;
            Assert.True(Act(meal, Offer().Command));
            Assert.Greater(worker.GetStatValue("Hitpoints"), 1);
            Assert.That(MessageLog.GetLast(), Does.Contain($"Restored {worker.GetStatValue("Hitpoints") - 1} HP."));
            Assert.That(seller.GetPart<InventoryPart>().Objects, Has.No.Member(meal));
            WalkUntil(MerchantPickupPhase.Delivered);
            Assert.Greater(order.Payout, 0);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BoxQuoteShowsBothLegsAndCollectsFromTheBuyerAfterReceipt(bool namedCamp)
        {
            if (namedCamp)
            {
                box.GetPart<PackableFixturePart>().CampName = "Field camp";
                Assert.IsTrue(zone.MoveEntity(box, 40, 10));
            }
            var quote = Row(buyer, Book);
            int price = TradeSystem.GetSellPrice(moss, TradeSystem.GetTradePerformance(seller), buyer);
            string visible = string.Join(" ", WorldActionMenuUI.WrapHint(quote.Hint, 44, 3));
            Assert.That(quote.Display, Does.Contain("3 fire-moss").And.Contain(buyer.GetDisplayName()).And.Contain($"{price} drams"));
            Assert.That(visible, Does.Contain(namedCamp ? "27 steps to pickup, 28 loaded" : "4 steps to pickup, 5 loaded")
                .And.Contain(namedCamp ? "Buyer pays the 8-dram fare" : "Buyer pays the 3-dram fare")
                .And.Contain("Collect from the buyer after delivery")
                .And.Contain(namedCamp ? "Field camp at 40,10" : "camp box at 17,10").And.Not.Contain("~"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BoxQuoteFindsAnotherLoadingStanceForTheLoadedWalk(bool obstructed)
        {
            Assert.True(zone.MoveEntity(box, 44, 10));
            Assert.True(zone.MoveEntity(worker, 46, 10));
            // The near side is one step away but 35 loaded. Only the far side fits 32.
            if (obstructed)
            {
                var factory = CinderholdCompositionTests.Factory();
                for (int y = 9; y <= 11; y++)
                    Assert.True(zone.AddEntity(factory.CreateEntity("SandstoneWall"), 43, y));
                Assert.IsEmpty(Rows(buyer, Book));
                Assert.AreEqual(25, TradeSystem.GetDrams(buyer));
                Assert.AreSame(box, moss.GetPart<PhysicsPart>().InInventory);
                Assert.False(LocalPorterReservationPart.Blocks(moss));
                return;
            }

            var booking = Row(buyer, Book);
            Assert.That(booking.Hint, Does.Contain("4 steps to pickup, 32 loaded"));
            Assert.True(Act(buyer, booking.Command));
            Assert.That((order.LandingX, order.LandingY), Is.EqualTo((43, 9)));
            WalkUntil(MerchantPickupPhase.Carrying);
            Assert.AreSame(worker, moss.GetPart<PhysicsPart>().InInventory);
            WalkUntil(MerchantPickupPhase.Delivered, 33);
            Assert.AreSame(buyer, moss.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(order.Price, order.Payout);
            Assert.AreEqual(order.Fare, TradeSystem.GetDrams(worker));
        }

        [Test]
        public void DailyQuoteKeepsItsOwnApproachWhenTheOneOffUsesTheFarSide()
        {
            Assert.True(zone.MoveEntity(box, 44, 10));
            Assert.True(zone.MoveEntity(worker, 46, 10));
            Assert.That(Row(buyer, Schedule).Hint, Does.Contain("1 step to pickup, 35 loaded"));
            Assert.True(Act(buyer, Row(buyer, Schedule).Command));
            Tick(WorldClock.DayLengthTicks);
            Assert.That((order.LandingX, order.LandingY), Is.EqualTo((45, 10)));
            Assert.AreSame(box, moss.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DailyQuoteSeparatesTodayPlanningFromTheDawnAgreement(bool namedCamp)
        {
            if (namedCamp)
            {
                box.GetPart<PackableFixturePart>().CampName = "Home";
                buyer.Properties["LocalPersonalName"] = "Brinna Lowbank";
                moss.GetPart<StackerPart>().StackCount = 2;
                Assert.IsTrue(zone.MoveEntity(box, 40, 10));
                Tick(WorldClock.DayLengthTicks * 8);
            }
            var quote = Row(buyer, Schedule);
            int width = Math.Max(48, quote.Display.Length + 7) - 4;
            string shown = string.Join(" ", WorldActionMenuUI.WrapHint(quote.Hint, width, 3));
            Assert.That(shown, Does.Contain(namedCamp ? "Recheck day 10, Dawn" : "Recheck day 2, Dawn")
                .And.Contain(namedCamp ? "2 fire-moss" : "3 fire-moss")
                .And.Contain(namedCamp ? "27 steps to pickup, 28 loaded" : "4 steps to pickup, 5 loaded")
                .And.Contain("Buyer pays the fare")
                .And.Contain(namedCamp ? "Collect from Brinna Lowbank after delivery" : $"Collect from {buyer.GetDisplayName()} after delivery")
                .And.Contain("64 steps max loaded")
                .And.Not.Contain("~"));
            Assert.That(quote.Display, Does.Contain("per unit"));
            Assert.That(order.ScheduleId, Is.Null);
            Assert.That(TradeSystem.GetDrams(buyer), Is.EqualTo(25));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MerchantPickupAndReservedJourneyAreExclusiveInEitherOrder(bool journeyFirst)
        {
            var booking = Row(buyer, Book);
            var tx = new Core.Inventory.InventoryTransaction();
            bool Reserve() => WorkerCalendarPart.TryReserve(worker, "trip", "carrier", 0, 400, tx);
            if (journeyFirst)
            {
                Assert.True(Reserve());
                Assert.IsEmpty(Rows(buyer, Book));
                tx.Commit();
                Assert.False(Act(buyer, booking.Command));
                Assert.AreEqual(25, TradeSystem.GetDrams(buyer));
                Assert.False(LocalPorterReservationPart.Blocks(moss));
                var release = new Core.Inventory.InventoryTransaction();
                Assert.True(WorkerCalendarPart.TryRelease(worker, "trip", "carrier", release));
                release.Commit();
                Assert.True(Act(buyer, Row(buyer, Book).Command));
            }
            else
            {
                Assert.True(Act(buyer, booking.Command));
                Assert.False(Reserve());
                Assert.True(Act(buyer, Row(buyer, Cancel).Command));
                Assert.True(Reserve());
                tx.Rollback();
            }
        }

        [Test]
        public void PorterCarriesExactStackAndOnlyReceiptOpensPayment()
        {
            var booking = Row(buyer, Book);
            int quote = TradeSystem.GetSellPrice(moss, TradeSystem.GetTradePerformance(seller), buyer);
            Assert.IsTrue(Act(buyer, booking.Command));
            Assert.IsFalse(Act(buyer, booking.Command));
            Assert.That(order.Phase, Is.EqualTo(MerchantPickupPhase.Collecting));
            Assert.That(order.Price, Is.EqualTo(quote));
            Assert.That(TradeSystem.GetDrams(buyer), Is.EqualTo(25 - order.Price - order.Fare));
            Assert.IsTrue(LocalPorterReservationPart.Blocks(moss));
            Assert.IsTrue(LocalPorterReservationPart.Blocks(box));
            Assert.IsEmpty(Rows(buyer, Pay));
            string booked = PickupSlip(box, seller);
            Assert.That(booked, Does.Contain("3 fire-moss").And.Contain("reserved in this box")
                .And.Contain($"Payment held: {quote} drams").And.Contain("after delivery"));
            Assert.That(PickupSlip(box, worker), Does.Not.Contain("Payment held"));
            Assert.That(PickupSlip(buyer, seller), Does.Contain("reserved in your camp box"));

            WalkUntil(MerchantPickupPhase.Carrying);
            Assert.That(worker.GetPart<InventoryPart>().Objects, Does.Contain(moss));
            Assert.That(box.GetPart<ContainerPart>().Contents, Is.EqualTo(new[] { spare }));
            Assert.That(zone.GetEntityPosition(box), Is.EqualTo((17, 10)));
            Assert.IsFalse(LocalPorterReservationPart.Blocks(box));
            Assert.IsTrue(LocalPorterReservationPart.Blocks(moss));
            Assert.IsEmpty(Rows(buyer, Pay));
            Assert.That(TradeSystem.GetDrams(seller), Is.EqualTo(4));
            Assert.That(TradeSystem.GetDrams(worker), Is.Zero);
            Assert.That(PickupSlip(box, seller), Does.Contain("is carrying 3 fire-moss").And.Contain("Payment held"));
            Assert.That(PickupSlip(box, seller), Does.Not.Contain("ready to collect"));

            WalkUntil(MerchantPickupPhase.Delivered);
            Assert.That(buyer.GetPart<InventoryPart>().Objects, Does.Contain(moss));
            Assert.That(moss.GetPart<StackerPart>().StackCount, Is.EqualTo(3));
            Assert.That(order.Escrow, Is.Zero);
            Assert.That(TradeSystem.GetDrams(worker), Is.EqualTo(order.Fare));
            Assert.IsFalse(LocalPorterReservationPart.Blocks(moss));
            Assert.That(PickupSlip(box, seller), Does.Contain("received 3 fire-moss")
                .And.Contain($"Payment ready: {quote} drams").And.Contain("Collect from"));
            var payout = Row(buyer, Pay);
            Assert.IsTrue(Act(buyer, payout.Command));
            Assert.IsFalse(Act(buyer, payout.Command));
            Assert.That(TradeSystem.GetDrams(seller), Is.EqualTo(4 + quote));
            Assert.IsEmpty(Rows(buyer, Book));
            Assert.That(PickupSlip(buyer, seller), Does.Contain("Payment collected"));
            Assert.That(PickupSlip(box, seller), Does.Not.Contain("Payment"));
        }

        private string PickupSlip(Entity target, Entity viewer)
            => string.Join("\n", WorldActionMenuUI.BuildStatusLinesFor(target, zone.GetEntityCell(target), zone, viewer));

        [TestCase(false)]
        [TestCase(true)]
        public void BookedCampBoxExplainsWhyOpenIsUnavailableAndReopensAfterRelease(bool cancel)
        {
            var contents = box.GetPart<ContainerPart>();
            var at = zone.GetEntityCell(box);
            at.Explored = at.IsVisible = true;
            Assert.True(Act(buyer, Row(buyer, Book).Command));
            Assert.True(zone.MoveEntity(seller, 18, 10));

            var open = WorldMenuLayout.Target(box, at, seller).SingleOrDefault(row => row.Name == "Open");
            Assert.NotNull(open, "A booked box still explains its Open action.");
            Assert.True(open.IsDisabled);
            Assert.AreEqual("pickup-reserved", open.DisabledCode);
            Assert.That(open.DisabledReason.ToLowerInvariant(), Does.Contain("contents")
                .And.Contain("stay").And.Contain("pickup or cancellation"));
            Assert.False(Act(box, "OpenContainer"), "A stale Open action cannot bypass the reservation.");
            foreach (var item in new[] { moss, spare })
                Assert.False(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(box, item), seller, zone).Success);
            CollectionAssert.AreEqual(new[] { moss, spare }, contents.Contents);
            Assert.AreSame(box, moss.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(box, spare.GetPart<PhysicsPart>().InInventory);

            if (cancel)
            {
                Assert.True(zone.MoveEntity(seller, 9, 10));
                Assert.True(Act(buyer, Row(buyer, Cancel).Command));
                CollectionAssert.AreEqual(new[] { moss, spare }, contents.Contents);
                Assert.AreSame(box, moss.GetPart<PhysicsPart>().InInventory);
                Assert.AreEqual(3, moss.GetPart<StackerPart>().StackCount);
                Assert.True(zone.MoveEntity(seller, 18, 10));
            }
            else
            {
                WalkUntil(MerchantPickupPhase.Carrying);
                CollectionAssert.AreEqual(new[] { spare }, contents.Contents);
                Assert.AreSame(worker, moss.GetPart<PhysicsPart>().InInventory);
                Assert.AreEqual(3, moss.GetPart<StackerPart>().StackCount);
            }

            Assert.AreSame(box, spare.GetPart<PhysicsPart>().InInventory);
            open = WorldMenuLayout.Target(box, at, seller).Single(row => row.Name == "Open");
            Assert.False(open.IsDisabled);
            Assert.AreEqual("OpenContainer", open.Command);
            Assert.True(Act(box, open.Command));
            Assert.True(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(box, spare), seller, zone).Success);
            Assert.AreSame(seller, spare.GetPart<PhysicsPart>().InInventory);
            Assert.False(contents.Contents.Contains(spare));
        }

        [Test]
        public void BookedCampBoxDistinguishesSellerLotFromOtherContentsWithoutDisclosingThem()
        {
            var at = zone.GetEntityCell(box);
            at.Explored = at.IsVisible = true;
            spare.GetPart<RenderPart>().DisplayName = "private timber marker";
            Assert.True(Act(buyer, Row(buyer, Book).Command));
            var outsider = CinderholdCompositionTests.Player();
            outsider.ID = "pickup-outsider";
            outsider.AddPart(new PhysicsPart { Takeable = false });
            Assert.True(zone.AddEntity(outsider, 18, 10));

            var sellerStatus = PickupSlip(box, seller);
            Assert.That(sellerStatus, Does.Contain("3 fire-moss").And.Contain("reserved in this box"));
            Assert.That(sellerStatus.ToLowerInvariant(), Does.Contain("other items").And.Contain("stay"));
            var examine = box.GetPart<ExaminablePart>();
            Assert.That(examine.BuildWorldExamineLine(zone, at, seller), Does.Contain("3 fire-moss reserved in this box")
                .And.Contain("Other items stay in the box"));
            Assert.That(examine.BuildWorldExamineLine(zone, at, outsider), Does.Not.Contain("3 fire-moss")
                .And.Not.Contain("Payment held"));
            var publicStatus = PickupSlip(box, outsider).ToLowerInvariant();
            Assert.That(publicStatus, Does.Not.Contain("fire-moss").And.Not.Contain("timber")
                .And.Not.Contain("other items").And.Not.Contain("payment held"));
            var publicOpen = WorldMenuLayout.Target(box, at, outsider).Single(row => row.Name == "Open");
            Assert.True(publicOpen.IsDisabled);
            Assert.That(publicOpen.DisabledReason.ToLowerInvariant(), Does.Not.Contain("fire-moss")
                .And.Not.Contain("timber").And.Not.Contain("payment"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void UndisclosedBookedBoxDoesNotShowTheNewAccessOrSpareStockLines(bool hiddenRenderer)
        {
            var cell = zone.GetEntityCell(box);
            cell.Explored = cell.IsVisible = true;
            Assert.True(Act(buyer, Row(buyer, Book).Command));
            Assert.True(zone.MoveEntity(seller, 18, 10));
            if (hiddenRenderer) box.GetPart<RenderPart>().Visible = false;
            else cell.IsVisible = false;

            Assert.False(WorldMenuLayout.Target(box, cell, seller).Any(row => row.Name == "Open"));
            Assert.That(PickupSlip(box, seller), Does.Not.Contain("Other items stay"));
            Assert.That(box.GetPart<ContainerPart>().Contents, Is.EqualTo(new[] { moss, spare }));
        }

        [Test]
        public void BuyerGroupsNewPickupArrangementsAndKeepsCancelAndStopDirect()
        {
            const string arrange = "arrange pickup";
            var cell = zone.GetEntityCell(buyer);
            var root = WorldMenuLayout.Target(buyer, cell, seller);
            Assert.AreEqual(1, root.Count(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == arrange));
            Assert.False(root.Any(row => row.Command.StartsWith(Book) || row.Command.StartsWith(Schedule)));
            var choices = WorldMenuLayout.Children(cell, seller, arrange, buyer, false);
            var schedule = choices.Single(row => row.Command.StartsWith(Schedule));
            Assert.AreEqual(ActionTime.Free, schedule.Time);
            Assert.AreEqual(ActionTime.OneAction, choices.Single(row => row.Command.StartsWith(Book)).Time);
            Assert.That(schedule.Display, Does.Contain("At least"));
            Assert.That(order.ScheduleId, Is.Null);
            Assert.That(TradeSystem.GetDrams(buyer), Is.EqualTo(25));

            Assert.True(Act(buyer, schedule.Command));
            root = WorldMenuLayout.Target(buyer, cell, seller);
            Assert.True(root.Any(row => row.Command.StartsWith(Stop)));
            var booking = root.Single(row => row.Command.StartsWith(Book));
            Assert.False(root.Any(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == arrange));
            Assert.True(Act(buyer, booking.Command));
            root = WorldMenuLayout.Target(buyer, cell, seller);
            Assert.True(root.Any(row => row.Command.StartsWith(Cancel)));
            Assert.True(root.Any(row => row.Command.StartsWith(Stop)));
        }

        [Test]
        public void ChangedQuoteAndCancellationLeaveStockAndMoneyIntact()
        {
            string stale = Row(buyer, Book).Command;
            moss.GetPart<StackerPart>().StackCount = 2;
            Assert.IsFalse(Act(buyer, stale));
            Assert.That(TradeSystem.GetDrams(buyer), Is.EqualTo(25));
            Assert.IsTrue(Act(buyer, Row(buyer, Book).Command));
            string cancel = Row(buyer, Cancel).Command;
            Assert.IsTrue(Act(buyer, cancel));
            Assert.IsFalse(Act(buyer, cancel));
            Assert.That(order.Phase, Is.EqualTo(MerchantPickupPhase.Released));
            Assert.IsFalse(LocalPorterReservationPart.Blocks(box));
            Assert.IsFalse(LocalPorterReservationPart.Blocks(moss));
            Assert.That(box.GetPart<ContainerPart>().Contents, Does.Contain(moss));
            Assert.That(TradeSystem.GetDrams(buyer), Is.EqualTo(25));
        }

        [Test]
        public void BlockedLoadingSquareHoldsOneReservationAndResumes()
        {
            Assert.IsTrue(Act(buyer, Row(buyer, Book).Command));
            var wall = CinderholdCompositionTests.Factory().CreateEntity("SandstoneWall");
            Assert.IsTrue(zone.AddEntity(wall, order.LandingX, order.LandingY));
            for (int turn = 0; turn < 10; turn++) AIBoredEvent.Check(worker);
            Assert.That(order.Phase, Is.EqualTo(MerchantPickupPhase.Collecting));
            Assert.That(order.Escrow, Is.EqualTo(order.Price + order.Fare));
            Assert.IsTrue(LocalPorterReservationPart.Blocks(box));
            Assert.IsTrue(zone.RemoveEntity(wall));
            WalkUntil(MerchantPickupPhase.Carrying);
            WalkUntil(MerchantPickupPhase.Delivered);
        }

        [Test]
        public void CarrierDeathLeavesRecoverableExactMossAndRefundsBuyer()
        {
            Assert.IsTrue(Act(buyer, Row(buyer, Book).Command));
            WalkUntil(MerchantPickupPhase.Carrying);
            var position = zone.GetEntityPosition(worker);
            CombatSystem.HandleDeath(worker, null, zone);
            Assert.That(order.Phase, Is.EqualTo(MerchantPickupPhase.Released));
            Assert.That(zone.GetEntityPosition(moss), Is.EqualTo(position));
            Assert.IsFalse(LocalPorterReservationPart.Blocks(moss));
            Assert.That(TradeSystem.GetDrams(buyer), Is.EqualTo(25));
            Assert.That(order.Payout, Is.Zero);
        }

        [Test]
        public void DailyScheduleUsesRealLotsAndKeepsEarlierUncollectedPayments()
        {
            moss.GetPart<StackerPart>().StackCount = 1;
            var schedule = Row(buyer, Schedule);
            Assert.That(schedule.Hint, Does.Contain("day 2").And.Contain("Dawn"));
            Assert.IsTrue(Act(buyer, schedule.Command));
            Assert.IsFalse(Act(buyer, schedule.Command));
            Assert.That(TradeSystem.GetDrams(buyer), Is.EqualTo(25));
            Assert.IsFalse(LocalPorterReservationPart.Blocks(moss));
            var day = WorldClock.DayLengthTicks;
            Tick(day - 1);
            Assert.That(order.Phase, Is.EqualTo(MerchantPickupPhase.Ready));
            Tick(day);
            WalkUntil(MerchantPickupPhase.Delivered);
            int firstPay = order.Payout;
            Assert.That(firstPay, Is.GreaterThan(0));
            string firstClaim = Row(buyer, Pay).Command;
            Assert.That(order.Revision, Is.EqualTo(1));

            var second = CinderholdCompositionTests.Factory().CreateEntity("FireMoss");
            Assert.IsTrue(box.GetPart<ContainerPart>().AddItem(second));
            Tick(day + 100);
            Assert.That(order.Revision, Is.EqualTo(1));
            Assert.IsFalse(LocalPorterReservationPart.Blocks(second));
            Tick(day * 2);
            Assert.That(order.Revision, Is.EqualTo(2));
            Assert.That(order.Payout, Is.EqualTo(firstPay));
            Assert.That(PickupSlip(box, seller), Does.Contain($"Payment held: {order.Price} drams")
                .And.Contain($"Earlier deliveries: {firstPay} drams ready to collect"));
            WalkUntil(MerchantPickupPhase.Delivered);
            Assert.That(buyer.GetPart<InventoryPart>().Objects, Does.Contain(moss));
            Assert.That(buyer.GetPart<InventoryPart>().Objects, Does.Contain(second));
            Assert.That(order.Payout, Is.EqualTo(firstPay + order.Price));
            Assert.IsFalse(Act(buyer, firstClaim));
            Assert.False(seller.Properties.ContainsKey("TradeReceipt.0"), "delivery alone is not a payment collected");
            Assert.IsTrue(Act(buyer, Row(buyer, Pay).Command));
            Assert.That(seller.Properties.TryGetValue("TradeReceipt.0", out var receipt), Is.True);
            Assert.That(receipt, Does.Contain($"You collect {firstPay + order.Price} drams"));
            Assert.That(TradeSystem.GetDrams(seller), Is.EqualTo(4 + firstPay + order.Price));
            Assert.That(box.GetPart<ContainerPart>().Contents, Is.EqualTo(new[] { spare }));
        }

        [Test]
        public void MissedDaysAndUnavailableFundsNeverCreateExtraBookings()
        {
            Assert.IsTrue(Act(buyer, Row(buyer, Schedule).Command));
            var store = box.GetPart<ContainerPart>();
            Assert.IsTrue(store.RemoveItem(moss));
            int day = WorldClock.DayLengthTicks;
            Tick(day * 9);
            Assert.That(order.Revision, Is.Zero);
            Assert.That(TradeSystem.GetDrams(buyer), Is.EqualTo(25));
            Assert.IsTrue(store.AddItem(moss));
            TradeSystem.SetDrams(buyer, 0);
            Tick(day * 9 + 100);
            Assert.That(order.Revision, Is.Zero);
            Assert.IsFalse(LocalPorterReservationPart.Blocks(moss));
            TradeSystem.SetDrams(buyer, 25);
            Tick(day * 9 + 200);
            WalkUntil(MerchantPickupPhase.Delivered);
            var replacement = CinderholdCompositionTests.Factory().CreateEntity("FireMoss");
            Assert.IsTrue(store.AddItem(replacement));
            Tick(day * 9 + 300);
            Assert.That(order.Revision, Is.EqualTo(1));
            Assert.IsFalse(LocalPorterReservationPart.Blocks(replacement));
        }

        [Test]
        public void ScheduleStaysWithTheAgreedPlacementAndCanBeStopped()
        {
            Assert.IsTrue(Act(buyer, Row(buyer, Schedule).Command));
            Assert.IsTrue(zone.MoveEntity(box, 17, 11));
            int day = WorldClock.DayLengthTicks;
            Tick(day);
            Assert.That(order.Revision, Is.Zero);
            Assert.IsFalse(LocalPorterReservationPart.Blocks(moss));
            Assert.IsTrue(Act(buyer, Row(buyer, Stop).Command));
            Tick(day * 2);
            Assert.That(order.Revision, Is.Zero);
        }

        [Test]
        public void FullWorkshopDrawsDownBeforeTheNextScheduledStack()
        {
            moss.GetPart<StackerPart>().StackCount = 1;
            Assert.IsTrue(Act(buyer, Row(buyer, Schedule).Command));
            var held = CinderholdCompositionTests.Factory().CreateEntity("FireMoss");
            held.GetPart<StackerPart>().StackCount = 3;
            Assert.IsTrue(buyer.GetPart<InventoryPart>().AddObject(held));
            Tick(WorldClock.DayLengthTicks);
            Assert.That(order.Revision, Is.Zero);
            held.GetPart<StackerPart>().StackCount = 2;
            Tick(WorldClock.DayLengthTicks + 100);
            Assert.That(order.Revision, Is.EqualTo(1));
            Assert.IsTrue(LocalPorterReservationPart.Blocks(moss));
        }

        [Test]
        public void DailyAgreementCanQuoteLongReturnSeparatelyFromOneOffPickup()
        {
            Assert.IsTrue(zone.MoveEntity(buyer, 60, 10));
            Assert.IsTrue(zone.MoveEntity(seller, 61, 10));

            Assert.IsEmpty(Rows(buyer, Book));
            var schedule = Row(buyer, Schedule);
            Assert.That(schedule.Hint, Does.Contain("64 steps"));
            Assert.IsTrue(Act(buyer, schedule.Command));
            Assert.That(TradeSystem.GetDrams(buyer), Is.EqualTo(25));
        }

        [Test]
        public void ANewAgreementStillRequiresCollectingEarlierPayment()
        {
            Assert.IsTrue(Act(buyer, Row(buyer, Book).Command));
            WalkUntil(MerchantPickupPhase.Delivered);
            var second = CinderholdCompositionTests.Factory().CreateEntity("FireMoss");
            Assert.IsTrue(box.GetPart<ContainerPart>().AddItem(second));
            Assert.IsTrue(zone.MoveEntity(buyer, 60, 10));
            Assert.IsTrue(zone.MoveEntity(seller, 61, 10));
            Assert.IsEmpty(Rows(buyer, Schedule));
            Assert.IsTrue(Act(buyer, Row(buyer, Pay).Command));
            var stale = Row(buyer, Schedule).Command;
            order.Payout = 1;
            Assert.IsFalse(Act(buyer, stale));
            Assert.That(order.ScheduleId, Is.Null);
            Assert.That(order.Payout, Is.EqualTo(1));
        }

        [Test]
        public void DailyReturnPauseAndStopKeepTheFundedPhysicalLoad()
        {
            Assert.IsTrue(Act(buyer, Row(buyer, Schedule).Command));
            Assert.IsTrue(zone.MoveEntity(buyer, 60, 10));
            Tick(WorldClock.DayLengthTicks);
            WalkUntil(MerchantPickupPhase.Carrying);
            Assert.That(order.Fare, Is.EqualTo(7));

            var factory = CinderholdCompositionTests.Factory();
            var obstruction = Enumerable.Range(0, 80).TakeWhile(y => zone.GetCell(35, y) != null)
                .Select(y => (wall: factory.CreateEntity("SandstoneWall"), y)).ToArray();
            foreach (var (wall, y) in obstruction) Assert.IsTrue(zone.AddEntity(wall, 35, y));
            Assert.IsTrue(zone.MoveEntity(seller, 61, 10));
            Assert.IsTrue(Act(buyer, Row(buyer, Stop).Command));
            Assert.That(order.ScheduleId, Is.Null);
            var at = zone.GetEntityPosition(worker);
            AIBoredEvent.Check(worker);
            Assert.That(zone.GetEntityPosition(worker), Is.EqualTo(at));
            Assert.That(worker.GetPart<InventoryPart>().Objects, Does.Contain(moss));
            Assert.That(order.Escrow, Is.EqualTo(order.Price + order.Fare));
            Assert.IsEmpty(Rows(buyer, Pay));

            foreach (var (wall, _) in obstruction) Assert.IsTrue(zone.RemoveEntity(wall));
            WalkUntil(MerchantPickupPhase.Delivered, 64);
            Assert.That(buyer.GetPart<InventoryPart>().Objects, Does.Contain(moss));
            Assert.That(TradeSystem.GetDrams(worker), Is.EqualTo(7));
            Assert.That(order.Payout, Is.EqualTo(order.Price));
            var payout = Row(buyer, Pay);
            Assert.IsTrue(Act(buyer, payout.Command));
            Assert.IsFalse(Act(buyer, payout.Command));
        }

        [Test]
        public void DailyPickupBeyondItsReturnRangeLeavesAUsefulWaitReason()
        {
            Assert.IsTrue(zone.MoveEntity(box, 5, 10));
            Assert.IsTrue(Act(buyer, Row(buyer, Schedule).Command));
            Assert.IsTrue(zone.MoveEntity(buyer, 79, 10));
            Tick(WorldClock.DayLengthTicks);

            Assert.That(order.ScheduleNote, Does.Contain("64 steps"));
            Assert.That(order.Revision, Is.Zero);
            Assert.That(order.Escrow, Is.Zero);
            Assert.IsFalse(LocalPorterReservationPart.Blocks(moss));
            Assert.That(box.GetPart<ContainerPart>().Contents, Does.Contain(moss));
        }

        [TestCase("untakeable")]
        [TestCase("no-capacity")]
        [TestCase("no-trade")]
        [TestCase("unfunded")]
        [TestCase("foreign-box")]
        public void RefusesUnavailableLots(string refusal)
        {
            switch (refusal)
            {
                case "untakeable": moss.GetPart<PhysicsPart>().Takeable = false; break;
                case "no-capacity": worker.GetPart<InventoryPart>().MaxWeight = 0; break;
                case "no-trade": moss.SetTag("NoTrade"); break;
                case "unfunded": TradeSystem.SetDrams(buyer, 0); break;
                case "foreign-box": box.GetPart<InstallationMarkerPart>().Origin = "Generated"; break;
            }
            Assert.IsEmpty(Rows(buyer, Book));
            Assert.That(order.Escrow, Is.Zero);
            Assert.IsFalse(LocalPorterReservationPart.Blocks(moss));
        }

        private RecordedRoute SurveyNorthYard()
        {
            var route = new RecordedRoute { Name = "North yard" };
            var positions = new[] { (16, 9), (16, 8), (16, 7), (16, 6), (15, 6), (14, 6), (13, 6), (12, 6), (11, 6), (10, 7), (10, 8), (10, 9) };
            foreach (var (x, y) in positions)
                route.Points.Add(new RecordedRoutePoint { ZoneId = zone.ZoneID, X = x, Y = y,
                    Kind = route.Points.Count == 0 ? RouteFootfallKind.Start : RouteFootfallKind.Walk, Required = x == 16 && y == 6 });
            if (!seller.HasPart<RecordedRoutesPart>()) seller.AddPart(new RecordedRoutesPart());
            seller.GetPart<RecordedRoutesPart>().Saved.Add(route);
            return route;
        }

        [TestCase(1, "Book merchant pickup")]
        [TestCase(17, "Schedule merchant pickup")]
        public void CampBoxReportsAnOccupiedStartOnceWithinTheApplicableWalkLimit(int laps, string service)
        {
            Assert.True(zone.MoveEntity(box, 12, 9));
            var route = new RecordedRoute { Name = "Yard circuit" };
            for (int i = 0; i <= 2 * laps; i++)
                route.Points.Add(new RecordedRoutePoint { ZoneId = zone.ZoneID, X = 11, Y = 9 - i % 2,
                    Kind = i == 0 ? RouteFootfallKind.Start : RouteFootfallKind.Walk });
            var journal = new RecordedRoutesPart();
            seller.AddPart(journal);
            journal.Saved.Add(route);
            Assert.True(zone.MoveEntity(seller, 11, 9));
            var rows = WorldInteractionSystem.GatherCellActions(buyer, zone.GetEntityCell(buyer), seller);
            var held = rows.Single(row => row.Display.Contains(route.Name));
            Assert.That(held.Name, Is.EqualTo(service));
            Assert.That(held.IsDisabled, Is.True);
            Assert.That(held.Display, Does.Not.Contain("dram"));
            Assert.False(Act(buyer, held.Command));
            Assert.That(order.ScheduleId, Is.Null);
            Assert.AreSame(box, moss.GetPart<PhysicsPart>().InInventory);
            route.Points[1].Kind = RouteFootfallKind.Gap;
            Assert.False(WorldInteractionSystem.GatherCellActions(buyer, zone.GetEntityCell(buyer), seller)
                .Any(row => row.Display.Contains(route.Name)));
            route.Points[1].Kind = RouteFootfallKind.Walk;
            Assert.True(zone.MoveEntity(seller, 9, 10));
            var offered = WorldInteractionSystem.GatherCellActions(buyer, zone.GetEntityCell(buyer), seller)
                .Where(row => row.Display.Contains(route.Name)).ToList();
            Assert.True(offered.Any(row => row.Name == service && !row.IsDisabled));
            Assert.That(offered.Any(row => row.Name == "Book merchant pickup"), Is.EqualTo(laps == 1));
        }

        [Test]
        public void AnOrdinaryPickupOnTheNearSideDoesNotAdvertiseAnUnreachableRecordedStart()
        {
            Assert.True(zone.MoveEntity(worker, 10, 12));
            Assert.True(zone.MoveEntity(box, 42, 12));
            Assert.True(zone.MoveEntity(buyer, 44, 12));
            Assert.True(zone.MoveEntity(seller, 43, 12));
            var route = new RecordedRoute { Name = "Far side" };
            route.Points.Add(new RecordedRoutePoint { ZoneId = zone.ZoneID, X = 43, Y = 12, Kind = RouteFootfallKind.Start });
            route.Points.Add(new RecordedRoutePoint { ZoneId = zone.ZoneID, X = 43, Y = 11, Kind = RouteFootfallKind.Walk });
            var journal = new RecordedRoutesPart();
            seller.AddPart(journal);
            journal.Saved.Add(route);
            var rows = WorldInteractionSystem.GatherCellActions(buyer, zone.GetEntityCell(buyer), seller);
            Assert.True(rows.Any(row => row.Name == "Book merchant pickup" && !row.IsDisabled));
            Assert.False(rows.Any(row => row.Display.Contains(route.Name)));
        }

        [Test]
        public void ShopPorterFollowsTheAgreedLoadedWalkAndPaysTheQuotedFare()
        {
            var route = SurveyNorthYard();
            var ordinary = Rows(buyer, Book).Single(a => !a.Display.Contains(route.Name));
            var chosen = Rows(buyer, Book).Single(a => a.Display.Contains(route.Name));
            Assert.That(ordinary.Hint, Does.Contain("5 loaded"));
            // The porter takes two cardinal steps along the traveler’s diagonal.
            Assert.That(chosen.Hint, Does.Contain("12 loaded (saved route)").And.Contain("4-dram fare"));
            Assert.That(ordinary.Hint, Does.Not.Contain("(saved route)"));
            Assert.True(Act(buyer, chosen.Command));
            int agreedFare = order.Fare;
            seller.GetPart<RecordedRoutesPart>().Saved.Clear();
            WalkUntil(MerchantPickupPhase.Carrying);
            bool passedYard = false;
            for (int i = 0; i < 24 && order.Phase == MerchantPickupPhase.Carrying; i++)
            {
                AIBoredEvent.Check(worker);
                if (zone.GetEntityPosition(worker) == (16, 6)) passedYard = true;
            }
            Assert.True(passedYard);
            Assert.AreEqual(MerchantPickupPhase.Delivered, order.Phase);
            Assert.AreSame(buyer, moss.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(agreedFare, TradeSystem.GetDrams(worker));
            Assert.True(Act(buyer, Row(buyer, Pay).Command));
            Assert.That(Rows(buyer, Pay), Is.Empty);
        }

        [Test]
        public void ShopPorterWaitsForTheRequiredStopAndKeepsTheGoods()
        {
            var route = SurveyNorthYard();
            Assert.True(Act(buyer, Rows(buyer, Book).Single(a => a.Display.Contains(route.Name)).Command));
            WalkUntil(MerchantPickupPhase.Carrying);
            var wall = CinderholdCompositionTests.Factory().CreateEntity("SandstoneWall");
            Assert.True(zone.AddEntity(wall, 16, 6));
            for (int i = 0; i < 24; i++) AIBoredEvent.Check(worker);
            Assert.That(order.Phase, Is.EqualTo(MerchantPickupPhase.Carrying));
            Assert.That(moss.GetPart<PhysicsPart>().InInventory, Is.SameAs(worker));
            Assert.That(order.Note, Does.Contain(route.Name));
            Assert.That(order.Payout, Is.Zero);
            Assert.True(zone.RemoveEntity(wall));
            WalkUntil(MerchantPickupPhase.Delivered);
        }

        [Test]
        public void EditingARecordedShopWalkInvalidatesItsQuoteButLeavesOrdinaryPickup()
        {
            var route = SurveyNorthYard();
            var old = Rows(buyer, Book).Single(a => a.Display.Contains(route.Name));
            route.Points[3].Required = false;
            Assert.False(Act(buyer, old.Command));
            Assert.That(TradeSystem.GetDrams(buyer), Is.EqualTo(25));
            route.Points[0].X = 5;
            Assert.That(Rows(buyer, Book).Any(a => a.Display.Contains(route.Name)), Is.False);
            Assert.True(Act(buyer, Row(buyer, Book).Command));
        }

        [Test]
        public void DailyShopDeliveriesReuseTheSurveyAfterItLeavesTheJournal()
        {
            int day = WorldClock.DayLengthTicks;
            var route = SurveyNorthYard();
            moss.GetPart<StackerPart>().StackCount = 1;
            var daily = Rows(buyer, Schedule).Single(a => a.Display.Contains(route.Name));
            Assert.That(daily.Hint, Does.Contain("12 loaded (saved route)"));
            Assert.True(Act(buyer, daily.Command));
            seller.GetPart<RecordedRoutesPart>().Saved.Clear();
            Assert.That(PickupSlip(box, seller), Does.Contain(route.Name));
            for (int visit = 1; visit <= 2; visit++)
            {
                Tick(day * visit);
                Assert.That(order.Phase, Is.EqualTo(MerchantPickupPhase.Collecting));
                Assert.That(order.LoadedWalk.Route.Name, Is.EqualTo(route.Name));
                Assert.That(order.LoadedWalk.Next, Is.Zero);
                WalkUntil(MerchantPickupPhase.Carrying);
                bool visited = false;
                for (int i = 0; i < 30 && order.Phase == MerchantPickupPhase.Carrying; i++)
                {
                    AIBoredEvent.Check(worker);
                    if (zone.GetEntityPosition(worker) == (16, 6)) visited = true;
                }
                Assert.True(visited);
                Assert.That(order.Phase, Is.EqualTo(MerchantPickupPhase.Delivered));
                if (visit == 1) Assert.True(box.GetPart<ContainerPart>().AddItem(CinderholdCompositionTests.Factory().CreateEntity("FireMoss")));
            }
            Assert.That(order.Payout, Is.GreaterThan(order.Price));
            Assert.True(Act(buyer, Row(buyer, Pay).Command));
        }

        [Test]
        public void ALongSurveyCanUseTheDailyPickupDistance()
        {
            Assert.True(zone.MoveEntity(box, 46, 10));
            Assert.True(zone.MoveEntity(worker, 48, 10));
            var route = new RecordedRoute { Name = "Long walk" };
            for (int x = 45; x >= 11; x--)
                route.Points.Add(new RecordedRoutePoint { ZoneId = zone.ZoneID, X = x, Y = 9,
                    Kind = x == 45 ? RouteFootfallKind.Start : RouteFootfallKind.Walk });
            if (!seller.HasPart<RecordedRoutesPart>()) seller.AddPart(new RecordedRoutesPart());
            seller.GetPart<RecordedRoutesPart>().Saved.Add(route);
            Assert.That(Rows(buyer, Book).Any(a => a.Display.Contains(route.Name)), Is.False);
            var daily = Rows(buyer, Schedule).Single(a => a.Display.Contains(route.Name));
            Assert.That(daily.Hint, Does.Contain("34 loaded"));
            Assert.True(Act(buyer, daily.Command));
            Tick(WorldClock.DayLengthTicks);
            WalkUntil(MerchantPickupPhase.Delivered, 55);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DailySurveyWaitsWithoutSpendingWhenTheBuyerOrRoadIsUnavailable(bool movedBuyer)
        {
            var route = SurveyNorthYard();
            Assert.True(Act(buyer, Rows(buyer, Schedule).Single(a => a.Display.Contains(route.Name)).Command));
            var wall = CinderholdCompositionTests.Factory().CreateEntity("SandstoneWall");
            if (movedBuyer) Assert.True(zone.MoveEntity(buyer, 10, 15));
            else Assert.True(zone.AddEntity(wall, 16, 6));
            int day = WorldClock.DayLengthTicks;
            Tick(day);
            Assert.IsFalse(LocalPorterReservationPart.Blocks(moss));
            Assert.That(order.Escrow, Is.Zero);
            Assert.That(TradeSystem.GetDrams(buyer), Is.EqualTo(25));
            Assert.That(order.ScheduleNote, Does.Contain(route.Name));
            if (movedBuyer) Assert.True(zone.MoveEntity(buyer, 10, 10));
            else Assert.True(zone.RemoveEntity(wall));
            Tick(day + 60);
            WalkUntil(MerchantPickupPhase.Delivered);
            Assert.That(order.Revision, Is.EqualTo(1));
        }

        private InventoryAction[] Rows(Entity target, string prefix) =>
            WorldInteractionSystem.GatherCellActions(target, zone.GetEntityCell(target), seller)
                .Where(row => row.Command?.StartsWith(prefix, StringComparison.Ordinal) == true).ToArray();
        private InventoryAction Row(Entity target, string prefix) => Rows(target, prefix).Single();
        private bool Act(Entity target, string command) =>
            InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(target, command), seller, zone).Success;
        private void Tick(int tick)
        {
            typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount)).SetValue(TurnManager.Active, tick);
            AIBoredEvent.Check(worker);
        }
        private void WalkUntil(MerchantPickupPhase phase, int maxActions = 32)
        {
            for (int step = 0; order.Phase != phase && step < maxActions; step++) AIBoredEvent.Check(worker);
            Assert.That(order.Phase, Is.EqualTo(phase));
        }
    }
}
