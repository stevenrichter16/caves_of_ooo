using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Tests.RoadWardenAreaTests;
using static CavesOfOoo.Tests.RoadWardenPatrolTests;

namespace CavesOfOoo.Tests
{
    [TestFixture]
    public sealed class RoadWardenScheduleTests
    {
        TurnManager prior;
        [SetUp]
        public void Begin()
        {
            prior = TurnManager.Active;
            FactionManager.Initialize();
        }

        [TearDown]
        public void End()
        {
            typeof(TurnManager).GetProperty("Active").SetValue(null, prior);
            FactionManager.Reset();
        }

        static GuardContractPart AddBoard(FirstHourAmbushSaveTests.Fixture f)
        {
            var board = new Entity { ID = "yard", BlueprintName = "Crate" };
            var watch = new GuardContractPart();
            board.AddPart(watch);
            Assert.True(f.Zone.AddEntity(board, 15, 10));
            return watch;
        }

        [TestCase(0)]
        [TestCase(460)]
        public void DailyRecurrenceAlsoSchedulesACookAndRespectsCalendarOffset(int legacyTicks)
        {
            var clock = new TurnManager();
            clock.AdvanceClock(legacyTicks);
            clock.LongDayStartTick = legacyTicks;
            var cook = new Entity { ID = "cook" };
            var plan = new ShiftSchedulePart();
            cook.AddPart(plan);
            Assert.True(plan.TrySetDaily(DayBand.Dusk, 900, clock.TickCount, 24000));
            Assert.True(plan.TryOpeningAtOrAfter(clock.TickCount, out var first));
            Assert.AreEqual(DayBand.Dusk, WorldClock.GetBand(first.Start));
            Assert.AreEqual(6000, WorldClock.TickOfDay(first.Start));
            Assert.True(plan.TryOpeningAtOrAfter(first.Start + 1, out var next));
            Assert.AreEqual(WorldClock.DayLengthTicks, next.Start - first.Start);
            Assert.True(next.Includes(next.End - 1));
            Assert.False(next.Includes(next.End));
            Assert.False(plan.TryOpeningAtOrAfter(next.End, out _));
            Assert.False(plan.TrySetDaily(DayBand.Dark, 3000, int.MaxValue - 10, int.MaxValue));
            Assert.AreEqual(legacyTicks, clock.TickCount);
            Assert.False(cook.HasPart<GuardDutyPart>());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LateCheckInSleepAndContinueThroughDawn(bool resume)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var clock = new TurnManager();
            var duty = Eligible(f);
            var watch = AddBoard(f);
            var area = Bind(f, 20, 21);
            var plan = new ShiftSchedulePart();
            watch.ParentEntity.AddPart(plan);
            Assert.True(plan.TrySetDaily(DayBand.Dark, 3100, 0, 25000));
            Assert.True(plan.TryOpeningAtOrAfter(0, out var opening));
            Assert.AreEqual(9000, opening.Start);
            Assert.AreEqual(12100, opening.End);
            Assert.True(watch.TryAddLocal("a", "post", area, f.Actor, opening, 9600));
            Assert.True(MovementSystem.TryMove(f.Actor, f.Zone, 0, 1));
            clock.AdvanceClock(9000);
            watch.ObserveLocal(f.Zone);
            Assert.AreEqual("a", watch.Scheduled(clock.TickCount).ID);
            Assert.False(duty.HasActiveDuty);
            Assert.False(watch.Find("a").Serving);

            clock.AdvanceClock(500);
            Assert.True(MovementSystem.TryMove(f.Actor, f.Zone, 0, -1));
            watch.ObserveLocal(f.Zone);
            Assert.AreEqual(9500, watch.Find("a").CheckedInAt);
            Assert.True(watch.Find("a").Serving);
            Assert.False(GuardCoverageRules.AbleToHelp(duty, f.Player, f.Zone));
            clock.AdvanceClock(500);
            Assert.True(f.Actor.ApplyEffect(new AsleepByGasEffect()));
            watch.ObserveLocal(f.Zone);
            Assert.AreEqual(500, watch.Find("a").ServiceTicks);
            Assert.False(watch.Find("a").Serving);
            clock.AdvanceClock(1000);
            Assert.True(f.Actor.RemoveEffect<AsleepByGasEffect>());
            watch.ObserveLocal(f.Zone);
            Assert.True(watch.Find("a").Serving);
            Assert.AreEqual(500, watch.Find("a").ServiceTicks);
            if (resume)
            {
                var state = GameSessionState.Capture("yard", "yard", f.Manager, clock, f.Player, 0);
                var loaded = HotbarSaveFixture.RoundTrip(state);
                f.Zone = loaded.ZoneManager.ActiveZone;
                f.Actor = f.Zone.GetAllEntities().Single(e => e.ID == f.Actor.ID);
                duty = f.Actor.GetPart<GuardDutyPart>();
                watch = f.Zone.GetAllEntities().Single(e => e.ID == "yard").GetPart<GuardContractPart>();
                clock = loaded.TurnManager;
                Assert.AreEqual(clock.TickCount, WorldClock.CurrentTick);
                Assert.AreEqual(11000, clock.TickCount);
                Assert.True(watch.ParentEntity.GetPart<ShiftSchedulePart>().TryOpeningAtOrAfter(11000, out var next));
                Assert.AreEqual(21000, next.Start);
            }
            clock.AdvanceClock(1100);
            Assert.AreEqual(DayBand.Dawn, WorldClock.GetBand(clock.TickCount));
            Assert.False(GuardCoverageRules.Serving(duty, f.Zone));
            watch.ObserveLocal(f.Zone);
            watch.ObserveLocal(f.Zone);
            Assert.True(watch.Find("a").Closed);
            Assert.AreEqual(1600, watch.Find("a").ServiceTicks);
            Assert.False(duty.HasActiveDuty);
            Assert.IsNull(watch.Scheduled(clock.TickCount));
        }

