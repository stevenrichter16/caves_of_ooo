using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        [Test] public void WardensPersonalMemoryHasOneEntryPerCommittedStopAcrossRepeatedTrips()
        {
            Open(64);
            var worker = service.Worker;
            Assert.AreEqual(service.Home.ID, worker.GetPart<TravelMemoryPart>().Events.Single().PersonID);
            clock.AdvanceClock(WorldClock.DayLengthTicks);
            var before = worker.GetPart<TravelMemoryPart>().Events;
            Assert.AreEqual(3, before.Count);
            Assert.AreEqual(service.Away.ID, before[1].PersonID);
            Assert.AreEqual(service.Away.SpatialZone.ZoneID, before[1].At.ZoneID);
            Reload();
            Assert.AreEqual(worker.ID, service.Worker.ID);
            var remembered = service.Worker.GetPart<TravelMemoryPart>();
            Assert.AreEqual(before[1].Tick, remembered.Latest(TravelAct.Counter, service.Away.ID).Tick);
            clock.AdvanceClock(2 * WorldClock.DayLengthTicks);
            Assert.AreEqual(6, remembered.Events.Select(e => e.EvidenceID).Distinct().Count());
            Assert.Greater(remembered.Latest(TravelAct.Counter, service.Away.ID).Tick, before[1].Tick);
        }

        [TestCase(64)]
        [TestCase(2026)]
        [TestCase(938721)]
        public void WardensBindOneOpeningToAnActualApproachAndLeaveTheRoadOpen(int seed)
        {
            Open(seed);
            var shop = service.Home;
            int budget = WorkEscrowPart.Spendable(shop);
            Assert.True(TradeFounding.StartWatch(map, clock, world));
            Assert.False(TradeFounding.StartWatch(map, clock, world));
            var review = world.GetPart<WatchCommissionPart>();
            Assert.AreEqual(WatchDecision.Booked, review.Decision);
            Assert.AreEqual(1, review.Bookings);
            Assert.AreEqual(budget - 2, WorkEscrowPart.Spendable(shop));
            var opening = shop.GetPart<GuardContractPart>().Scheduled(60);
            var worker = opening.Funding.Worker;
            Assert.AreNotSame(service.Worker, worker);
            var section = shop.GetPart<WatchSectionPart>();
            Assert.True(world.GetPart<EstablishedRoadPart>().TryGet(section.RoadID, out var road));
            var site = shop.GetPart<WatchDeskPart>().Area;
            var at = site.Visit(shop.SpatialZone, 0);
            var near = road.Outward[section.Occurrence];
            Assert.AreEqual(1, System.Math.Abs(at.X - near.X) + System.Math.Abs(at.Y - near.Y));
            Assert.False(road.Outward.Any(step => step.ZoneID == site.ZoneID && site.Contains(shop.SpatialZone.GetCell(step.X, step.Y))));
            Assert.AreEqual(1, worker.GetPart<InventoryPart>().GetAllEquipped().Count);
            Assert.AreEqual(0, TradeSystem.GetDrams(worker));
            clock.AdvanceClock(100);
            Assert.True(opening.Serving);
            Assert.AreSame(at, shop.SpatialZone.GetEntityCell(worker));
            Reload();
            var saved = world.GetPart<WatchCommissionPart>();
            Assert.AreEqual(1, saved.Bookings);
            opening = saved.Desk.GetPart<GuardContractPart>().Scheduled(60);
            Assert.AreSame(saved.Roster.Single(), opening.Funding.Worker);
            clock.AdvanceClock(3100);
            Assert.True(opening.Journey.Returned);
            Assert.AreEqual(WorldClock.BandLengthTicks, opening.ServiceTicks);
            Assert.AreEqual(2, TradeSystem.GetDrams(opening.Funding.Worker));
            Assert.AreEqual(2, opening.Funding.Source.Cost);
            Assert.AreEqual(1, service.Departures);
            Assert.False(TradeFounding.StartWatch(map, clock, world));
            Meet(saved.Desk);
            TradeSystem.SetDrams(player, 8);
            var actions = InventorySystem.GetActions(player, saved.Desk);
            Assert.True(actions.Any(a => a.Command.StartsWith("RoadWatch|") && a.Display.StartsWith("Hire")));
            Assert.True(actions.Any(a => a.Command.StartsWith("RoadWatch|") && a.Display.StartsWith("Join")));
            Assert.True(actions.Any(a => a.Command.StartsWith("RoadWatch|") && a.Display.Contains("daily")));
            Assert.False(player.HasPart<WatchRenewalPart>());
        }

        [TestCase(10, TradeFounding.Sill, "Provisioner")]
        [TestCase(20, TradeFounding.Quillhold, "Scribe")]
        public void WardensCannotOverrideARejectedRoad(int seed, string address, string role)
        {
            Open(seed, requireService: false, beforeFounding: () =>
            {
                // Natural hazard placement can differ between the Unity and
                // isolated runtimes. Force the refusal at a real counter.
                var zone = map.GetZone(address);
                var counters = zone.GetEntitiesWithTag("Creature").Where(e => e.BlueprintName == role).ToList();
                Assert.IsNotEmpty(counters);
                foreach (var counter in counters)
                foreach (var p in TradePosts.Stances(counter))
                    Assert.True(zone.AddEntity(scope.Factory.CreateEntity("Wall"), p.X, p.Y));
            });
            Assert.IsNull(service);
            Assert.AreEqual("NoWalk", world.GetProperty("RoadHold:" + TradeFounding.FirstRoad));
            Assert.False(TradeFounding.StartWatch(map, clock, world));
            Assert.False(world.HasPart<WatchCommissionPart>());
            Assert.False(map.CachedZones.Values.Any(zone => zone.GetReadOnlyEntitiesWithPart<WatchDeskPart>().Count != 0));
        }

        [Test]
        public void WardensDoNotBackfillAnExistingSave()
        {
            Open(64);
            clock.AdvanceClock(1);
            Reload();
            Assert.False(TradeFounding.StartWatch(map, clock, world));
            Assert.False(world.HasPart<WatchCommissionPart>());
            Assert.False(service.Home.HasPart<WatchDeskPart>());
        }

        [Test]
        public void WardensPublishOneWatchAcrossTwoServicePlansButDoNotGrantPassage()
        {
            Open(64);
            Assert.True(TradeFounding.StartWatch(map, clock, world));
            var shop = service.Home;
            var review = world.GetPart<WatchCommissionPart>();
            var first = shop.GetPart<GuardContractPart>().Scheduled(60);
            Assert.True(world.GetPart<EstablishedRoadPart>().TryGet(service.RoadID, out var road));
            var notice = service.PlanWatch(road.Outward, 0, out int arrival);
            Assert.NotNull(notice);
            Assert.AreEqual(first.ID, notice.Assignment);
            Assert.AreEqual(first.ID, service.PostedWatch);
            Assert.AreEqual(arrival, service.ExpectedWatchAt);
            Assert.True(first.Window.Includes(arrival));
            Assert.False(first.Serving);
            var fixture = new TradeServicePart { Home = shop, ServiceID = "second",
                Worker = scope.Factory.CreateEntity("GleanersPorter"), RoadID = "second-route" };
            Assert.AreSame(notice, fixture.PlanWatch(road.Outward, 10, out int second));
            Assert.AreEqual(arrival + 10, second);
            Assert.IsNull(fixture.PlanWatch(road.Outward, 3060, out _));
            Assert.IsNull(fixture.PlanWatch(road.Outward.Take(2).ToArray(), 0, out _));
            Assert.False(notice.Current(shop, WorldClock.DayLengthTicks));
            Assert.AreEqual(1, review.Bookings);
            clock.AdvanceClock(100);
            Assert.True(first.Serving);
            var section = shop.GetPart<WatchSectionPart>();
            section.Revision++;
            Assert.IsNull(fixture.PlanWatch(road.Outward, 100, out _));
            Assert.True(first.Serving);
            Assert.AreNotEqual(section.Revision, first.Funding.Worker.GetPart<GuardDutyPart>().Area.Revision);
            shop.RemovePart(section);
            Assert.IsNull(service.PlanWatch(road.Outward, 100, out _));
            service.Paused = fixture.Paused = true;
            clock.AdvanceClock(3100);
            Assert.AreEqual(1, review.Bookings);
            Assert.AreEqual(2, first.Funding.Earned);
            Assert.True(first.Journey.Returned);
        }
    }
}
