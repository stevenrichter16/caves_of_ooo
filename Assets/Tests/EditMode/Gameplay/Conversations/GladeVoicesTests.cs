using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    // The people of Gleaners' Well speak, and speak from what has happened there:
    // a neighbour's death, a raider in view, and the state of the well they keep.
    public sealed class GladeVoicesTests : FiftyWorldFixture
    {
        private HaulingContentScope content;
        private Entity steward, warden, villager, well;

        [SetUp]
        public void SetUpGlade()
        {
            content = new HaulingContentScope();
            content.Seed(64);
            Clock = new TurnManager();
            MessageLog.TickProvider = () => Clock.TickCount;
            ConversationLoader.LoadAll();
            var manager = OverworldZoneManager.CreateDetached(content.Factory, 64, true);
            Zone = manager.GetZone(ReferenceGladePlan.ZoneID);
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            steward = One("GleanersWellSteward");
            warden = One("Warden");
            villager = One("Villager");
            well = Zone.GetReadOnlyEntities().Single(e => e.GetProperty(GleanersDistrict.RoleKey) == "well");
            Actor = content.Factory.CreateEntity("Player");
            var here = Zone.GetEntityCell(steward);
            var beside = Enumerable.Range(0, 9).Select(i => Zone.GetCell(here.X + i % 3 - 1, here.Y + i / 3 - 1))
                .First(c => c != here && !c.BlocksMovement());
            Assert.True(Zone.AddEntity(Actor, beside.X, beside.Y));
        }

        [TearDown]
        public void TearDownGlade()
        {
            ConversationManager.EndConversation();
            content?.Dispose();
        }

        private Entity One(string blueprint) => Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == blueprint);
        private Entity[] Raiders() => Zone.GetReadOnlyEntities()
            .Where(e => e.HasTag("Creature") && e.GetTag("Faction") == "OutlandRaiders").ToArray();
        private void ClearRaiders() { foreach (var r in Raiders()) Assert.True(Zone.RemoveEntity(r)); }
        private static string PersonalName(Entity e) => e.GetProperty("LocalPersonalName", e.GetDisplayName());

        private string Greet(Entity speaker)
        {
            ConversationManager.EndConversation();
            Assert.True(ConversationManager.StartConversation(speaker, Actor), speaker.BlueprintName + " should talk");
            return ConversationManager.CurrentText;
        }
        private string Ask(string label)
        {
            int i = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Text.Contains(label));
            Assert.GreaterOrEqual(i, 0, "no choice: " + label + " in " + string.Join(" / ", ConversationManager.VisibleChoices.Select(c => c.Text)));
            Assert.True(ConversationManager.SelectChoice(i));
            return ConversationManager.CurrentText;
        }
        private bool Offers(string label) => ConversationManager.VisibleChoices.Any(c => c.Text.Contains(label));

        [Test]
        public void StewardCanBeSpokenToAndNamesThePlace()
        {
            ClearRaiders();
            Greet(steward);
            string place = Ask("What is this place?");
            StringAssert.Contains(ReferenceGladePlan.PlaceName, place);
            StringAssert.Contains("Sill", place);
        }

        [Test]
        public void WardenNamesThePlace()
        {
            ClearRaiders();
            Greet(warden);
            StringAssert.Contains(ReferenceGladePlan.PlaceName, Ask("What is this place?"));
        }

        // The clay in the steward's hands is held for the well, never shop stock.
        [Test]
        public void StewardNeverOffersTheReservedClayForTrade()
        {
            Assert.IsNotEmpty(steward.GetPart<InventoryPart>().Objects);
            Assert.False(ConversationManager.CanTrade(steward));
            Greet(steward);
            Assert.False(Offers("trade"));
        }

        [Test]
        public void ResidentsRememberANeighbourByNameEvenWithoutTheBody()
        {
            string name = PersonalName(villager);
            CombatSystem.HandleDeath(villager, Raiders()[0], Zone);
            ClearRaiders();
            foreach (var corpse in Zone.GetReadOnlyEntities().Where(e => e.HasTag("Corpse")).ToArray()) Zone.RemoveEntity(corpse);
            StringAssert.Contains(name, Greet(steward));
            StringAssert.Contains(name, Ask("What happened"));
            StringAssert.Contains(name, Greet(warden));
        }

        // Counter-checks: no death, and a raider's death, are not a neighbour's loss.
        [TestCase(false)]
        [TestCase(true)]
        public void NoNeighbourLostMeansNoMourning(bool raiderDies)
        {
            if (raiderDies) CombatSystem.HandleDeath(Raiders()[0], warden, Zone);
            ClearRaiders();
            StringAssert.DoesNotContain("is dead", Greet(steward));
            Assert.False(Offers("What happened"));
            StringAssert.DoesNotContain("too slow", Greet(warden));
        }

        // Nobody consoles the person who did it.
        [Test]
        public void TheKillerIsNotConsoled()
        {
            CombatSystem.HandleDeath(villager, Actor, Zone);
            ClearRaiders();
            string told = GladeVoices.Describe(steward, Actor, "GleanersWellSteward_1", "Loss", "x");
            StringAssert.Contains("You", told);
            StringAssert.DoesNotContain("close enough", told);
        }

        [Test]
        public void ALaterRaidDoesNotEarnTheKillerConsolation()
        {
            string name = PersonalName(villager);
            CombatSystem.HandleDeath(villager, Actor, Zone);
            CombatSystem.HandleDeath(warden, Raiders()[0], Zone);
            string told = GladeVoices.Describe(steward, Actor, "GleanersWellSteward_1", "Loss", "x");
            StringAssert.Contains(name, told);
            StringAssert.DoesNotContain("close enough", told);
        }

        [Test]
        public void StewardWarnsOnlyOfARaiderInView()
        {
            var raider = Raiders()[0];
            ClearRaiders();
            StringAssert.DoesNotContain("marlback", Greet(steward));
            var at = Zone.GetEntityCell(steward);
            var near = Enumerable.Range(1, 6).SelectMany(d => new[] { Zone.GetCell(at.X, at.Y + d), Zone.GetCell(at.X - d, at.Y) })
                .First(c => c != null && !c.BlocksMovement() && c.Occupants.All(o => o != Actor)
                    && AIHelpers.HasLineOfSight(Zone, at.X, at.Y, c.X, c.Y));
            Assert.True(Zone.AddEntity(raider, near.X, near.Y));
            StringAssert.Contains("marlback", Greet(steward));
        }

        // A fight carries past sight; a raider merely lurking out there does not.
        [TestCase(true)]
        [TestCase(false)]
        public void StewardHearsAFightBeyondSight(bool atBlows)
        {
            var raider = Raiders()[0];
            ClearRaiders();
            var at = Zone.GetEntityCell(steward);
            var pair = Enumerable.Range(11, 8).SelectMany(d => Enumerable.Range(-9, 19).Select(dx => (d, dx)))
                .Select(p => (a: Zone.GetCell(at.X + p.dx, at.Y + p.d), b: Zone.GetCell(at.X + p.dx + 1, at.Y + p.d)))
                .First(p => p.a != null && p.b != null && !p.a.BlocksMovement() && !p.b.BlocksMovement());
            Assert.True(Zone.AddEntity(raider, pair.a.X, pair.a.Y));
            Assert.True(Zone.MoveEntity(villager, pair.b.X, pair.b.Y));
            raider.GetPart<BrainPart>().Target = atBlows ? villager : null;
            Assert.AreEqual(atBlows, Greet(steward).Contains("Can't you hear it?"));
        }

        [Test]
        public void StewardSpeaksToTheWellsActualStateAndWhoMendedIt()
        {
            ClearRaiders();
            StringAssert.Contains("split", Greet(steward));
            StringAssert.Contains("fire clay", Ask("What does the well need?"));
            var repair = well.GetPart<RepairablePart>();
            repair.Repaired = true;
            string byNobodyKnown = Greet(steward);
            StringAssert.DoesNotContain("split", byNobodyKnown);
            StringAssert.DoesNotContain("your work", byNobodyKnown);
            repair.RepairedBy = Actor;
            StringAssert.Contains("your work", Greet(steward));
        }

        [Test]
        public void SpeakingChangesNothing()
        {
            ClearRaiders();
            int owners = Zone.GetReadOnlyEntities().Count();
            int held = steward.GetPart<InventoryPart>().Objects.Count;
            Greet(steward); Ask("What is this place?"); Greet(warden);
            Assert.AreEqual(owners, Zone.GetReadOnlyEntities().Count());
            Assert.AreEqual(held, steward.GetPart<InventoryPart>().Objects.Count);
        }

        [Test]
        public void LossElsewhereIsNotTheGladesLoss()
        {
            var field = new Zone("Overworld.4.4.0");
            var other = content.Factory.CreateEntity("Villager");
            var bystander = content.Factory.CreateEntity("Warden");
            Assert.True(field.AddEntity(other, 10, 10)); Assert.True(field.AddEntity(bystander, 11, 10));
            CombatSystem.HandleDeath(other, null, field);
            Assert.IsNull(GladeVoices.Loss(bystander));
            Assert.IsNull(GladeVoices.Loss(steward));
        }

        [Test]
        public void GladeWorkersShowTheirRealHealth()
        {
            foreach (string blueprint in new[] { "GleanersWellSteward", "GleanersPorter" })
            {
                var hp = content.Factory.CreateEntity(blueprint).GetStat("Hitpoints");
                Assert.AreEqual(hp.BaseValue, hp.Max, blueprint);
            }
        }
    }
}
