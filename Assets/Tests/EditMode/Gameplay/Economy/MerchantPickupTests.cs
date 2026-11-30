using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class MerchantPickupTests
    {
        private const string Book = "MerchantPickupBook|";
        private const string Pay = "MerchantPickupPay|";
        private const string Cancel = "MerchantPickupCancel|";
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

            WalkUntil(MerchantPickupPhase.Carrying);
            Assert.That(worker.GetPart<InventoryPart>().Objects, Does.Contain(moss));
            Assert.That(box.GetPart<ContainerPart>().Contents, Is.EqualTo(new[] { spare }));
            Assert.That(zone.GetEntityPosition(box), Is.EqualTo((17, 10)));
            Assert.IsFalse(LocalPorterReservationPart.Blocks(box));
            Assert.IsTrue(LocalPorterReservationPart.Blocks(moss));
            Assert.IsEmpty(Rows(buyer, Pay));
            Assert.That(TradeSystem.GetDrams(seller), Is.EqualTo(4));
            Assert.That(TradeSystem.GetDrams(worker), Is.Zero);

            WalkUntil(MerchantPickupPhase.Delivered);
            Assert.That(buyer.GetPart<InventoryPart>().Objects, Does.Contain(moss));
            Assert.That(moss.GetPart<StackerPart>().StackCount, Is.EqualTo(3));
            Assert.That(order.Escrow, Is.Zero);
            Assert.That(TradeSystem.GetDrams(worker), Is.EqualTo(order.Fare));
            Assert.IsFalse(LocalPorterReservationPart.Blocks(moss));
            var payout = Row(buyer, Pay);
            Assert.IsTrue(Act(buyer, payout.Command));
            Assert.IsFalse(Act(buyer, payout.Command));
            Assert.That(TradeSystem.GetDrams(seller), Is.EqualTo(4 + quote));
            Assert.IsEmpty(Rows(buyer, Book));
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

        [TestCase("untakeable")]
        [TestCase("too-large")]
        [TestCase("no-trade")]
        [TestCase("unfunded")]
        [TestCase("foreign-box")]
        public void RefusesUnavailableLots(string refusal)
        {
            switch (refusal)
            {
                case "untakeable": moss.GetPart<PhysicsPart>().Takeable = false; break;
                case "too-large": moss.GetPart<StackerPart>().StackCount = 4; break;
                case "no-trade": moss.SetTag("NoTrade"); break;
                case "unfunded": TradeSystem.SetDrams(buyer, 0); break;
                case "foreign-box": box.GetPart<InstallationMarkerPart>().Origin = "Generated"; break;
            }
            Assert.IsEmpty(Rows(buyer, Book));
            Assert.That(order.Escrow, Is.Zero);
            Assert.IsFalse(LocalPorterReservationPart.Blocks(moss));
        }

        private InventoryAction[] Rows(Entity target, string prefix) =>
            WorldInteractionSystem.GatherCellActions(target, zone.GetEntityCell(target), seller)
                .Where(row => row.Command?.StartsWith(prefix, StringComparison.Ordinal) == true).ToArray();
        private InventoryAction Row(Entity target, string prefix) => Rows(target, prefix).Single();
        private bool Act(Entity target, string command) =>
            InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(target, command), seller, zone).Success;
        private void WalkUntil(MerchantPickupPhase phase)
        {
            for (int step = 0; order.Phase != phase && step < 32; step++) AIBoredEvent.Check(worker);
            Assert.That(order.Phase, Is.EqualTo(phase));
        }
    }
}
