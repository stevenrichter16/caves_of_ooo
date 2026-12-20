using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Tests.RoadWardenAreaTests;
using static CavesOfOoo.Tests.RoadWardenBaselineTests;
using static CavesOfOoo.Tests.RoadWardenPatrolTests;

namespace CavesOfOoo.Tests
{
    [TestFixture]
    public sealed class RoadWardenResponseTests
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

        static GuardDutyPart Assign(FirstHourAmbushSaveTests.Fixture f, params int[] xs)
        {
            var duty = Eligible(f);
            f.Actor.SetTag("Faction", "Watch");
            Assert.True(duty.TryAssign("a", Bind(f, xs), Site, Revision, f.Zone));
            Assert.True(f.Zone.RemoveEntity(f.Player));
            f.Player.SetTag("Creature");
            Assert.True(f.Zone.AddEntity(f.Player, 2, 2));
            return duty;
        }

        static void Intruder(FirstHourAmbushSaveTests.Fixture f, int x, int y = 10)
        {
            Assert.True(f.Zone.MoveEntity(f.Player, x, y));
            f.Brain.SetPersonallyHostile(f.Player);
        }

        static Entity Neighbor(FirstHourAmbushSaveTests.Fixture f, string id, int x, int y)
        {
            var person = new Entity { ID = id };
            person.SetTag("Creature");
            person.SetTag("Faction", "Watch");
            person.AddPart(new BrainPart { CurrentZone = f.Zone });
            person.AddPart(new PhysicsPart());
            person.Statistics["Hitpoints"] = new Stat { Owner = person, Name = "Hitpoints", BaseValue = 100, Max = 100 };
            Assert.True(f.Zone.AddEntity(person, x, y));
            return person;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LoseSightOrMeetBoundaryThenReturnWithoutAChildChase(bool smoke)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            Assign(f, 20, 21, 22, 23);
            Intruder(f, 23);
            Step(f, "observed");
            Assert.AreEqual((21, 10), f.Zone.GetEntityPosition(f.Actor));
            Assert.True(f.Brain.FindGoal<PatrolGoal>().Responding);
            f.RoundTrip();
            Assert.AreEqual(23, f.Brain.FindGoal<PatrolGoal>().ObservedX);
            Assert.AreEqual(0, f.Actor.GetPart<GuardDutyPart>().Visit);
            f.Brain.FindGoal<PatrolGoal>().PushChildGoal(new KillGoal(f.Player));
            if (smoke) f.Zone.TileState.WriteCloud(22, 10, "smoke", 20);
            else Assert.True(f.Zone.MoveEntity(f.Player, 25, 10));
            Step(f, "lost");
            Assert.False(f.Brain.HasGoal<KillGoal>());
            Assert.AreEqual((20, 10), f.Zone.GetEntityPosition(f.Actor));
            Assert.False(f.Brain.FindGoal<PatrolGoal>().Responding);
            Assert.AreEqual(23, f.Brain.FindGoal<PatrolGoal>().ObservedX);
            Assert.IsNull(f.Brain.Target);
        }

