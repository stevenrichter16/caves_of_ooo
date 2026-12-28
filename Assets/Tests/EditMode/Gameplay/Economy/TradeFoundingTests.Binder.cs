using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        IEnumerable<Entity> Callers() => world.Parts.OfType<RoadVisitSchedulePart>().Select(s => s.Traveler);

        RoadTravelerPart Caller(string road) => world.Parts.OfType<RoadVisitSchedulePart>()
            .Single(s => s.ID == road).Traveler.GetPart<RoadTravelerPart>();

        int Departure(Entity resident) => world.Parts.OfType<RoadVisitSchedulePart>()
            .Single(s => s.Traveler == resident).NextTick;

        void LeaveVisitor(Zone away)
        {
            Assert.True(player.SpatialZone.TryTransferEntityTo(player, away, 2, 2));
            map.SetActiveZone(away);
            SettlementRuntime.ActiveZone = away;
        }

        static string DescribeVisit(Entity e)
        {
            var p = e.GetPart<RoadTravelerPart>();
            var at = e.SpatialZone?.GetEntityCell(e);
            var trip = e.GetPart<JourneyPart>();
            return $"{p.RoadID} {p.Started}/{p.Returned} {p.Result} bought {p.Bought} " +
                $"{e.SpatialZone?.ZoneID} ({at?.X},{at?.Y}) {trip?.Cursor} {trip?.LastStep.Outcome}";
        }

        [TestCase(64)]
        [TestCase(17)]
        public void AResidentCanBuyAPanelAndLeaveTheNextFreightWindowFree(int seed)
        {
            Open(seed, true, 50, true, renewable: true);
            var person = Caller(TradeFounding.FirstRoad);
            var worker = person.ParentEntity;
            int budget = TradeSystem.GetDrams(worker);
            var seller = person.Host;
            var offered = TradeSystem.GetTraderStock(seller).Where(i => i.BlueprintName == person.Goods).Select(i => i.ID).ToArray();
            Assert.IsNotEmpty(offered);
            clock.AdvanceClock(service.NextTick);
            Assert.AreEqual(VisitResult.Bought, person.Result, DescribeVisit(worker));
            Assert.AreEqual(1, person.Returned);
            var panel = worker.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == person.Goods);
            Assert.Contains(panel.ID, offered);
            Assert.False(TradeSystem.GetTraderStock(seller).Contains(panel));
            Assert.AreEqual(1, person.Bought);
            Assert.Greater(person.Spent, 0);
            Assert.AreEqual(budget - person.Spent, TradeSystem.GetDrams(worker));
            Assert.AreEqual(2, service.Departures, Report());
            Assert.AreEqual(person.Home, worker.SpatialZone.ZoneID);
            Assert.That(RoadReadout.Inspect(player, worker, Meet(worker)), Does.Contain("books"));
            TraderRestockSystem.RestockZone(worker.SpatialZone, clock.TickCount);
            Assert.AreEqual(budget - person.Spent, TradeSystem.GetDrams(worker));
        }

        [Test]
        public void AnOutingThatWouldOverrunThePublishedDepartureMustWait()
        {
            Open(64, true, 50, true, renewable: true);
            var binder = Caller(TradeFounding.FirstRoad);
            var resident = binder.ParentEntity;
            var appointment = world.Parts.OfType<RoadVisitSchedulePart>().Single(s => s.Traveler == resident);
            appointment.NextTick = 17500;
            clock.AdvanceClock(17501);
            Assert.AreEqual(0, binder.Started);
            Assert.False(WorkerCalendarPart.Booked(resident));
            Assert.False(resident.HasPart<JourneyPart>());
            Assert.AreEqual(17500 + appointment.Interval, appointment.NextTick);
            for (int i = 2; i <= 4; i++)
            {
                clock.AdvanceClock(service.NextTick - clock.TickCount);
                Assert.AreEqual(i, service.Departures, Report());
                Assert.AreEqual(0, binder.Started);
            }
        }

        [Test]
        public void ADelayedShopperMustLeaveTheDoorwayFreeForTheNextShift()
        {
            Open(64, true, 50, true, renewable: true);
            var binder = Caller(TradeFounding.FirstRoad);
            var visitor = binder.ParentEntity;
            // Arrange a late departure so the carrier is already back from
            // Gantry when the shopper tries to approach Sill's single counter.
            world.Parts.OfType<RoadVisitSchedulePart>().Single(s => s.Traveler == visitor).NextTick = 16950;
            clock.AdvanceClock(16951);
            Assert.AreEqual(1, binder.Started);
            int cash = TradeSystem.GetDrams(visitor);
            clock.AdvanceClock(21500 - clock.TickCount);
            Assert.AreEqual(VisitResult.TurnedBack, binder.Result, DescribeVisit(visitor));
            Assert.IsEmpty(visitor.GetPart<JourneyPart>().RequiredVisits);
            Assert.True(WorkerCalendarPart.Booked(visitor));
            TestContext.WriteLine(DescribeVisit(visitor) + "\n" + Report());
            Reload();
            binder = Caller(TradeFounding.FirstRoad);
            int opening = service.NextTick;
            clock.AdvanceClock(opening - clock.TickCount);
            Assert.AreEqual(2, service.Departures, Report());
            Assert.AreEqual(opening, service.LastTick);
            // The buyer has to walk home even though no purchase took place.
            Assert.AreEqual(1, binder.Returned, DescribeVisit(binder.ParentEntity));
            Assert.AreEqual(VisitResult.TurnedBack, binder.Result);
            Assert.AreEqual(-1, binder.LastVisit);
            Assert.False(binder.ParentEntity.GetPart<InventoryPart>().Objects.Any(i => i.BlueprintName == binder.Goods));
            Assert.AreEqual(0, binder.Bought);
            Assert.AreEqual(cash, TradeSystem.GetDrams(binder.ParentEntity));
            Assert.AreEqual(binder.Home, binder.ParentEntity.SpatialZone.ZoneID);
            Assert.False(WorkerCalendarPart.Booked(binder.ParentEntity));
        }

        [Test]
        public void SellToABinderOnTheRoadWithoutSellingThePanelTwice()
        {
            Open(64, true, 50, true, renewable: true);
            var errand = Caller(TradeFounding.FirstRoad);
            var traveler = errand.ParentEntity;
            var away = player.SpatialZone;
            var shelf = traveler.GetPart<InventoryPart>();
            clock.AdvanceClock(Departure(traveler));
            for (int i = 0; i < 35 && traveler.SpatialZone.ZoneID == errand.Home; i++) clock.AdvanceClock(50);
            Assert.AreNotEqual(errand.Home, traveler.SpatialZone.ZoneID, DescribeVisit(traveler));
            Assert.AreNotEqual(errand.Destination, traveler.SpatialZone.ZoneID, DescribeVisit(traveler));
            var at = Meet(traveler);
            Assert.That(RoadReadout.Inspect(player, traveler, at), Does.Contain("Sill").And.Contain("new, unused timber wall panel"));
            var panel = scope.Factory.CreateEntity(errand.Goods);
            var spare = scope.Factory.CreateEntity(errand.Goods);
            var torch = scope.Factory.CreateEntity("Torch");
            var bag = player.GetPart<InventoryPart>();
            Assert.True(bag.AddObject(torch));
            Assert.False(ConversationManager.CanTrade(traveler, player));
            Assert.False(TradeSystem.SellToTrader(player, traveler, torch));
            var damaged = scope.Factory.CreateEntity(errand.Goods);
            damaged.GetPart<DestructiblePart>().HP--;
            Assert.True(bag.AddObject(damaged));
            Assert.False(ConversationManager.CanTrade(traveler, player));
            Assert.False(TradeSystem.SellToTrader(player, traveler, damaged));
            var used = scope.Factory.CreateEntity(errand.Goods);
            used.GetPart<PackableFixturePart>().PlacementSerial = 1;
            Assert.True(bag.AddObject(used));
            Assert.False(ConversationManager.CanTrade(traveler, player));
            Assert.False(TradeSystem.SellToTrader(player, traveler, used));
            Assert.True(bag.AddObject(panel));
            Assert.True(bag.AddObject(spare));
            int purse = TradeSystem.GetDrams(traveler), mine = TradeSystem.GetDrams(player);
            Assert.True(ConversationManager.CanTrade(traveler, player));
            var ask = new BarterDeal(player, traveler);
            Assert.True(ask.SetGive(panel, 1) && ask.SetGive(spare, 1));
            Assert.AreEqual("single_purchase", ask.Refusal());
            Assert.False(Barter.TryDeal(ask, out var why));
            Assert.That(why, Does.Contain("one"));
            Assert.AreEqual(purse, TradeSystem.GetDrams(traveler));
            Assert.AreEqual(mine, TradeSystem.GetDrams(player));
            Assert.True(ask.SetGive(spare, 0) && ask.SetGive(panel, 0));
            Assert.True(TradeSystem.SellToTrader(player, traveler, panel, out var refusal), refusal);
            int left = TradeSystem.GetDrams(traveler);
            Assert.Less(left, purse);
            Assert.AreEqual(mine + purse - left, TradeSystem.GetDrams(player));
            Assert.Contains(panel, shelf.Objects.ToList());
            Assert.That(RoadReadout.Inspect(player, traveler, at), Does.Contain("timber wall panel on the way"));
            Assert.False(ConversationManager.CanTrade(traveler, player));
            Assert.False(TradeSystem.SellToTrader(player, traveler, spare));
            Assert.False(TradeSystem.GetTraderStock(traveler).Contains(panel));
            Assert.False(TradeSystem.BuyFromTrader(player, traveler, panel));
            LeaveVisitor(away);
            string name = traveler.ID;
            int cursor = traveler.GetPart<JourneyPart>().Cursor;
            Reload();
            errand = Caller(TradeFounding.FirstRoad);
            traveler = errand.ParentEntity;
            Assert.AreEqual(name, traveler.ID);
            Assert.AreEqual(cursor, traveler.GetPart<JourneyPart>().Cursor);
            Assert.AreSame(service.Home, errand.Host);
            clock.AdvanceClock(24000 - clock.TickCount);
            Assert.AreEqual(VisitResult.Supplied, errand.Result, DescribeVisit(traveler));
            Assert.AreEqual(1, errand.Returned);
            Assert.AreEqual(0, errand.Spent);
            Assert.AreEqual(left, TradeSystem.GetDrams(traveler));
            Assert.AreEqual(panel.ID, traveler.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == errand.Goods).ID);
            clock.AdvanceClock(16000);
            Assert.AreEqual(1, errand.Started);
            Assert.AreEqual(1, Callers().Distinct().Count());
        }

    }
}
