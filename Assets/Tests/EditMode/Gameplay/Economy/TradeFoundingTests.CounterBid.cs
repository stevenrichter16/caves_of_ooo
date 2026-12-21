using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        CounterBidPart SaltBid => Intake.Counter.GetPart<CounterBidPart>();
        TradeServicePart SaltLine => world.Parts.OfType<TradeServicePart>().Single(s => s.ServiceID == TradeFounding.IntakeRoad);
        Entity SpareMerchant => Intake.Counter.SpatialZone.GetReadOnlyEntities().Single(e => e.BlueprintName == "Merchant");

        Entity GiveMeasure(Entity owner)
        {
            var unit = scope.Factory.CreateEntity("PaleSalt");
            Assert.True(owner.GetPart<InventoryPart>().AddRetrievedObject(unit));
            return unit;
        }

        string BidCommand() => InventorySystem.GetActions(player, Intake.Counter)
            .FirstOrDefault(a => a.Command.StartsWith("CounterBid|"))?.Command;
        bool DeliverMeasure(string command) => InventorySystem.ExecuteCommand(
            new PerformInventoryActionCommand(Intake.Counter, command), player, Intake.Counter.SpatialZone).Success;

        void StopUpstream()
        {
            Open(64, true, 50, true, renewable: true);
            Assert.True(TradeOperations.SetEnabled(world, TradeFounding.SaltRoad, false));
            Assert.False(SaltBid.Quote(out _));
        }

        void MissSalt()
        {
            clock.AdvanceClock(SaltLine.NextTick - clock.TickCount);
            Assert.AreEqual(ServiceHold.NoSurplus, SaltLine.Hold, Report());
            Assert.True(SaltBid.Quote(out var bid), Report());
            Assert.AreEqual(14, bid.Price);
            Assert.Zero(IntakeHerd.Culled);
        }

        [Test]
        public void IntakeBidWorkerAndRackPointToTheBuyerOnlyWhileTheBusinessCanPay()
        {
            StopUpstream();
            string Note(Entity subject) => subject.GetPart<CounterBidNoticePart>()
                .DescribeState(new DescribeContext { Owner = subject });
            Assert.IsNull(Note(Intake.Customer));
            clock.AdvanceClock(SaltLine.NextTick - clock.TickCount - 1);
            Assert.IsNull(Note(Intake.Rack));
            clock.AdvanceClock(1);
            Reload();
            StringAssert.Contains(Intake.Counter.GetDisplayName(), Note(Intake.Customer));
            StringAssert.Contains("14 drams", Note(Intake.Rack));
            IntakeShift.Crop.Closed = true;
            Assert.IsNull(Note(Intake.Customer));
            IntakeShift.Crop.Closed = false;
            var schedule = world.GetPart<JourneySchedulePart>();
            schedule.StopNewDepartures = true;
            Assert.IsNull(Note(Intake.Rack));
            schedule.StopNewDepartures = false;
            var unit = GiveMeasure(player);
            unit.GetPart<StackerPart>().StackCount = 3;
            Meet(Intake.Counter);
            Assert.True(DeliverMeasure(BidCommand()));
            Assert.AreEqual(2, BarterDeal.Units(unit));
            Assert.AreNotEqual(unit.ID, IntakeSalt.LotID);
            Assert.IsNull(Note(Intake.Customer));
            Assert.IsNull(Note(Intake.Rack));
        }

        [Test]
        public void IntakeBidMerchantNeverSuppliesReservedOrReplacedStock()
        {
            StopUpstream();
            var seller = SpareMerchant;
            int cash = TradeSystem.GetDrams(seller);
            var unit = GiveMeasure(seller);
            var held = new CommercialLotPart { OrderID = "prior" };
            unit.AddPart(held);
            MissSalt();
            Assert.False(seller.HasPart<JourneyPart>());
            unit.RemovePart(held);
            MissSalt();
            Assert.True(seller.HasPart<SupplyVisitPart>());
            Assert.True(seller.GetPart<InventoryPart>().RemoveObject(unit));
            var replacement = GiveMeasure(seller);
            clock.AdvanceClock(1000);
            Assert.False(seller.HasPart<JourneyPart>());
            Assert.False(WorkerCalendarPart.Booked(seller));
            Assert.AreSame(seller, replacement.GetPart<PhysicsPart>().InInventory);
            Assert.IsNull(IntakeSalt);
            Assert.Zero(SaltBid.Purchases);
            Assert.AreEqual(cash, TradeSystem.GetDrams(seller));
        }

        [Test]
        public void IntakeBidPlayerHandsOverOneProtectedLotAcrossContinue()
        {
            StopUpstream();
            var total = Money();
            MissSalt();
            Meet(Intake.Counter);
            Assert.IsNull(BidCommand());
            StringAssert.Contains("14 drams", SaltBid.DescribeState(new DescribeContext { Owner = Intake.Counter }));
            var unit = GiveMeasure(player);
            var spare = GiveMeasure(player);
            int purse = TradeSystem.GetDrams(player), till = TradeSystem.GetDrams(Intake.Counter);
            string cmd = BidCommand();
            Assert.NotNull(cmd);
            Assert.True(DeliverMeasure(cmd));
            Assert.False(DeliverMeasure(cmd));
            Assert.IsNull(BidCommand());
            Assert.AreEqual(unit.ID, IntakeSalt.LotID);
            Assert.AreSame(player, IntakeSalt.Seller);
            Assert.IsNotInstanceOf<CommercialOrderPart>(IntakeSalt);
            Assert.AreEqual(14, IntakeSalt.Price);
            Assert.AreEqual(till - 14, TradeSystem.GetDrams(Intake.Counter));
            Assert.AreEqual(purse + 14, TradeSystem.GetDrams(player));
            Assert.AreSame(player, spare.GetPart<PhysicsPart>().InInventory);
            Assert.False(TradeSystem.CanBeTraded(unit, player, Intake.Counter, "Buy"));
            Assert.Zero(IntakeHerd.Culled);
            Assert.Zero(SaltLine.Departures);
            Reload();
            Assert.AreSame(player, IntakeSalt.Seller);
            Assert.AreEqual(unit.ID, IntakeSalt.Cargo.ID);
            Assert.False(SaltBid.Quote(out _));
            clock.AdvanceClock(2 * RenewalDay - clock.TickCount);
            Assert.AreEqual(1, IntakeHerd.Culled);
            Assert.AreEqual(1, Intake.Batches);
            Assert.AreEqual(unit.ID, IntakeSale.LastInput);
            Assert.IsNull(IntakeSalt);
            Assert.False(SaltBid.Quote(out _));
            Assert.AreEqual(total, Money());
            Assert.True(TradeOperations.SetEnabled(world, TradeFounding.SaltRoad, true));
            clock.AdvanceClock(20 * RenewalDay);
            TestContext.WriteLine(Report());
            Assert.AreEqual(11, Intake.Batches, Report());
            Assert.AreEqual(10, SaltLine.Departures);
            Assert.AreEqual(1, SaltBid.Purchases);
            Assert.AreEqual(total, Money());
        }

        [Test]
        public void IntakeBidMerchantResellsARealRetailPurchaseWhenPlayerLeavesTown()
        {
            StopUpstream();
            var total = Money();
            var away = player.SpatialZone;
            var merchant = SpareMerchant;
            var unit = GiveMeasure(player);
            int before = TradeSystem.GetDrams(merchant), wallet = TradeSystem.GetDrams(player);
            Meet(merchant);
            Assert.True(TradeSystem.SellToTrader(player, merchant, unit, out var reason), reason);
            int ordinary = TradeSystem.GetDrams(player) - wallet;
            Assert.That(ordinary, Is.InRange(1, 13));
            Assert.AreSame(merchant, unit.GetPart<PhysicsPart>().InInventory);
            Assert.True(merchant.SpatialZone.TryTransferEntityTo(player, away, 2, 2));
            map.SetActiveZone(away);
            SettlementRuntime.ActiveZone = away;
            MissSalt();
            clock.AdvanceClock(2 * RenewalDay - clock.TickCount);
            Assert.AreEqual(unit.ID, IntakeSale.LastInput);
            Assert.AreEqual(1, Intake.Batches);
            Assert.AreEqual(before - ordinary + 14, TradeSystem.GetDrams(merchant));
            Assert.AreEqual(wallet + ordinary, TradeSystem.GetDrams(player));
            Assert.AreEqual(total, Money());
        }

        [Test]
        public void IntakeBidMerchantWalksOwnSurplusAcrossContinue()
        {
            StopUpstream();
            var merchant = SpareMerchant;
            var start = CargoRoutePlanner.Point(merchant.SpatialZone.GetEntityCell(merchant));
            Assert.False(CommercialExchange.Beside(merchant, Intake.Counter));
            var total = Money();
            int purse = TradeSystem.GetDrams(merchant);
            var unit = GiveMeasure(merchant);
            MissSalt();
            Assert.True(merchant.HasPart<SupplyVisitPart>());
            Assert.IsNull(IntakeSalt);
            Assert.AreSame(merchant, unit.GetPart<PhysicsPart>().InInventory);
            Reload();
            merchant = SpareMerchant;
            for (int i = 0; i < 100 && IntakeSalt == null; i++) clock.AdvanceClock(10);
            Assert.NotNull(IntakeSalt, Report());
            Assert.True(CommercialExchange.Beside(merchant, Intake.Counter));
            Assert.AreSame(merchant, IntakeSalt.Seller);
            Assert.AreEqual(unit.ID, IntakeSalt.LotID);
            Assert.AreEqual(purse + 14, TradeSystem.GetDrams(merchant));
            clock.AdvanceClock(2 * RenewalDay - clock.TickCount);
            Assert.AreEqual(start, CargoRoutePlanner.Point(merchant.SpatialZone.GetEntityCell(merchant)));
            Assert.False(merchant.HasPart<SupplyVisitPart>());
            Assert.False(WorkerCalendarPart.Booked(merchant));
            Assert.AreEqual(unit.ID, IntakeSale.LastInput);
            Assert.AreEqual(1, Intake.Batches);
            Assert.AreEqual(total, Money());
        }

        [Test]
        public void IntakeBidStaleOrReservedOffersLeaveBothPursesAlone()
        {
            StopUpstream();
            MissSalt();
            Reload();
            Meet(Intake.Counter);
            var unit = GiveMeasure(player);
            var total = Money();
            int wallet = TradeSystem.GetDrams(player), till = TradeSystem.GetDrams(Intake.Counter);
            var command = BidCommand();
            Assert.NotNull(command);
            unit.SetTag("Quest");
            Assert.False(DeliverMeasure(command));
            Assert.IsNull(BidCommand());
            unit.Tags.Remove("Quest");
            command = BidCommand();
            var reservation = new CommercialLotPart { OrderID = "other" };
            unit.AddPart(reservation);
            Assert.False(DeliverMeasure(command));
            Assert.IsNull(BidCommand());
            unit.RemovePart(reservation);
            command = BidCommand();
            TradeSystem.SetDrams(Intake.Counter, 14);
            Assert.False(DeliverMeasure(command));
            Assert.IsNull(BidCommand(), "The shop must still be able to purchase the batch.");
            TradeSystem.SetDrams(Intake.Counter, till);
            command = BidCommand();
            var policy = ShopSupplyPart.Find(Intake.Counter, Intake.Purpose);
            policy.LandedLimit--;
            Assert.False(DeliverMeasure(command));
            Assert.True(SaltBid.Quote(out var changed));
            Assert.AreEqual(13, changed.Price);
            policy.LandedLimit++;
            command = BidCommand();
            Assert.True(TradeOperations.SetEnabled(world, TradeFounding.SaltRoad, true));
            clock.AdvanceClock(SaltLine.NextTick - clock.TickCount);
            Assert.AreEqual(ServiceHold.None, SaltLine.Hold);
            Assert.AreEqual(1, CommercialNeed.Inbound(Intake.Counter, Intake.Purpose));
            Assert.False(DeliverMeasure(command));
            Assert.IsNull(BidCommand());
            Assert.AreEqual(wallet, TradeSystem.GetDrams(player));
            Assert.AreSame(player, unit.GetPart<PhysicsPart>().InInventory);
            Assert.Zero(SaltBid.Purchases);
            clock.AdvanceClock(4 * RenewalDay - clock.TickCount);
            Assert.AreEqual(1, Intake.Batches);
            Assert.AreEqual(total, Money());
        }

        [Test]
        public void IntakeBidLostRackDuringSettlementRollsBackTheUnitAndPayment()
        {
            StopUpstream();
            MissSalt();
            Meet(Intake.Counter);
            var zone = Intake.Counter.SpatialZone;
            var rack = Intake.Rack;
            var at = zone.GetEntityCell(rack);
            var unit = GiveMeasure(player);
            int wallet = TradeSystem.GetDrams(player), till = TradeSystem.GetDrams(Intake.Counter);
            Assert.True(SaltBid.Quote(out var bid));
            bool staged = false;
            Assert.False(BusinessAction.Try(tx =>
            {
                staged = SaltBid.Buy(bid, player, unit, tx);
                Assert.True(zone.RemoveEntity(rack));
                return staged;
            }));
            Assert.True(staged);
            Assert.AreSame(player, unit.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(till, TradeSystem.GetDrams(Intake.Counter));
            Assert.AreEqual(wallet, TradeSystem.GetDrams(player));
            Assert.Zero(SaltBid.Purchases);
            Assert.IsNull(IntakeSalt);
            Assert.IsNull(BidCommand());
            Assert.True(zone.AddEntity(rack, at.X, at.Y));
            Assert.True(DeliverMeasure(BidCommand()));
        }

        [Test]
        public void IntakeBidFirstSellerWinsAndMustLeaveTheKeepersExitClear()
        {
            StopUpstream();
            var merchant = SpareMerchant;
            var unsold = GiveMeasure(merchant);
            int before = TradeSystem.GetDrams(merchant);
            var mine = GiveMeasure(player);
            var total = Money();
            MissSalt();
            var trip = merchant.GetPart<JourneyPart>();
            Assert.NotNull(trip);
            var rack = merchant.SpatialZone.GetEntityCell(Intake.Rack);
            var exit = new TravelPoint(merchant.SpatialZone.ZoneID, rack.X, rack.Y + 1);
            Assert.False(trip.Steps.Contains(exit));
            Meet(Intake.Counter, exit);
            Assert.True(DeliverMeasure(BidCommand()));
            clock.AdvanceClock(2 * RenewalDay - clock.TickCount);
            Assert.False(merchant.HasPart<JourneyPart>());
            Assert.False(WorkerCalendarPart.Booked(merchant));
            Assert.AreSame(merchant, unsold.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(before, TradeSystem.GetDrams(merchant));
            Assert.Zero(IntakeHerd.Culled);
            Assert.AreEqual(mine.ID, IntakeSalt.LotID);
            Assert.True(player.SpatialZone.TryTransferEntityTo(player, map.GetZone("Overworld.10.10.1"), 2, 2));
            clock.AdvanceClock(RenewalDay);
            Assert.AreEqual(mine.ID, IntakeSale.LastInput);
            Assert.AreEqual(14, SaltBid.Spent);
            Assert.AreEqual(total, Money());
        }

        [Test]
        public void IntakeBidMissingAcceptedSaltOrBusyOutputNeverCreatesASecondOrder()
        {
            Open(64, true, 50, true, renewable: true);
            clock.AdvanceClock(SaltLine.NextTick);
            Assert.False(SaltBid.Quote(out _));
            clock.AdvanceClock(IntakeShift.NextTick - clock.TickCount - 1);
            var salt = IntakeSalt;
            Assert.IsInstanceOf<CommercialOrderPart>(salt);
            var pack = Intake.Counter.GetPart<InventoryPart>();
            Assert.True(pack.RemoveObject(salt.Cargo));
            Assert.True(TradeOperations.SetEnabled(world, TradeFounding.IntakeRoad, false));
            clock.AdvanceClock(2 * RenewalDay);
            Assert.Zero(IntakeHerd.Culled);
            Assert.False(SaltBid.Quote(out _));
            Assert.True(pack.AddRetrievedObject(salt.Cargo));
            clock.AdvanceClock(2 * RenewalDay);
            Assert.AreEqual(1, Intake.Batches);
            Assert.True(IntakeSale.Full);
            Assert.AreEqual(salt.LotID, IntakeSale.LastInput);
            Assert.False(SaltBid.Quote(out _));
            Assert.True(TradeOperations.SetEnabled(world, TradeFounding.IntakeRoad, true));
            clock.AdvanceClock(6 * RenewalDay);
            Assert.Greater(Intake.Batches, 1);
            Assert.Zero(SaltBid.Spent);
        }

        [Test]
        public void IntakeBidWaitsForTheFinalOutletAndRecoversTheRegularCadence()
        {
            StopUpstream();
            var total = Money();
            var merchant = SpareMerchant;
            int cash = TradeSystem.GetDrams(merchant);
            for (int i = 1; i <= 2; i++)
            {
                var piece = GiveMeasure(merchant);
                clock.AdvanceClock(SaltLine.NextTick - clock.TickCount + 1000);
                Assert.AreEqual(piece.ID, IntakeSalt?.LotID, Report());
                clock.AdvanceClock(Intake.NextTick - clock.TickCount);
                Assert.AreEqual(i, Intake.Batches);
                Assert.AreEqual(piece.ID, IntakeSale.LastInput);
                Assert.False(SaltBid.Quote(out _));
                Assert.AreEqual(i * 14, SaltBid.Spent);
                Assert.AreEqual(cash + i * 14, TradeSystem.GetDrams(merchant));
                Assert.AreEqual(1, Intake.Counter.Parts.OfType<PurchaseReceiptPart>()
                    .Count(o => o.Purpose == Intake.Purpose && o is not CommercialOrderPart));
                Assert.AreEqual(total, Money());
                clock.AdvanceClock(SaltLine.NextTick - clock.TickCount + 4000);
                Assert.Zero(SaltLine.Departures);
            }

            // Tally passes the second serving to Sill. The curer has spent
            // their last earnings on the first one. A free shelf at Tally
            // alone would allow more purchases than this chain can absorb.
            var waiting = IntakeSale.Lot.ID;
            var spare = GiveMeasure(merchant);
            clock.AdvanceClock(2 * RenewalDay);
            var supper = world.Parts.OfType<LocalPurchasePart>().Single(p => p.Purpose == "market.supper");
            Assert.Zero(TradeSystem.GetDrams(supper.Client));
            Assert.AreEqual(waiting, ForwardStockPart.Unused(supper.Counter, supper.Purpose).LotID);
            Assert.IsNull(ForwardStockPart.Unused(SaltLine.Home, Intake.Sale));
            Assert.False(IntakeSale.Full);
            Assert.False(SaltBid.Quote(out _));
            Assert.AreEqual(2, IntakeHerd.Culled);
            Assert.AreSame(merchant, spare.GetPart<PhysicsPart>().InInventory);
            Reload();
            clock.AdvanceClock(18 * RenewalDay - clock.TickCount);
            Assert.True(TradeOperations.SetEnabled(world, TradeFounding.SaltRoad, true));
            clock.AdvanceClock(24 * RenewalDay);
            Assert.AreEqual(2, SaltBid.Purchases);
            Assert.AreEqual(28, SaltBid.Spent);
            Assert.AreEqual(12, SaltLine.Departures, Report());
            Assert.AreEqual(14, Intake.Batches);
            Assert.AreEqual(total, Money());
        }
    }
}
