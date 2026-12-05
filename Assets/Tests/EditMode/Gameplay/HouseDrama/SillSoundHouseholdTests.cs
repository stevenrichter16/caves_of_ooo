using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SillSoundHouseholdTests
    {
        private HotbarSaveFixture scope;
        private Zone town;
        private Entity player, theron, sael, scribe;
        private EntityFactory factory;

        [SetUp]
        public void SetUp()
        {
            scope = new HotbarSaveFixture(false, false);
            factory = GrovelandsCompositionTests.Factory();
            var manager = OverworldZoneManager.CreateDetached(factory, 65, true);
            town = new Zone(WorldMap.StartingZoneID);
            manager.SetActiveZone(town);
            SettlementRuntime.ActiveZone = town;
            ConversationLoader.LoadAll();
            NarrativeStatePart.Current = new NarrativeStatePart();
            player = Place("Player", 6, 6);
            StoryletPart.LocalPlayer = player;
            theron = HouseholdMember("Elder", "theron", "DiminishedHead", 6, 5);
            sael = HouseholdMember("Scribe", "sael", "SilencedHelper", 5, 6);
            scribe = Place("Scribe", 7, 6);
            scribe.Properties["LocalCulture"] = "Villagers";
            scribe.Properties["LocalRole"] = "scribe";
            scribe.Properties["LocalPersonalName"] = "Kesset Lowbank";
            scribe.Properties["SettlementId"] = town.ZoneID;
            scribe.GetPart<ConversationPart>().ConversationID = "Scribe_1";
        }

        [TearDown]
        public void TearDown()
        {
            ConversationManager.EndConversation();
            scope.Dispose();
        }

        private Entity Place(string blueprint, int x, int y)
        {
            var entity = factory.CreateEntity(blueprint);
            Assert.True(town.AddEntity(entity, x, y));
            return entity;
        }

        private Entity HouseholdMember(string blueprint, string name, string role, int x, int y)
        {
            var actor = Place(blueprint, x, y);
            actor.AddPart(new HouseDramaPart { DramaID = "Vex", NpcRole = role, NpcId = name });
            actor.GetPart<ConversationPart>().ConversationID = "Drama_Vex_" + role;
            var brain = actor.GetPart<BrainPart>();
            brain.CurrentZone = town;
            brain.Staying = true;
            brain.StartingCellX = x;
            brain.StartingCellY = y;
            return actor;
        }

        private void Chat(Entity speaker)
        {
            ConversationManager.EndConversation();
            Assert.True(ConversationManager.StartConversation(speaker, player));
        }

        private static int Row(string topic) => ConversationManager.VisibleChoices.ToList().FindIndex(
            row => row.GetAction("SillSoundDialogue") == topic);

        private static void Choose(string topic)
        {
            int row = Row(topic);
            Assert.GreaterOrEqual(row, 0, topic);
            Assert.True(ConversationManager.SelectChoice(row));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CorroboratedLegacyElderAndScribeKeepTheirHouseBusinessAndReferOnly(bool visitElder)
        {
            var speaker = visitElder ? theron : sael;
            Chat(speaker);
            Assert.AreEqual(-1, Row("house-referral"));
            NarrativeStatePart.Current.SetFact("sill_sari_heard", 1);
            ConversationManager.RefreshVisibleChoices();
            Assert.True(ConversationManager.VisibleChoices.Any(row => row.Target == (visitElder ? "CraftExplain" : "Deflects")));
            Choose("house-referral");
            Assert.That(ConversationManager.CurrentText, Does.Contain("Kesset Lowbank").And.Contain("I can see the scribe"));
            Assert.That(ConversationManager.CurrentText, Does.Not.Contain("axe"));
            Assert.True(SillSoundAccount.CanBegin(player));
            Assert.AreEqual(-1, Row("report"));
            Assert.AreEqual(-1, Row("file"));
        }

        [Test]
        public void ATravellerCanAskForTheOriginalLedgerAfterTheTownFactIsGone()
        {
            NarrativeStatePart.Current.SetFact("sill_sari_heard", 1);
            Chat(scribe);
            Choose("offer");
            Choose("begin");
            NarrativeStatePart.Current.ClearFact("sill_sari_heard");
            Chat(theron);
            Choose("house-referral");
            Assert.True(SillSoundAccount.IsOpenFor(player, scribe));
            Assert.False(SillSoundAccount.IsOpenFor(player, theron));
            Assert.IsEmpty(SillSoundAccount.Observation(player));
        }

        [Test]
        public void ForeignTravellingOrUncorroboratedElderCannotRedirectTheTraveller()
        {
            NarrativeStatePart.Current.SetFact("sill_sari_heard", 1);
            Chat(theron);
            int shown = Row("house-referral");
            Assert.GreaterOrEqual(shown, 0);
            theron.GetPart<BrainPart>().PartyLeader = player;
            Assert.True(ConversationManager.SelectChoice(shown));
            Assert.AreEqual("Start", ConversationManager.CurrentNode.ID);
            Assert.AreEqual(-1, Row("house-referral"));

            theron.GetPart<BrainPart>().PartyLeader = null;
            theron.Properties["HouseDramaHomeZone"] = "Overworld.7.8.0";
            ConversationManager.RefreshVisibleChoices();
            Assert.AreEqual(-1, Row("house-referral"));
            theron.Properties.Remove("HouseDramaHomeZone");
            Assert.True(town.RemoveEntity(sael));
            ConversationManager.RefreshVisibleChoices();
            Assert.AreEqual(-1, Row("house-referral"));

            theron.Properties["HouseDramaHomeZone"] = town.ZoneID;
            Chat(theron);
            Assert.GreaterOrEqual(Row("house-referral"), 0, "A resident with a saved home needs no legacy reconstruction.");
            Assert.True(town.RemoveEntity(scribe));
            Assert.True(ConversationManager.SelectChoice(Row("house-referral")));
            Assert.AreEqual(-1, Row("house-referral"));
            Assert.AreEqual("Start", ConversationManager.CurrentNode.ID);
        }
    }
}