        [Test]
        public void AdjacentAuthorizedWindowsCanRetainOneWorkerWithoutChangingTheWalk()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var clock = new TurnManager();
            var duty = Eligible(f);
            var watch = AddBoard(f);
            var area = Bind(f, 20);
            Assert.True(watch.TryAddLocal("one", "post", area, f.Actor, new ShiftWindow(0, 10), 0));
            Assert.False(watch.TryAddLocal("two", "post", Bind(f, 20, 21), f.Actor, new ShiftWindow(10, 20), 10));
            Assert.True(watch.TryAddLocal("two", "post", area, f.Actor, new ShiftWindow(10, 20), 10));
            watch.ObserveLocal(f.Zone);
            f.Turn();
            clock.AdvanceClock(10);
            watch.ObserveLocal(f.Zone);
            Assert.True(watch.Find("two").Serving);
            Assert.AreEqual("two", duty.Assignment);
            f.Turn();
            Assert.AreEqual("two", f.Brain.FindGoal<PatrolGoal>().Assignment);
            clock.AdvanceClock(10);
            watch.ObserveLocal(f.Zone);
            Assert.AreEqual(10, watch.Find("one").ServiceTicks);
            Assert.AreEqual(10, watch.Find("two").ServiceTicks);
        }

        [Test]
        public void RelieveAfterActualMovementExactlyAtTheBoundary()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var clock = new TurnManager();
            var duty = Eligible(f);
            var watch = AddBoard(f);
            var area = Bind(f, 20);
            var replacement = new Entity { ID = "relief" };
            replacement.SetTag("Creature");
            replacement.AddPart(new PhysicsPart());
            replacement.AddPart(new BrainPart { CurrentZone = f.Zone });
            replacement.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 100, Max = 100, Owner = replacement };
            var reliefDuty = new GuardDutyPart();
            replacement.AddPart(reliefDuty);
            Assert.True(f.Zone.AddEntity(replacement, 20, 11));
            Assert.True(watch.TryAddLocal("b", "post", area, replacement, new ShiftWindow(30, 60), 35));
            Assert.False(watch.TryAddLocal("conflict", "post", area, f.Actor, new ShiftWindow(0, 31), 10));
            Assert.True(watch.TryAddLocal("a", "post", area, f.Actor, new ShiftWindow(0, 30), 10));
            watch.ObserveLocal(f.Zone);
            Assert.True(watch.Find("a").Serving);
            Assert.False(reliefDuty.HasActiveDuty);
            clock.AdvanceClock(30);
            Assert.True(MovementSystem.TryMove(f.Actor, f.Zone, 0, -1));
            Assert.True(MovementSystem.TryMove(replacement, f.Zone, 0, -1));
            watch.ObserveLocal(f.Zone);
            Assert.AreEqual(30, watch.Find("a").ServiceTicks);
            Assert.False(duty.HasActiveDuty);
            Assert.AreEqual("b", watch.Scheduled(30).ID);
            Assert.True(watch.Find("b").Serving);
            Assert.AreEqual(30, watch.Find("b").CheckedInAt);
            Assert.True(reliefDuty.HasActiveDuty);
            clock.AdvanceClock(30);
            watch.ObserveLocal(f.Zone);
            Assert.AreEqual(30, watch.Find("b").ServiceTicks);
            Assert.False(reliefDuty.HasActiveDuty);
        }

        [Test]
        public void AlertWaitingAndHelpingEarnServiceWhileAnEngagedGuardCannotHelpAgain()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var clock = new TurnManager();
            var duty = Eligible(f);
            var watch = AddBoard(f);
            var area = Bind(f, 20, 21, 22);
            Assert.True(watch.TryAddLocal("a", "post", area, f.Actor, new ShiftWindow(0, 100), 10));
            watch.ObserveLocal(f.Zone);
            Assert.True(watch.Find("a").Serving);
            Assert.True(f.Zone.RemoveEntity(f.Player));
            f.Player.SetTag("Creature");
            Assert.True(f.Zone.AddEntity(f.Player, 22, 10));
            f.Brain.SetPersonallyHostile(f.Player);
            Assert.False(GuardCoverageRules.AbleToHelp(duty, f.Player, f.Zone));
            Assert.True(f.Zone.MoveEntity(f.Player, 21, 10));
            Assert.True(GuardCoverageRules.AbleToHelp(duty, f.Player, f.Zone));
            Assert.True(f.Zone.MoveEntity(f.Player, 22, 10));
            clock.AdvanceClock(20);
            f.Turn();
            watch.ObserveLocal(f.Zone);
            Assert.AreEqual((21, 10), f.Zone.GetEntityPosition(f.Actor));
            Assert.AreEqual(20, watch.Find("a").ServiceTicks);
            Assert.True(watch.Find("a").Serving);
            Assert.False(GuardCoverageRules.AbleToHelp(duty, f.Player, f.Zone));
            clock.AdvanceClock(10);
            Assert.True(f.Zone.MoveEntity(f.Actor, 21, 12));
            watch.ObserveLocal(f.Zone);
            Assert.False(watch.Find("a").Serving);
            Assert.AreEqual(30, watch.Find("a").ServiceTicks);
            clock.AdvanceClock(70);
            watch.ObserveLocal(f.Zone);
            Assert.AreEqual(30, watch.Find("a").ServiceTicks);
            Assert.False(duty.HasActiveDuty);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MissedOpeningNeverAwardsRetroactiveService(bool split)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var clock = new TurnManager();
            var duty = Eligible(f);
            var watch = AddBoard(f);
            Assert.True(watch.TryAddLocal("a", "post", Bind(f, 20), f.Actor, new ShiftWindow(100, 500), 101));
            if (split)
            {
                clock.AdvanceClock(102);
                watch.ObserveLocal(f.Zone);
                Assert.False(duty.HasActiveDuty);
            }
            clock.AdvanceClock(WorldClock.DayLengthTicks - clock.TickCount);
            watch.ObserveLocal(f.Zone);
            Assert.True(watch.Find("a").Closed);
            Assert.AreEqual(-1, watch.Find("a").CheckedInAt);
            Assert.AreEqual(0, watch.Find("a").ServiceTicks);
        }
    }
}
