using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SoddenFieldSiteEncounterTests : FiftyWorldFixture
    {
        private EntityFactory previousCorpseFactory;
        private Entity source, toad;
        private BrainPart brain;

        [SetUp]
        public void EnterNativeCauseway()
        {
            previousCorpseFactory = CorpsePart.Factory;
            CorpsePart.Factory = Factory;
            // FiftyWorldFixture restores the actual world when this test ends.
            var world = new Entity { ID = "sodden-field-site-test-world" };
            world.SetTag("WorldEntity");
            TurnManager.World = world;
            var manager = OverworldZoneManager.CreateDetached(Factory, 65, true);
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = manager.GetZone("Overworld.19.7.0");
            Assert.That(Zone, Is.Not.Null);
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            foreach (var cell in Zone.Cells) cell.IsVisible = cell.Explored = true;
            Assert.True(Zone.AddEntity(Actor, 14, 18));

            source = Zone.GetCell(13, 17).Objects.Single(item => item.BlueprintName == "MirePool");
            toad = Zone.GetCell(13, 19).Objects.Single(item => item.BlueprintName == "MawToad");
            brain = toad.GetPart<BrainPart>();
            brain.CurrentZone = Zone;
            brain.Rng = new Random(65);
            brain.PersonalEnemies.Add(Actor);
        }

        [TearDown]
        public void RestoreCorpseFactory() => CorpsePart.Factory = previousCorpseFactory;

        [Test]
        public void CommittedGuardAssignmentWithNoDrawDoesNotReserveOrDamageTheIntake()
        {
            var (intake, guard, site) = SetIntakeAndFrame();
            int initialHealth = intake.GetPart<DestructiblePart>().HP;

            BeginTurns(32, 18);
            NextTurn();

            Assert.That(site.Defense, Is.SameAs(guard));
            Assert.That(site.Attacker, Is.Null);
            Assert.That(site.AttackerID, Is.Null.Or.Empty);
            Assert.That(site.Attempted, Is.False);
            Assert.That(toad.GetPart<FieldSiteAttackerPart>()?.Site, Is.Null);
            Assert.That(Zone.GetEntityPosition(toad), Is.EqualTo((13, 19)));
            Assert.That(intake.GetPart<DestructiblePart>().HP, Is.EqualTo(initialHealth));
            Assert.That(source.GetPart<LiquidPoolPart>().Volume, Is.EqualTo(60));
        }

        [TestCase(false, 12)]
        [TestCase(true, 20)]
        public void NativeMireDrawReservesOnAnIdleTurnAndTheExactFrameInterceptsOnTheNextTurn(bool mounted, int drawn)
        {
            var (intake, guard, site) = SetIntakeAndFrame();
            int initialHealth = intake.GetPart<DestructiblePart>().HP;
            DrawMire(mounted);

            Assert.That(source.GetPart<LiquidPoolPart>().Volume, Is.EqualTo(60 - drawn));
            Assert.That(site.Attacker, Is.Null);
            Assert.That(site.Attempted, Is.False);
            BeginTurns(32, 18);

            Assert.That(site.Attacker, Is.SameAs(toad));
            Assert.That(toad.GetPart<FieldSiteAttackerPart>()?.Site, Is.SameAs(intake));
            Assert.That(site.Attempted, Is.False);
            Assert.That(Zone.GetEntityPosition(toad), Is.EqualTo((13, 19)));
            Assert.That(intake.GetPart<DestructiblePart>().HP, Is.EqualTo(initialHealth));

            NextTurn();

            Assert.That(site.Attempted, Is.True);
            Assert.That(site.Intercepted, Is.True);
            Assert.That(site.Attacker, Is.Null);
            Assert.That(toad.GetPart<FieldSiteAttackerPart>()?.Site, Is.Null);
            Assert.That(CombatSystem.IsDeathHandled(toad), Is.True);
            Assert.That(Clock.IsRegistered(toad), Is.False);
            var corpse = Zone.GetReadOnlyEntities().Single(item => item.BlueprintName == "CreatureCorpse"
                && item.GetProperty("SourceID") == toad.ID);
            Assert.That(Zone.GetEntityPosition(corpse), Is.EqualTo((13, 19)));
            Assert.That(corpse.GetProperty("KillerID"), Is.EqualTo(guard.ID));
            Assert.That(intake.GetPart<DestructiblePart>().HP, Is.EqualTo(initialHealth));
            Assert.That(source.GetPart<LiquidPoolPart>().Volume, Is.EqualTo(60 - drawn));
        }

        [Test]
        public void OrdinaryPlayerCombatPrecedesAReservationAfterTheNativeDraw()
        {
            var (intake, _, site) = SetIntakeAndFrame();
            int initialHealth = intake.GetPart<DestructiblePart>().HP;
            DrawMire(mounted: true);

            BeginTurns(13, 18);

            Assert.That(brain.Target, Is.SameAs(Actor));
            Assert.That(site.Attacker, Is.Null);
            Assert.That(site.Attempted, Is.False);
            Assert.That(toad.GetPart<FieldSiteAttackerPart>()?.Site, Is.Null);
            Assert.That(intake.GetPart<DestructiblePart>().HP, Is.EqualTo(initialHealth));
        }

        [Test]
        public void ReleasingAndReassigningTheFrameDoesNotRenewTheNativeReservation()
        {
            var (intake, guard, site) = SetIntakeAndFrame();
            int initialHealth = intake.GetPart<DestructiblePart>().HP;
            DrawMire(mounted: true);
            BeginTurns(32, 18);
            Assert.That(site.Attacker, Is.SameAs(toad));

            Assert.True(Zone.MoveEntity(Actor, 14, 18));
            ChooseIntakeAction("ReleaseFieldGuard|");
            Assert.That(site.Attacker, Is.Null);
            Assert.That(site.Defense, Is.Null);
            Assert.That(guard.GetPart<FieldSiteDefensePart>().Site, Is.Null);
            Assert.That(toad.GetPart<FieldSiteAttackerPart>()?.Site, Is.Null);
            ChooseIntakeAction("AssignFieldGuard|");
            Assert.That(site.Defense, Is.SameAs(guard));
            Assert.True(Zone.MoveEntity(Actor, 32, 18));
            NextTurn();
            NextTurn();

            Assert.That(intake.GetPart<FieldSitePart>(), Is.SameAs(site));
            Assert.That(site.Attacker, Is.Null);
            Assert.That(site.AttackerID, Is.EqualTo(toad.ID));
            Assert.That(site.Attempted, Is.False);
            Assert.That(CombatSystem.IsDeathHandled(toad), Is.False);
            Assert.That(intake.GetPart<DestructiblePart>().HP, Is.EqualTo(initialHealth));
        }

        private (Entity Intake, Entity Guard, FieldSitePart Site) SetIntakeAndFrame()
        {
            var intake = SetDown("CampPumpIntake", 13, 18);
            Assert.True(Zone.MoveEntity(Actor, 12, 20));
            var guard = SetDown("CampGuard", 12, 19);
            Assert.True(Zone.MoveEntity(Actor, 14, 18));
            ChooseIntakeAction("AssignFieldGuard|");
            var site = intake.GetPart<FieldSitePart>();
            Assert.That(site?.Defense, Is.SameAs(guard));
            Assert.That(guard.GetPart<FieldSiteDefensePart>().Site, Is.SameAs(intake));
            return (intake, guard, site);
        }

        private void ChooseIntakeAction(string prefix)
        {
            var rows = CellMenu(13, 18).Where(action => !action.IsDisabled
                && action.Command.StartsWith(prefix, StringComparison.Ordinal)).ToArray();
            Assert.That(rows, Has.Length.EqualTo(1), "Expected one intake action for " + prefix);
            Assert.True(ChooseRow(rows[0], 13, 18));
        }

        private Entity SetDown(string blueprint, int x, int y)
        {
            var fixture = Carry(blueprint);
            string command = Choice(fixture, "SetDown|", row => !row.IsDisabled && row.ActsOnCell(x, y));
            Assert.True(Act(fixture, command));
            Assert.That(Zone.GetEntityPosition(fixture), Is.EqualTo((x, y)));
            return fixture;
        }

        private void DrawMire(bool mounted)
        {
            if (mounted)
            {
                var pump = Carry("HandPump");
                string prefix = "PumpLiquid|" + source.ID + "|12|18|";
                var row = CellMenu(13, 18).Single(action => !action.IsDisabled
                    && action.Command.StartsWith(prefix, StringComparison.Ordinal));
                Assert.True(ChooseRow(row, 13, 18));
                Assert.That(PoolUnits(12, 18), Is.EqualTo(20));
                Assert.That(Pack.Objects, Does.Contain(pump));
            }
            else
            {
                var flask = Flask(0);
                Assert.True(Act(flask, Choice(flask, "FillLiquidVessel|" + Id(source) + "|")));
                Assert.That(Units(flask), Is.EqualTo(12));
            }
        }

        private void BeginTurns(int playerX, int playerY)
        {
            Assert.True(Zone.MoveEntity(Actor, playerX, playerY));
            Clock.AddEntity(toad);
            Clock.AddEntity(Actor);
            Assert.That(Clock.ProcessUntilPlayerTurn(), Is.SameAs(Actor));
        }

        private void NextTurn()
        {
            Clock.EndTurn(Actor, Zone);
            Assert.That(Clock.ProcessUntilPlayerTurn(), Is.SameAs(Actor));
        }
    }
}
