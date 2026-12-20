using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    [TestFixture]
    public sealed class RoadWardenBaselineTests
    {
        TurnManager previous;
        Entity world;

        [SetUp]
        public void Before()
        {
            previous = TurnManager.Active;
            world = TurnManager.World;
            TurnManager.World = null;
            FactionManager.Initialize();
        }

        [TearDown]
        public void After()
        {
            TurnManager.World = world;
            typeof(TurnManager).GetProperty("Active").SetValue(null, previous);
            FactionManager.Reset();
            WorldClock.ResetForTests();
        }

        // Two ready bodies, worker first. This exercises a real begin, action
        // and end without advancing unrelated simulated days between samples.
        internal static void Step(FirstHourAmbushSaveTests.Fixture f, string reason)
        {
            var turns = new TurnManager();
            int cost = TurnManager.ActionThreshold;
            turns.RestoreSavedState(0, false, null, new List<TurnManager.SavedTurnEntry> {
                new TurnManager.SavedTurnEntry { Entity = f.Actor, Energy = cost + 1 },
                new TurnManager.SavedTurnEntry { Entity = f.Player, Energy = cost }
            });
            Assert.AreSame(f.Player, turns.ProcessUntilPlayerTurn());
            int spent = cost + 1 - turns.GetEnergy(f.Actor);
            var at = f.Zone.GetEntityCell(f.Actor);
            var chase = f.Brain.FindGoal<KillGoal>();
            var seen = chase?.HasLastSeen == true ? $"{chase.LastSeenX},{chase.LastSeenY}" : "none";
            TestContext.WriteLine($"{reason} {at.Level} {at.X},{at.Y} {f.Brain.PeekGoal()?.GetType().Name} observed {seen} cost {spent}");
            Assert.AreEqual(cost, spent);
            Assert.AreEqual(WalkLevel.Ground, at.Level);
        }

        [TestCase("worksite", false)]
        [TestCase("worksite", true)]
        [TestCase("sentry", false)]
        [TestCase("sentry", true)]
        [TestCase("free", false)]
        [TestCase("free", true)]
        public void EntranceThreatAndReturn(string role, bool resume)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            // The save fixture adds a minimal player. Register the Creature
            // tag at placement so the ordinary hostile index can see it.
            Assert.True(f.Zone.RemoveEntity(f.Player));
            f.Player.SetTag("Creature");
            Assert.True(f.Zone.AddEntity(f.Player, 2, 2));
            f.Actor.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 100, Max = 100, Owner = f.Actor };
            f.Brain.FleeThreshold = .3f;
            f.Brain.SightRadius = 9;
            f.Brain.SetPersonallyHostile(f.Player);
            if (role == "sentry") f.Actor.AddPart(new AIGuardPart());
            if (role == "worksite") f.Actor.AddPart(new WorksiteGuardPart
            {
                ZoneID = f.Zone.ZoneID, HomeX = 20, HomeY = 10, PursuitRadius = 4
            });

            Step(f, "idle");
            Assert.AreEqual((20, 10), f.Zone.GetEntityPosition(f.Actor));
            Assert.True(f.Zone.MoveEntity(f.Player, 23, 10));
            if (role == "free")
            {
                Step(f, "finish idle wait");
                Assert.AreEqual((20, 10), f.Zone.GetEntityPosition(f.Actor));
                Assert.IsInstanceOf<WaitGoal>(f.Brain.PeekGoal());
            }
            Step(f, "visible");
            Assert.AreEqual((21, 10), f.Zone.GetEntityPosition(f.Actor));
            Assert.AreSame(f.Player, f.Brain.Target);
            if (resume) f.RoundTrip();

            f.Zone.TileState.WriteCloud(22, 10, "smoke", 20);
            Assert.True(f.Zone.MoveEntity(f.Player, 26, 10));
            Step(f, "hidden");
            Assert.AreEqual(23, f.Brain.FindGoal<KillGoal>().LastSeenX);
            Assert.AreEqual((22, 10), f.Zone.GetEntityPosition(f.Actor));
            Step(f, "outside");
            Assert.AreEqual(role == "worksite", f.Brain.FindGoal<KillGoal>().Abandoned);
            Assert.AreEqual((role == "worksite" ? 22 : 23, 10), f.Zone.GetEntityPosition(f.Actor));

            f.Brain.ClearGoals();
            f.Actor.GetStat("Hitpoints").BaseValue = 10;
            Step(f, "hurt");
            Assert.True(f.Brain.HasGoal<FleeGoal>());
            f.Actor.GetStat("Hitpoints").BaseValue = 100;
            Assert.True(f.Zone.MoveEntity(f.Player, 2, 2));
            var start = f.Zone.GetEntityPosition(f.Actor);
            for (int i = 0; i < 5; i++) Step(f, "clear");
            Assert.AreEqual(role == "free" ? start : (20, 10), f.Zone.GetEntityPosition(f.Actor));
        }

        [TestCase(false, 0)]
        [TestCase(true, 4)]
        public void DayJumpDoesNotAllocateTurns(bool split, int notifications)
        {
            var clock = new TurnManager();
            var actor = new Entity();
            clock.AddEntity(actor);
            Diag.ResetAll();
            WorldClock.ResetForTests();
            int step = split ? WorldClock.BandLengthTicks : WorldClock.DayLengthTicks;
            WorldClock.NotifyPlayerTurnEnd(clock.TickCount);
            for (int i = 0; i < WorldClock.DayLengthTicks / step; i++)
            {
                clock.AdvanceClock(step);
                WorldClock.NotifyPlayerTurnEnd(clock.TickCount);
                TestContext.WriteLine($"{clock.TickCount} {WorldClock.GetBand(clock.TickCount)} energy {clock.GetEnergy(actor)}");
                Assert.AreEqual(0, clock.GetEnergy(actor));
                Assert.IsNull(clock.CurrentActor);
            }
            Assert.AreEqual(WorldClock.DayLengthTicks, clock.TickCount);
            Assert.AreEqual(DayBand.Dawn, WorldClock.GetBand(clock.TickCount));
            Assert.AreEqual(notifications, Diag.Snapshot(100).Count(r => r.Category == "turn" && r.Kind == "BandChanged"));
        }
    }
}