        [Test]
        public void GuestUnderClothAndNoFightDoNotAuthorizeAttacks()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var duty = Assign(f, 20, 21, 22);
            Intruder(f, 22);
            Assert.True(GuardResponsePolicy.CanIntervene(duty, f.Player, f.Zone, out _));
            Assert.True(f.Player.ApplyEffect(new UnderTheClothEffect()));
            Assert.False(GuardResponsePolicy.CanIntervene(duty, f.Player, f.Zone, out _));
            Step(f, "cloth");
            Assert.False(f.Brain.FindGoal<PatrolGoal>().Responding);
            Assert.True(f.Player.RemoveEffect<UnderTheClothEffect>());
            f.Brain.PushGoal(new NoFightGoal());
            Step(f, "no fight");
            Assert.False(GuardResponsePolicy.CanIntervene(duty, f.Player, f.Zone, out _));
            Assert.AreEqual(40, f.Player.GetStatValue("Hitpoints"));
            Assert.True(f.Brain.IsPersonallyHostileTo(f.Player));
        }

        [Test]
        public void WoundedEscapeMayLeaveThePostAndWalkBack()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            Assign(f, 20, 21);
            Intruder(f, 21);
            f.Actor.GetStat("Hitpoints").BaseValue = 10;
            Step(f, "retreat");
            Assert.True(f.Brain.HasGoal<FleeGoal>());
            Assert.AreEqual((19, 10), f.Zone.GetEntityPosition(f.Actor));
            Assert.True(f.Zone.MoveEntity(f.Player, 2, 2));
            f.Actor.GetStat("Hitpoints").BaseValue = 100;
            Step(f, "return");
            Assert.AreEqual((20, 10), f.Zone.GetEntityPosition(f.Actor));
        }

        sealed class AttackProbe : Part
        {
            public int Attempts;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "BeforeMeleeAttack") Attempts++;
                return true;
            }
        }

        [Test]
        public void DefendInPlaceAgainstAPersonalAttackAtTheEdge()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            Assign(f, 20);
            var probe = new AttackProbe();
            f.Actor.AddPart(probe);
            Intruder(f, 21);
            Step(f, "self defense");
            Assert.AreEqual(1, probe.Attempts);
            Assert.AreEqual((20, 10), f.Zone.GetEntityPosition(f.Actor));
        }

        [Test]
        public void FinishCommittedStrikeAndRecoveryAfterRelease()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var duty = Assign(f, 20, 21, 22);
            Intruder(f, 22);
            f.Actor.AddPart(new CommittedMeleePart());
            var probe = new AttackProbe();
            f.Actor.AddPart(probe);
            Step(f, "windup");
            Assert.True(f.Actor.GetPart<CommittedMeleePart>().IsWindingUp);
            Assert.True(duty.Release("a"));
            Step(f, "fixed ray");
            Assert.True(f.Actor.GetPart<CommittedMeleePart>().IsRecovering);
            Step(f, "recover");
            Assert.False(f.Actor.GetPart<CommittedMeleePart>().IsRecovering);
            Assert.AreEqual(1, probe.Attempts);
            Assert.AreEqual((20, 10), f.Zone.GetEntityPosition(f.Actor));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RangedSpacingStaysOnTheWalk(bool enoughRoom)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var duty = Assign(f, enoughRoom ? new[] { 20, 19, 20, 21, 22 } : new[] { 20, 21, 22 });
            var tactics = new CombatTacticsPart
            {
                SkillClasses = "Cryomancy_IceLance", AbilityChance = 100, PreferredRange = 4, RepositionForShot = true
            };
            f.Actor.AddPart(tactics);
            f.Actor.FireEvent("ObjectCreated");
            DensityCombatFixture.Ability(f.Actor).CooldownRemaining = 6;
            Intruder(f, 22);
            Assert.False(tactics.TryPositionForShot(f.Player, f.Zone));
            Step(f, "backstep");
            var at = f.Zone.GetEntityCell(f.Actor);
            Assert.True(duty.Area.Contains(at));
            if (enoughRoom) Assert.AreEqual(19, at.X);
            else Assert.GreaterOrEqual(at.X, 20);
            Assert.AreEqual(40, f.Player.GetStatValue("Hitpoints"));
        }

        [Test]
        public void SidestepForAClearShotCannotUseTheExitOrCrossABystander()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var duty = Eligible(f);
            var z = f.Zone;
            Assert.True(PatrolArea.TryBind(Site, Revision, z, f.Actor,
                new[] { z.GetCell(20, 10), z.GetCell(21, 10), z.GetCell(22, 10), z.GetCell(22, 11) },
                z.GetCell(20, 11), z.GetCell(20, 9), out var area));
            Assert.True(duty.TryAssign("a", area, Site, Revision, z));
            f.Actor.AddPart(new CombatTacticsPart
            {
                SkillClasses = "Cryomancy_IceLance", AbilityChance = 100, RepositionForShot = true
            });
            f.Actor.FireEvent("ObjectCreated");
            DensityCombatFixture.Ability(f.Actor).CooldownRemaining = 6;
            Assert.True(z.RemoveEntity(f.Player));
            f.Player.SetTag("Creature");
            Assert.True(z.AddEntity(f.Player, 22, 11));
            f.Brain.SetPersonallyHostile(f.Player);
            var traveler = Neighbor(f, "passerby", 21, 10);
            Step(f, "blocked shot");
            Assert.AreEqual((20, 10), z.GetEntityPosition(f.Actor));
            Assert.True(z.RemoveEntity(traveler));
            Step(f, "clear shot");
            Assert.AreEqual((21, 10), z.GetEntityPosition(f.Actor));
            Assert.AreEqual(40, f.Player.GetStatValue("Hitpoints"));
        }

        sealed class EscapeOnMove : Part
        {
            public Entity Intruder;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "BeforeMove") ParentEntity.GetPart<BrainPart>().CurrentZone.MoveEntity(Intruder, 28, 10);
                return true;
            }
        }

        [Test]
        public void ThreatEscapingDuringTheStepStopsThatStep()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            Assign(f, 20, 21, 22);
            Intruder(f, 22);
            f.Actor.AddPart(new EscapeOnMove { Intruder = f.Player });
            Step(f, "escape");
            Assert.AreEqual((28, 10), f.Zone.GetEntityPosition(f.Player));
            Assert.AreEqual((20, 10), f.Zone.GetEntityPosition(f.Actor));
            Assert.AreEqual(22, f.Brain.FindGoal<PatrolGoal>().ObservedX);
        }

        [Test]
        public void VisibleStrangerGetsHelpWithoutOpeningABox()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            Assign(f, 20, 21, 22);
            var traveler = Neighbor(f, "passerby", 22, 10);
            traveler.SetTag("Faction", "Strangers");
            traveler.GetPart<BrainPart>().SetPersonallyHostile(f.Player);
            var box = new Entity { ID = "locked" };
            var chest = new ContainerPart { Locked = true };
            box.AddPart(chest);
            var flask = new Entity { ID = "flask" };
            chest.AddItem(flask);
            Assert.True(f.Zone.AddEntity(box, 20, 9));
            var probe = new AttackProbe();
            f.Actor.AddPart(probe);
            Intruder(f, 21);
            Step(f, "protect");
            Assert.AreEqual(traveler.ID, f.Brain.FindGoal<PatrolGoal>().LastBeneficiaryID);
            Assert.AreEqual(1, probe.Attempts);
            Assert.True(chest.IsLocked);
            Assert.AreSame(flask, chest.Contents[0]);
        }

        [Test]
        public void CallerCannotMakeANeutralRivalTheWardensEnemy()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var duty = Assign(f, 20, 21, 22);
            f.Actor.AddPart(new CombatTacticsPart { AssistAllies = true });
            var caller = Neighbor(f, "sponsor", 19, 10);
            var other = Neighbor(f, "other", 19, 11);
            var rival = Neighbor(f, "rival", 22, 10);
            caller.AddPart(new CombatTacticsPart { AssistAllies = true });
            other.AddPart(new CombatTacticsPart { AssistAllies = true });
            caller.GetPart<BrainPart>().SetPersonallyHostile(rival);
            Assert.True(other.GetPart<BrainPart>().IsPersonallyHostileTo(rival));
            Assert.False(f.Brain.IsPersonallyHostileTo(rival));
            Assert.False(GuardResponsePolicy.CanIntervene(duty, rival, f.Zone, out _));
            Step(f, "neutral");
            Assert.False(f.Brain.FindGoal<PatrolGoal>().Responding);
            Assert.False(f.Brain.IsPersonallyHostileTo(rival));
        }
    }
}
