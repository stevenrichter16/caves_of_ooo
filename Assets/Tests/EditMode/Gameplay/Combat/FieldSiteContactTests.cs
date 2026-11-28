using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class FieldSiteContactTests : FiftyWorldFixture
    {
        private const string SiteType = "CavesOfOoo.Core.FieldSitePart";
        private const string AttackerType = "CavesOfOoo.Core.FieldSiteAttackerPart";
        private const string DefenseType = "CavesOfOoo.Core.FieldSiteDefensePart";
        private OverworldZoneManager manager;
        private Entity box, defense, snake, fish;
        private Part site;
        private StrikeProbe strikes;
        private EntityFactory oldCorpseFactory;

        [SetUp]
        public void SetUpContact()
        {
            oldCorpseFactory = CorpsePart.Factory;
            CorpsePart.Factory = Factory;
            Zone.RemoveEntity(Actor);
            Zone = new Zone("Overworld.2.5.0");
            manager = OverworldZoneManager.CreateDetached(Factory, 65, true);
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;

            for (int x = 8; x <= 31; x++)
                for (int y = 8; y <= 14; y++)
                {
                    Place("TepuiStone", x, y);
                    var cell = Zone.GetCell(x, y);
                    cell.IsVisible = cell.Explored = true;
                }

            Assert.That(Zone.AddEntity(Actor, 11, 11), Is.True);
            defense = Carry("CampBench");
            SetDownEast(defense);
            Assert.That(Zone.MoveEntity(Actor, 10, 10), Is.True);
            box = Carry("CampBox");
            SetDownEast(box);
            fish = Carry("LakePerch");
            Assert.That(InventorySystem.PutInContainer(Actor, box, fish), Is.True);
            Assert.That(fish.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            strikes = new StrikeProbe();
            box.AddPart(strikes);
        }

        [TearDown]
        public void RestoreCorpseFactory() => CorpsePart.Factory = oldCorpseFactory;

        [TestCase(5)]
        [TestCase(6)]
        public void ScheduledContactResolvesOnceThroughTheNativeStrikeOrDeath(int strength)
        {
            snake = PlaceSnake(12, 10);
            BindSite(snake, strength);
            var deaths = new DeathProbe();
            snake.AddPart(deaths);
            int boxHealth = BoxHealth;
            int ownerExperience = Actor.GetStatValue("Experience");
            bool defended = strength == 6;

            RunContactTurn(snake);

            Assert.That(Get<bool>(site, "Attempted"), Is.True);
            Assert.That(Get<bool>(site, "Intercepted"), Is.EqualTo(defended));
            Assert.That(Get<Entity>(site, "Attacker"), Is.Null);
            Assert.That(strikes.Count, Is.EqualTo(defended ? 0 : 1));
            Assert.That(deaths.Count, Is.EqualTo(defended ? 1 : 0));
            Assert.That(CombatSystem.IsDeathHandled(snake), Is.EqualTo(defended));
            Assert.That(Clock.IsRegistered(snake), Is.EqualTo(!defended));
            Assert.That(CorpsesFor(snake.ID), Has.Length.EqualTo(defended ? 1 : 0));
            if (defended)
            {
                Assert.That(BoxHealth, Is.EqualTo(boxHealth));
                var corpse = CorpsesFor(snake.ID).Single();
                Assert.That(corpse.GetProperty("KillerID"), Is.EqualTo(defense.ID));
                Assert.That(Zone.GetEntityPosition(corpse), Is.EqualTo((12, 10)));
            }
            else
            {
                Assert.That(BoxHealth, Is.LessThan(boxHealth));
                Assert.That(strikes.Source, Is.SameAs(snake));
                Assert.That(Zone.GetEntityPosition(snake), Is.EqualTo((12, 10)));
            }
            Assert.That(Actor.GetStatValue("Experience"), Is.EqualTo(ownerExperience));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(fish));

            int after = BoxHealth;
            Clock.EndTurn(Actor, Zone);
            Assert.That(Clock.ProcessUntilPlayerTurn(), Is.SameAs(Actor));
            Assert.That(BoxHealth, Is.EqualTo(after));
            Assert.That(strikes.Count, Is.EqualTo(defended ? 0 : 1));
            Assert.That(deaths.Count, Is.EqualTo(defended ? 1 : 0));
            Assert.That(CorpsesFor(snake.ID), Has.Length.EqualTo(defended ? 1 : 0));
        }

        [Test]
        public void ASeparateScheduledStepApproachesBeforeTheBite()
        {
            snake = PlaceSnake(13, 10);
            BindSite(snake, 6);
            int before = BoxHealth;

            RunContactTurn(snake);

            Assert.That(Zone.GetEntityPosition(snake), Is.EqualTo((12, 10)));
            AssertNoContact(before, snake);

            Clock.EndTurn(Actor, Zone);
            Assert.That(Clock.ProcessUntilPlayerTurn(), Is.SameAs(Actor));

            Assert.That(Get<bool>(site, "Attempted"), Is.True);
            Assert.That(Get<bool>(site, "Intercepted"), Is.True);
            Assert.That(BoxHealth, Is.EqualTo(before));
            Assert.That(strikes.Count, Is.Zero);
            Assert.That(Zone.GetEntityPosition(CorpsesFor(snake.ID).Single()), Is.EqualTo((12, 10)));
        }

        [Test]
        public void AnotherLiveSnakeCannotUseTheAssignedActorsContact()
        {
            snake = PlaceSnake(17, 12);
            BindSite(snake, 6);
            var other = PlaceSnake(12, 10);
            AddPart(other, AttackerType, ("Site", box));
            int before = BoxHealth;

            RunContactTurn(other);

            AssertNoContact(before, other);
            Assert.That(CombatSystem.IsDeathHandled(snake), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MovedOrReinstalledBoxCannotReuseAnOldContact(bool reinstall)
        {
            snake = PlaceSnake(12, 10);
            BindSite(snake, 6);
            int before = BoxHealth;
            if (reinstall)
            {
                string marker = box.GetPart<InstallationMarkerPart>().InstallationId;
                int priorSetTick = box.GetPart<PackableFixturePart>().SetTick;
                Assert.That(Act(box, Choice(box, "TakeUp|")), Is.True);
                Clock.AdvanceClock(1);
                SetDownEast(box);
                Assert.That(box.GetPart<InstallationMarkerPart>().InstallationId, Is.EqualTo(marker));
                Assert.That(box.GetPart<PackableFixturePart>().SetTick, Is.GreaterThan(priorSetTick));
            }
            else
                Assert.That(Zone.MoveEntity(box, 11, 9), Is.True);

            RunContactTurn(snake);

            AssertNoContact(before, snake);
        }

        [Test]
        public void ReadingTheSiteAndAnUnscheduledIdleEventCannotResolveContact()
        {
            snake = PlaceSnake(12, 10);
            BindSite(snake, 6);
            int before = BoxHealth;
            int tick = Clock.TickCount;

            for (int read = 0; read < 2; read++)
            {
                box.GetPart<ExaminablePart>().BuildWorldExamineLine(Zone, Zone.GetEntityCell(box), Actor);
                CellMenu(11, 10);
            }
            Assert.That(Zone.MoveEntity(Actor, 27, 10), Is.True);
            AIBoredEvent.Check(snake);

            Assert.That(Clock.TickCount, Is.EqualTo(tick));
            AssertNoContact(before, snake);
        }

        [Test]
        public void SaveRoundTripRetainsTheOneResolvedContactAndItsCorpse()
        {
            snake = PlaceSnake(12, 10);
            BindSite(snake, 6);
            RunContactTurn(snake);
            var session = GameSessionState.Capture(Guid.NewGuid().ToString("N"), "field-site-contact", manager, Clock, Actor);
            using var stream = new MemoryStream();
            session.Save(new SaveWriter(stream));
            stream.Position = 0;
            var restored = GameSessionState.Load(new SaveReader(stream, Factory));
            Zone = restored.ZoneManager.ActiveZone;
            Clock = restored.TurnManager;
            Actor = restored.Player;
            SettlementRuntime.ActiveZone = Zone;
            var restoredBox = Zone.GetReadOnlyEntities().Single(entity => entity.ID == box.ID);
            var restoredSite = restoredBox.Parts.Single(part => part.GetType().FullName == SiteType);
            Assert.That(Get<bool>(restoredSite, "Attempted"), Is.True);
            Assert.That(Get<bool>(restoredSite, "Intercepted"), Is.True);
            Assert.That(Get<Entity>(restoredSite, "Attacker"), Is.Null);
            Assert.That(Get<Entity>(restoredSite, "SiteOwner"), Is.SameAs(Actor));
            Assert.That(Get<Entity>(restoredSite, "GroundAnchor"), Is.SameAs(
                Zone.GetEntityCell(restoredBox).Objects.Single(entity => entity.HasTag("Terrain"))));
            Assert.That(restoredBox.GetPart<ContainerPart>().Contents.Single().ID, Is.EqualTo(fish.ID));
            var corpse = CorpsesFor(snake.ID).Single();

            Clock.EndTurn(Actor, Zone);
            Assert.That(Clock.ProcessUntilPlayerTurn(), Is.SameAs(Actor));

            Assert.That(CorpsesFor(snake.ID).Single(), Is.SameAs(corpse));
            Assert.That(Zone.GetReadOnlyEntities().Any(entity => entity.ID == snake.ID), Is.False);
        }

        private int BoxHealth => box.GetPart<DestructiblePart>().HP;

        private void SetDownEast(Entity fixture)
        {
            string command = Choice(fixture, "SetDown|", row => row.Display.StartsWith("set down east", StringComparison.Ordinal));
            Assert.That(Act(fixture, command), Is.True);
            Assert.That(HeldFixtureActions.IsPlayerHeld(fixture), Is.True);
        }

        private Entity PlaceSnake(int x, int y)
        {
            var actor = Place("SariSnake", x, y);
            var brain = actor.GetPart<BrainPart>();
            brain.CurrentZone = Zone;
            brain.Rng = new System.Random(65);
            brain.SetPersonallyHostile(Actor, alertAllies: false);
            brain.Target = null;
            Assert.That(FactionManager.IsHostile(actor, Actor), Is.True);
            return actor;
        }

        private void BindSite(Entity attacker, int strength)
        {
            var ground = Zone.GetEntityCell(box).Objects.Single(entity => entity.HasTag("Terrain"));
            site = AddPart(box, SiteType, ("SiteOwner", Actor), ("Defense", defense), ("Attacker", attacker),
                ("GroundAnchor", ground), ("AttackerID", attacker.ID),
                ("InstallationID", box.GetPart<InstallationMarkerPart>().InstallationId),
                ("SetTick", box.GetPart<PackableFixturePart>().SetTick));
            AddPart(defense, DefenseType, ("Site", box), ("Strength", strength));
            AddPart(attacker, AttackerType, ("Site", box));
        }

        private void RunContactTurn(Entity attacker)
        {
            Assert.That(Zone.MoveEntity(Actor, 27, 10), Is.True);
            Clock.AddEntity(attacker);
            Clock.AddEntity(Actor);
            Assert.That(Clock.ProcessUntilPlayerTurn(), Is.SameAs(Actor));
            Assert.That(Clock.WaitingForInput, Is.True);
        }

        private Entity[] CorpsesFor(string attackerId) => Zone.GetReadOnlyEntities()
            .Where(entity => entity.BlueprintName == "CreatureCorpse" && entity.GetProperty("SourceID") == attackerId).ToArray();

        private void AssertNoContact(int before, Entity attacker)
        {
            Assert.That(BoxHealth, Is.EqualTo(before));
            Assert.That(strikes.Count, Is.Zero);
            Assert.That(Get<bool>(site, "Attempted"), Is.False);
            Assert.That(Get<bool>(site, "Intercepted"), Is.False);
            Assert.That(CombatSystem.IsDeathHandled(attacker), Is.False);
        }

        private static Part AddPart(Entity entity, string name, params (string name, object value)[] fields)
        {
            var type = typeof(Part).Assembly.GetType(name);
            Assert.That(type, Is.Not.Null, $"The runtime contact policy must provide {name}.");
            var part = (Part)Activator.CreateInstance(type, nonPublic: true);
            foreach (var (field, value) in fields)
                Field(part, field).SetValue(part, value);
            entity.AddPart(part);
            return part;
        }

        private static FieldInfo Field(Part part, string name)
        {
            var field = part.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Missing saved field {name} on {part.GetType().Name}.");
            return field;
        }

        private static T Get<T>(Part part, string name) => (T)Field(part, name).GetValue(part);

        public sealed class StrikeProbe : Part
        {
            public int Count;
            public Entity Source;

            public override bool HandleEvent(GameEvent gameEvent)
            {
                if (gameEvent.ID == "TakeDamage")
                {
                    Count++;
                    Source = gameEvent.GetParameter<Entity>("Source");
                }
                return true;
            }
        }

        public sealed class DeathProbe : Part
        {
            public int Count;

            public override bool HandleEvent(GameEvent gameEvent)
            {
                if (gameEvent.ID == "Died")
                    Count++;
                return true;
            }
        }
    }
}
