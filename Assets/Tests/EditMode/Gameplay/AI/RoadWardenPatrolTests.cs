using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Tests.RoadWardenAreaTests;
using static CavesOfOoo.Tests.RoadWardenBaselineTests;

namespace CavesOfOoo.Tests
{
    [TestFixture]
    public sealed class RoadWardenPatrolTests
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

        internal static GuardDutyPart Eligible(FirstHourAmbushSaveTests.Fixture f)
        {
            f.Actor.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 100, Max = 100, Owner = f.Actor };
            f.Brain.FleeThreshold = .3f;
            f.Brain.SightRadius = 9;
            var duty = new GuardDutyPart();
            f.Actor.AddPart(duty);
            return duty;
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void OneLapAndContinueThenResumeIdle(bool resume, bool reverse)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var duty = Eligible(f);
            if (reverse) f.Actor.Parts.Reverse();
            var walk = Bind(f, 20, 21, 22);
            Assert.False(duty.TryAssign("a", walk, Site, Revision - 1, f.Zone));
            Assert.True(duty.TryAssign("a", walk, Site, Revision, f.Zone));
            Assert.False(duty.TryAssign("b", walk, Site, Revision, f.Zone));
            int i = 0;
            foreach (int x in new[] { 21, 22, 22, 21, 20, 20, 21 })
            {
                Step(f, $"visit {i}");
                if (resume && (i == 0 || i == 1 || i == 3))
                {
                    f.RoundTrip();
                    duty = f.Actor.GetPart<GuardDutyPart>();
                    Assert.AreEqual("a", duty.Assignment);
                    Assert.True(duty.Area.Matches(Site, Revision));
                    Assert.AreSame(f.Zone.GetCell(20, 11), duty.Area.Relief(f.Zone));
                }
                Assert.AreEqual(1, f.Brain.GetGoalsSnapshot().OfType<PatrolGoal>().Count());
                Assert.AreEqual((x, 10), f.Zone.GetEntityPosition(f.Actor));
                Assert.AreEqual(x - 20, duty.Visit);
                Assert.AreEqual(i == 1 || i == 4, duty.Pause);
                i++;
            }
            Assert.False(duty.Release("other"));
            Assert.True(duty.Release("a"));
            if (resume) f.RoundTrip();
            Step(f, "free");
            Assert.False(f.Brain.HasGoal<PatrolGoal>());
            Assert.True(f.Brain.HasGoal<WaitGoal>());
            Assert.AreEqual((21, 10), f.Zone.GetEntityPosition(f.Actor));
        }

        [Test]
        public void RebuildAfterDisplacementThenRemoveDutyWhileAnotherSentryHoldsPost()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var sentry = new Entity { ID = "fixed" };
            sentry.SetTag("Creature");
            var brain = new BrainPart { CurrentZone = f.Zone };
            sentry.AddPart(brain);
            sentry.AddPart(new AIGuardPart());
            Assert.True(f.Zone.AddEntity(sentry, 10, 10));
            sentry.FireEvent("TakeTurn");
            Assert.True(brain.HasGoal<GuardGoal>());

            var duty = Eligible(f);
            Assert.True(duty.TryAssign("a", Bind(f, 20, 21), Site, Revision, f.Zone));
            Step(f, "walk");
            f.Brain.ClearGoals();
            Assert.True(f.Zone.MoveEntity(f.Actor, 21, 12));
            Step(f, "first return");
            Assert.AreEqual((21, 11), f.Zone.GetEntityPosition(f.Actor));
            Step(f, "second return");
            Assert.AreEqual((21, 10), f.Zone.GetEntityPosition(f.Actor));
            Assert.True(duty.Pause);
            Assert.True(f.Actor.RemovePart(duty));
            Step(f, "released");
            Assert.True(f.Brain.HasGoal<WaitGoal>());
            sentry.FireEvent("TakeTurn");
            Assert.True(brain.HasGoal<GuardGoal>());
            Assert.AreEqual((10, 10), f.Zone.GetEntityPosition(sentry));
        }

        sealed class ReleaseOnMove : Part
        {
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "BeforeMove") ParentEntity.GetPart<GuardDutyPart>().Release("a");
                return true;
            }
        }

        [Test]
        public void RecheckBlockedStepAndReleaseDuringMovement()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var duty = Eligible(f);
            Assert.True(duty.TryAssign("a", Bind(f, 20, 21), Site, Revision, f.Zone));
            var trap = new Entity();
            trap.AddPart(new SpikeTrapTriggerPart());
            Assert.True(f.Zone.AddEntity(trap, 21, 10));
            Step(f, "new hazard");
            Assert.AreEqual(0, duty.Visit);
            Assert.AreEqual((20, 10), f.Zone.GetEntityPosition(f.Actor));
            Assert.True(f.Zone.RemoveEntity(trap));
            f.Actor.AddPart(new ReleaseOnMove());
            Step(f, "release during step");
            Assert.False(duty.HasActiveDuty);
            Assert.AreEqual((20, 10), f.Zone.GetEntityPosition(f.Actor));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void NeverClaimAnExistingPost(bool fixedGuard)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var duty = Eligible(f);
            if (fixedGuard) f.Actor.AddPart(new AIGuardPart());
            else f.Actor.AddPart(new WorksiteGuardPart { ZoneID = f.Zone.ZoneID, HomeX = 20, HomeY = 10 });
            Assert.False(duty.TryAssign("a", Bind(f, 20), Site, Revision, f.Zone));
            Step(f, "post");
            Assert.False(f.Brain.HasGoal<PatrolGoal>());
        }
    }
}
