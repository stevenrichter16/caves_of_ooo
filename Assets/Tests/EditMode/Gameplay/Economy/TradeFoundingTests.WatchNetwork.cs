using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        [TestCase("direct")]
        [TestCase("continue")]
        [TestCase("cofund")]
        [TestCase("displaced")]
        public void WatchNetworkFutureHireDuringApproachStartsFromTheAgreedReturn(string mode)
        {
            bool reload = mode != "direct";
            Open(64, networkRounds: 50, watches: true);
            TradeSystem.SetDrams(player, 8);
            clock.AdvanceClock(10);
            if (reload) Reload();
            var desk = Line(TradeFounding.FirstRoad).Home;
            var board = desk.GetPart<GuardContractPart>();
            var guard = board.Scheduled(60).Funding.Worker;
            var away = player.SpatialZone;
            Meet(desk);
            clock.EnterActiveZone(guard, desk.SpatialZone);
            clock.AdvanceClock(10);
            Assert.AreEqual(20, clock.TickCount);
            Assert.AreSame(board.Area.Visit(desk.SpatialZone, 0), desk.SpatialZone.GetEntityCell(guard));
            var offers = InventorySystem.GetActions(player, desk);
            bool join = mode == "cofund";
            var hire = offers.Single(a => a.Command.StartsWith("RoadWatch|")
                && a.Display.StartsWith(join ? "Join" : "Hire") && a.Display.Contains("once"));
            StringAssert.Contains(join ? "1 dram now" : "2 drams now", hire.Display);
            Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(desk, hire.Command),
                player, desk.SpatialZone).Success);
            Assert.True(MessageLog.GetAllEntries().Any(entry => entry.Text.Contains(join
                ? "You commit 1 dram to the watch" : "You commit 2 drams to the watch")));
            Assert.AreEqual(join ? 7 : 6, TradeSystem.GetDrams(player));
            clock.AdvanceClock(10);
            clock.LeaveActiveZone(guard);
            Assert.True(desk.SpatialZone.TryTransferEntityTo(player, away, 2, 2));
            map.SetActiveZone(away);
            SettlementRuntime.ActiveZone = away;
            if (reload) Reload();
            Assert.AreEqual(30, clock.TickCount);
            desk = Line(TradeFounding.FirstRoad).Home;
            board = desk.GetPart<GuardContractPart>();
            var opening = board.Scheduled(60);
            var second = board.Scheduled(12060);
            guard = opening.Funding.Worker;
            Assert.AreSame(guard, second.Funding.Worker);
            Assert.AreEqual(opening.Journey.Path.Last(), second.Journey.Path.First());
            Assert.AreNotEqual(second.Journey.Path.First(), second.Journey.Path[second.Journey.Checkpoint]);
            if (mode == "displaced")
            {
                clock.AdvanceClock(3200 - clock.TickCount);
                var exit = board.Area.Exit(desk.SpatialZone);
                Assert.True(MovementSystem.ForceMoveTo(guard, desk.SpatialZone, exit.X, exit.Y));
                clock.AdvanceClock(15400 - clock.TickCount);
                Assert.AreSame(exit, desk.SpatialZone.GetEntityCell(guard));
                Assert.False(second.Journey.Departed);
                Assert.AreEqual(-1, second.CheckedInAt);
                Assert.AreEqual(0, second.ServiceTicks);
                Assert.AreEqual(8, TradeSystem.GetDrams(player));
                Assert.AreEqual(2, TradeSystem.GetDrams(guard));
                Assert.False(WorkerCalendarPart.Booked(guard));
                return;
            }
            clock.AdvanceClock(15400 - clock.TickCount);
            Assert.AreEqual(3000, opening.ServiceTicks);
            Assert.True(opening.Journey.Returned);
            Assert.AreEqual(12060, second.CheckedInAt);
            Assert.AreEqual(3000, second.ServiceTicks);
            Assert.True(second.Journey.Returned);
            Assert.AreEqual(2, second.Funding.Earned);
            Assert.AreEqual(4, TradeSystem.GetDrams(guard));
            Assert.AreEqual(join ? 7 : 6, TradeSystem.GetDrams(player));
            clock.AdvanceClock(27400 - clock.TickCount);
            var third = board.Scheduled(24060);
            Assert.AreSame(guard, third.Funding.Worker);
            Assert.AreEqual(3000, third.ServiceTicks);
            Assert.True(third.Journey.Returned);
            Assert.AreEqual(6, TradeSystem.GetDrams(guard));
            Assert.False(WorkerCalendarPart.Booked(guard));
        }

        [Test] public void WatchNetworkOneNoticeMatchesOnlyReachableAppointments()
        {
            Open(64, networkRounds: 4, watches: true);
            var review = world.GetPart<WatchCommissionPart>();
            var section = review.Desk.GetPart<WatchSectionPart>();
            var roads = world.GetPart<EstablishedRoadPart>();
            Assert.True(roads.TryGet(TradeFounding.FirstRoad, out var mail));
            Assert.True(roads.TryGet(TradeFounding.OilRoad, out var oil));
            Assert.True(roads.TryGet(TradeFounding.SpikeRoad, out var spikes));
            var point = mail.Outward[section.Occurrence];
            var notice = service.PlanWatch(mail.Outward, 60, out _);
            Assert.NotNull(notice);
            Assert.False(spikes.Outward.Contains(point));
            Assert.IsNull(Line(TradeFounding.SpikeRoad).PlanWatch(spikes.Outward, 60, out _));
            // Test a hypothetical departure during the opening hour as well
            // as the real, staggered oil service. A shared tile alone is insufficient.
            var second = Line(TradeFounding.OilRoad);
            var candidate = second.PlanWatch(oil.Outward, 60, out int expected);
            bool shared = oil.Outward.Contains(point);
            TestContext.WriteLine($"watch {point} at {section.Occurrence}, shared with oil {shared}, actual departure {second.NextTick}");
            if (shared)
            {
                Assert.AreSame(service.Home, second.Home);
                Assert.AreSame(notice, candidate);
                Assert.That(expected, Is.InRange(notice.Start, notice.End - 1));
            }
            else Assert.IsNull(candidate);
            Assert.GreaterOrEqual(second.NextTick, notice.End);
            Assert.IsNull(second.PlanWatch(oil.Outward, second.NextTick, out _));
            Assert.AreEqual(1, review.Bookings);
        }

        [TestCase(6)] [TestCase(9)] [TestCase(17)] [TestCase(18)] [TestCase(64)]
        public void WatchNetworkNeverLeavesTheOffDutyGuardAcrossAnotherService(int seed)
        {
            (int departures, CommercialPhase? phase) Week()
            {
                var total = Money();
                clock.AdvanceClock(7 * WorldClock.DayLengthTicks);
                Assert.AreEqual(total, Money());
                var oil = world.Parts.OfType<TradeServicePart>().SingleOrDefault(s => s.RoadID == TradeFounding.OilRoad);
                return (oil?.Departures ?? 0, oil == null ? null : FreightStopsPart.Order(oil.Away, oil.LastOrderID)?.Phase);
            }
            // Compare the same generated geography within the current
            // runtime. Do not assert a seed-specific walk from another build.
            Open(seed, requireService: false, networkRounds: 4, watches: false);
            Assert.False(world.HasPart<WatchCommissionPart>());
            var control = Week();
            Open(seed, requireService: false, networkRounds: 4, watches: true);
            var review = world.GetPart<WatchCommissionPart>();
            if (seed == 64) Assert.NotNull(review, Report());
            if (review == null)
            {
                Assert.False(map.CachedZones.Values.Any(z => z.GetReadOnlyEntitiesWithPart<WatchDeskPart>().Count > 0));
                Assert.AreEqual(control, Week(), Report());
                return;
            }
            var board = review.Desk.GetPart<GuardContractPart>();
            var first = board.Scheduled(60);
            Assert.NotNull(first);
            var sentry = first.Funding.Worker;
            var ground = new TravelGround(map, board.Area.ZoneID, sentry, null);
            foreach (var step in first.Journey.Path)
            {
                var surface = ground.Read(step, false, sentry);
                Assert.True(surface.Passable, step.ToString());
                Assert.AreEqual(WalkRisk.Clear, surface.Risk, step.ToString());
            }
            foreach (var road in world.GetPart<EstablishedRoadPart>().Published)
                foreach (var step in first.Journey.Path)
                    Assert.False(road.Outward.Contains(step) || road.Home.Contains(step), $"{road.ID} at {step}");
            Assert.AreEqual(control, Week(), Report());
            Assert.GreaterOrEqual(review.Bookings, 1);
        }

        [TestCase("staffed", 50)]
        [TestCase("late", 50)]
        [TestCase("interrupted", 50)]
        [TestCase("player", 4)]
        [TestCase("cofund", 4)]
        [TestCase("town", 4)]
        public void WatchNetworkComparesOneSiteAcrossTheSixServices(string mode, int rounds)
        {
            Open(64, networkRounds: rounds, watches: true);
            Assert.AreEqual(6, world.GetPart<EstablishedRoadPart>().Count, Report());
            if (mode == "player" || mode == "cofund") TradeSystem.SetDrams(player, 8);
            var initial = Money();
            var desk = service.Home;
            var board = desk.GetPart<GuardContractPart>();
            var opening = board.Scheduled(60);
            var guard = opening.Funding.Worker;
            var post = board.Area.Visit(desk.SpatialZone, 0);
            if (mode == "town")
            {
                var account = scope.Factory.CreateEntity("Creature");
                var zone = desk.SpatialZone;
                var anchor = zone.GetEntityCell(desk);
                var traffic = world.GetPart<EstablishedRoadPart>().Published.SelectMany(r => r.Outward.Concat(r.Home)).ToArray();
                var safe = (from y in Enumerable.Range(2, Zone.Height - 4)
                            from x in Enumerable.Range(2, Zone.Width - 4)
                            let at = zone.GetCell(x, y)
                            where LocalPorterPart.ClearStep(account, zone, at) && !traffic.Contains(new TravelPoint(zone.ZoneID, x, y))
                                && System.Math.Abs(anchor.X - x) + System.Math.Abs(anchor.Y - y) > 10
                            select at).First();
                Assert.True(zone.AddEntity(account, safe.X, safe.Y));
                account.AddPart(new TownAccountPart { TownID = "Sill" });
                account.AddPart(new TownSignerPart { GrantID = "public", Signer = desk });
                account.AddPart(new WorkGrantPart { GrantID = "public", Purpose = GuardContractPart.Purpose, Limit = 6,
                    PerJob = 2, Expires = 4 * WorldClock.DayLengthTicks });
                account.AddPart(new WatchSupportPart { Desk = desk, Signer = desk, GrantID = "public", Maximum = 2,
                    Expected = 120, Frequency = WorldClock.DayLengthTicks, KnownUntil = 4 * WorldClock.DayLengthTicks, NextBest = 2 });
                WorkGrantPart.Find(desk, "Sill.approach").Revoked = true;
                TradeSystem.SetDrams(account, 6);
                initial = Money();
            }
            clock.AdvanceClock(1);
            if (mode == "late")
            {
                var obstruction = new Entity { ID = "late", BlueprintName = "Crate" };
                obstruction.AddPart(new PhysicsPart { Solid = true });
                Assert.True(desk.SpatialZone.AddEntity(obstruction, post.X, post.Y));
                clock.AdvanceClock(73);
                Assert.True(desk.SpatialZone.RemoveEntity(obstruction));
            }
            clock.AdvanceClock(1560 - clock.TickCount);
            Assert.True(opening.Serving);
            if (mode == "interrupted")
            {
                Assert.True(guard.ApplyEffect(new AsleepByGasEffect()));
                board.ObserveLocal(guard.SpatialZone);
            }
            clock.AdvanceClock(1500);
            if (mode == "interrupted")
            {
                Assert.True(guard.RemoveEffect<AsleepByGasEffect>());
                board.ObserveLocal(guard.SpatialZone);
            }
            Assert.AreEqual(mode == "late" ? 2980 : mode == "interrupted" ? 1500 : 3000, opening.ServiceTicks);
            Assert.AreEqual(mode == "late" || mode == "interrupted" ? 1 : 2, opening.Funding.Earned);
            Assert.False(opening.Serving);
            Assert.False(opening.Journey.Returned);
            Reload();
            desk = Line(TradeFounding.FirstRoad).Home;
            board = desk.GetPart<GuardContractPart>();
            clock.AdvanceClock(200);
            Assert.True(board.Scheduled(60).Journey.Returned);
            if (mode == "player" || mode == "cofund")
            {
                var away = player.SpatialZone;
                Meet(desk);
                var row = InventorySystem.GetActions(player, desk).Single(a => a.Command.StartsWith("RoadWatch|")
                    && a.Display.StartsWith(mode == "player" ? "Hire" : "Join") && a.Display.Contains("once"));
                Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(desk, row.Command),
                    player, desk.SpatialZone).Success);
                Assert.False(player.HasPart<WorkerCalendarPart>());
                Assert.True(desk.SpatialZone.TryTransferEntityTo(player, away, 2, 2));
                map.SetActiveZone(away);
                SettlementRuntime.ActiveZone = away;
            }
            var review = world.GetPart<WatchCommissionPart>();
            int paid = 0, served = 0, booked = 0;
            for (int round = 1; round <= rounds; round++)
            {
                if (round == 4)
                {
                    clock.AdvanceClock(7 * WorldClock.DayLengthTicks - clock.TickCount);
                    Assert.AreEqual(initial, Money(), "seven-day absence");
                }
                clock.AdvanceClock(round * 2 * WorldClock.DayLengthTicks - 1 - clock.TickCount);
                string trace = $"{mode} day {round * 2} funds {Money()} " + Report();
                Assert.AreEqual(initial, Money(), trace);
                Assert.IsEmpty(world.GetPart<JourneySchedulePart>().Workers, trace);
                foreach (var line in world.Parts.OfType<TradeServicePart>())
                {
                    Assert.AreEqual(round, line.Departures, trace);
                    var order = FreightStopsPart.Order(line.Away, line.LastOrderID);
                    Assert.AreEqual(CommercialPhase.Accepted, order.Phase, trace);
                    Assert.GreaterOrEqual(order.UsedAt, order.ReceivedAt, trace);
                }
                Assert.AreEqual(round, world.GetPart<BarterCircuitPart>().Home.GetPart<ForwardStockPart>().Returns, trace);
                for (int i = 0; i < 2; i++)
                {
                    var shift = board.Scheduled((2 * round - 2 + i) * WorldClock.DayLengthTicks + 60);
                    if (shift == null) continue;
                    Assert.True(shift.Funding.Closed && shift.Journey.Returned && !shift.Serving, trace);
                    Assert.AreEqual(0, shift.Funding.WageDue);
                    Assert.AreEqual(1, map.CachedZones.Values.Count(zone => zone.GetEntityCell(shift.Funding.Worker) != null));
                    Assert.False(shift.Funding.Worker.GetPart<GuardDutyPart>().HasActiveDuty);
                    Assert.False(WorkerCalendarPart.Holds(shift.Funding.Worker, shift.ID, desk.ID));
                    paid += shift.Funding.Earned;
                    served += shift.ServiceTicks;
                    booked += shift.Window.End - shift.Window.Start;
                }
                if (round <= 4 || round == 15 || round == rounds)
                    TestContext.WriteLine($"{trace} NPC hires {review.Bookings}, booked {booked}, served {served}, gaps {booked-served}, paid {paid}");
            }
            Assert.AreEqual(mode == "cofund" ? 2 : mode == "town" ? 4 : 3, review.Bookings);
            Assert.AreEqual(paid, TradeSystem.GetDrams(review.Roster.Single()));
            if (mode == "player" || mode == "cofund")
                Assert.AreEqual(mode == "player" ? 6 : 7, TradeSystem.GetDrams(player));
        }
    }
}
