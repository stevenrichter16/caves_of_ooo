using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class FieldSiteNaturalEncounterTests : FiftyWorldFixture
    {
        private EntityFactory previousCorpseFactory;

        [SetUp]
        public void BuildStumpCampGround()
        {
            previousCorpseFactory = CorpsePart.Factory;
            CorpsePart.Factory = Factory;
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = new Zone("Overworld.2.5.0");
            var manager = OverworldZoneManager.CreateDetached(Factory, 65, true);
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            for (int x = 7; x <= 33; x++)
                for (int y = 7; y <= 13; y++)
                {
                    Place("TepuiStone", x, y);
                    var cell = Zone.GetCell(x, y);
                    cell.IsVisible = cell.Explored = true;
                }
            Assert.True(Zone.AddEntity(Actor, 10, 10));
        }

        [TearDown]
        public void RestoreCorpseFactory() => CorpsePart.Factory = previousCorpseFactory;

        [Test]
        public void UnscriptedIdleSnakeReservesThenUsesDryContactAndTheGuardProtectsTheExactFish()
        {
            var camp = SetCamp(11, 13, stocked: true);
            var snake = EncounterSnake("urqu:-1:s0", 14, 10);
            Pool(4, "water", 12, 10);
            Assert.That(TerrainNavigationWeight.ForStep(Zone, 12, 10, snake), Is.Zero);
            Assert.That(PlacementCheck.Hazard(Zone, Zone.GetCell(12, 10)), Is.True);
            int boxHealth = camp.Box.GetPart<DestructiblePart>().HP;
            var start = Zone.GetEntityPosition(snake);

            StartTurns(snake, 32);

            Assert.That(camp.Site.Attacker, Is.SameAs(snake));
            Assert.That(snake.GetPart<FieldSiteAttackerPart>()?.Site, Is.SameAs(camp.Box));
            Assert.That(Zone.GetEntityPosition(snake), Is.EqualTo(start));
            Assert.That(camp.Site.Attempted, Is.False);
            Assert.That(camp.Box.GetPart<DestructiblePart>().HP, Is.EqualTo(boxHealth));

            NextTurn();
            Assert.That(SpatialQuery.Distance(Zone, snake, camp.Box), Is.EqualTo(2));
            Assert.That(camp.Site.Attempted, Is.False);
            NextTurn();
            var contact = Zone.GetEntityPosition(snake);
            Assert.That(SpatialQuery.Distance(Zone, snake, camp.Box), Is.EqualTo(1));
            Assert.That(contact, Is.Not.EqualTo((12, 10)));
            Assert.That(PlacementCheck.Hazard(Zone, Zone.GetEntityCell(snake)), Is.False);
            Assert.That(camp.Site.Attempted, Is.False);

            NextTurn();
            Assert.That(camp.Site.Attempted, Is.True);
            Assert.That(camp.Site.Intercepted, Is.True);
            Assert.That(camp.Site.Attacker, Is.Null);
            Assert.That(CombatSystem.IsDeathHandled(snake), Is.True);
            Assert.That(Clock.IsRegistered(snake), Is.False);
            var corpse = Zone.GetReadOnlyEntities().Single(owner => owner.BlueprintName == "CreatureCorpse"
                && owner.GetProperty("SourceID") == snake.ID);
            Assert.That(Zone.GetEntityPosition(corpse), Is.EqualTo(contact));
            Assert.That(corpse.GetProperty("KillerID"), Is.EqualTo(camp.Guard.ID));
            Assert.That(camp.Box.GetPart<DestructiblePart>().HP, Is.EqualTo(boxHealth));
            Assert.That(camp.Box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(camp.Fish));
        }

        [TestCase("urqu:-1:s1", false, 32)]
        [TestCase("urqu:-1:s7", true, 32)]
        [TestCase("urqu:-1:s2", true, 15)]
        public void EmptyBoxWrongActorAndNormalPlayerPursuitNeverReserveABox(string snakeID, bool stocked, int playerX)
        {
            var camp = SetCamp(11, 13, stocked);
            var snake = EncounterSnake(snakeID, 14, 10);
            int boxHealth = camp.Box.GetPart<DestructiblePart>().HP;

            StartTurns(snake, playerX);

            Assert.That(camp.Site.Attacker, Is.Null);
            Assert.That(camp.Site.Attempted, Is.False);
            Assert.That(snake.GetPart<FieldSiteAttackerPart>()?.Site, Is.Null);
            Assert.That(camp.Box.GetPart<DestructiblePart>().HP, Is.EqualTo(boxHealth));
            if (playerX == 15)
                Assert.That(snake.GetPart<BrainPart>().Target, Is.SameAs(Actor));
        }

        [Test]
        public void ResolvedSiteAndSurvivingSnakeCannotClaimAgainEvenBesideAnotherFreshSite()
        {
            var first = SetCamp(11, 9, stocked: true);
            var second = SetCamp(17, 19, stocked: true);
            var snake = EncounterSnake("urqu:-1:s1", 12, 10);
            int initialHealth = first.Box.GetPart<DestructiblePart>().HP;

            StartTurns(snake, 32);
            Assert.That(first.Site.Attacker, Is.SameAs(snake));
            Assert.That(second.Site.Attacker, Is.Null);
            Assert.That(first.Box.GetPart<DestructiblePart>().HP, Is.EqualTo(initialHealth));

            NextTurn();
            Assert.That(first.Site.Attempted, Is.True);
            Assert.That(first.Site.Intercepted, Is.False);
            int struckHealth = first.Box.GetPart<DestructiblePart>().HP;
            Assert.That(struckHealth, Is.LessThan(initialHealth));
            Assert.That(CombatSystem.IsDeathHandled(snake), Is.False);
            Assert.That(first.Box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(first.Fish));

            Assert.True(Zone.MoveEntity(snake, 17, 9));
            var other = EncounterSnake("urqu:-1:s2", 10, 10);
            Clock.AddEntity(other);
            NextTurn();
            NextTurn();

            Assert.That(snake.GetPart<FieldSiteAttackerPart>()?.Site, Is.Null);
            Assert.That(first.Site.Attacker, Is.Null);
            Assert.That(first.Box.GetPart<DestructiblePart>().HP, Is.EqualTo(struckHealth));
            Assert.That(second.Site.Attacker, Is.Null);
            Assert.That(second.Site.Attempted, Is.False);
        }

        [Test]
        public void ReleasingAReservedFrameClearsTheEncounterAndReassignmentCannotRenewIt()
        {
            var camp = SetCamp(11, 13, stocked: true);
            var snake = EncounterSnake("urqu:-1:s0", 14, 10);
            StartTurns(snake, 32);
            Assert.That(camp.Site.Attacker, Is.SameAs(snake));

            Assert.True(Zone.MoveEntity(Actor, 12, 10));
            ChooseBoxAction(11, "ReleaseFieldGuard|");
            Assert.That(camp.Site.Defense, Is.Null);
            Assert.That(camp.Guard.GetPart<FieldSiteDefensePart>().Site, Is.Null);
            Assert.That(camp.Site.Attacker, Is.Null);
            Assert.That(snake.GetPart<FieldSiteAttackerPart>()?.Site, Is.Null);
            Assert.That(camp.Site.AttackerID, Is.EqualTo(snake.ID));
            Assert.That(camp.Site.Attempted, Is.False);

            ChooseBoxAction(11, "AssignFieldGuard|");
            Assert.That(camp.Box.GetPart<FieldSitePart>(), Is.SameAs(camp.Site));
            Assert.That(camp.Site.Defense, Is.SameAs(camp.Guard));
            Assert.That(camp.Guard.GetPart<FieldSiteDefensePart>().Site, Is.SameAs(camp.Box));
            Assert.True(Zone.MoveEntity(Actor, 32, 10));
            var other = EncounterSnake("urqu:-1:s1", 14, 9);
            Clock.AddEntity(other);
            NextTurn();
            NextTurn();

            Assert.That(other.GetPart<FieldSiteAttackerPart>()?.Site, Is.Null);
            Assert.That(camp.Site.Attacker, Is.Null);
            Assert.That(camp.Site.AttackerID, Is.EqualTo(snake.ID));
            Assert.That(camp.Site.Attempted, Is.False);
        }

        [Test]
        public void OrdinaryIdleHookCanConsumeATurnEvenWhenRegisteredAfterThePendingEncounter()
        {
            var camp = SetCamp(11, 13, stocked: true);
            var snake = EncounterSnake("urqu:-1:s0", 14, 10);
            StartTurns(snake, 32);
            Assert.That(camp.Site.Attacker, Is.SameAs(snake));
            var start = Zone.GetEntityPosition(snake);
            var routine = new ExistingIdleRoutine();
            snake.AddPart(routine);

            NextTurn();
            Assert.That(routine.Actions, Is.EqualTo(1));
            Assert.That(camp.Site.Attacker, Is.SameAs(snake));
            Assert.That(camp.Site.Attempted, Is.False);
            Assert.That(Zone.GetEntityPosition(snake), Is.EqualTo(start));

            Assert.True(snake.RemovePart(routine));
            NextTurn();
            Assert.That(Zone.GetEntityPosition(snake), Is.Not.EqualTo(start));
            Assert.That(camp.Site.Attempted, Is.False);
        }

        (Entity Box, Entity Guard, FieldSitePart Site, Entity Fish) SetCamp(int boxX, int guardX, bool stocked)
        {
            var box = SetDownEast("CampBox", boxX);
            Entity fish = stocked ? Carry("LakePerch") : null;
            if (fish != null) Assert.True(InventorySystem.PutInContainer(Actor, box, fish));
            var guard = SetDownEast("CampGuard", guardX);
            Assert.True(Zone.MoveEntity(Actor, boxX - 1, 10));
            ChooseBoxAction(boxX, "AssignFieldGuard|");
            var site = box.GetPart<FieldSitePart>();
            Assert.That(site?.Defense, Is.SameAs(guard));
            return (box, guard, site, fish);
        }

        void ChooseBoxAction(int x, string prefix)
        {
            var row = CellMenu(x, 10).Single(action => !action.IsDisabled
                && action.Command.StartsWith(prefix, StringComparison.Ordinal));
            Assert.True(ChooseRow(row, x, 10));
        }

        Entity SetDownEast(string blueprint, int x)
        {
            if (Zone.GetEntityPosition(Actor) != (x - 1, 10)) Assert.True(Zone.MoveEntity(Actor, x - 1, 10));
            var item = Carry(blueprint);
            Assert.True(Act(item, Choice(item, "SetDown|", row => row.Display.StartsWith("set down east", StringComparison.Ordinal))));
            Assert.That(Zone.GetEntityPosition(item), Is.EqualTo((x, 10)));
            return item;
        }

        Entity EncounterSnake(string id, int x, int y)
        {
            var snake = Factory.CreateEntity("SariSnake");
            snake.ID = id;
            Assert.True(Zone.AddEntity(snake, x, y));
            var brain = snake.GetPart<BrainPart>();
            brain.CurrentZone = Zone;
            brain.Rng = new Random(65);
            brain.PersonalEnemies.Add(Actor);
            Assert.That(snake.GetPart<FieldSiteAttackerPart>(), Is.Null);
            return snake;
        }

        void StartTurns(Entity snake, int playerX)
        {
            Assert.True(Zone.MoveEntity(Actor, playerX, 10));
            Clock.AddEntity(snake);
            Clock.AddEntity(Actor);
            Assert.That(Clock.ProcessUntilPlayerTurn(), Is.SameAs(Actor));
        }

        void NextTurn()
        {
            Clock.EndTurn(Actor, Zone);
            Assert.That(Clock.ProcessUntilPlayerTurn(), Is.SameAs(Actor));
        }

        public sealed class ExistingIdleRoutine : Part
        {
            public int Actions;

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != AIBoredEvent.ID) return true;
                Actions++;
                e.Handled = true;
                return false;
            }
        }
    }
}
