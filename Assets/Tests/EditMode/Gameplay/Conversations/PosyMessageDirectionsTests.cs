using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public class PosyMessageDirectionsTests
    {
        const string Posy = "Overworld.5.9.0", Quest = "MessageForHermit";
        const string Sender = "Who wanted to send a message to the hermit?";
        const string ToHermit = "Where would I look for the hermit?", FromBaker = "Where would I look for him?";
        const string Return = "Where would I find the baker again?";
        HotbarSaveFixture scope;
        EntityFactory factory;
        OverworldZoneManager manager;
        Zone town;
        Entity player, elder, baker, hermit, well;

        [OneTimeSetUp]
        public void Load()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            ConversationLoader.LoadAll();
            StoryletRegistry.LoadAll();
            HouseDramaLoader.LoadAll();
        }

        [SetUp]
        public void AtPosy()
        {
            scope = new HotbarSaveFixture(false, false);
            manager = OverworldZoneManager.CreateDetached(factory, 137);
            town = new Zone(Posy);
            manager.SetActiveZone(town);
            SettlementRuntime.ActiveZone = town;
            player = factory.CreateEntity("Player");
            StoryletPart.Current = new StoryletPart();
            StoryletPart.LocalPlayer = player;
            NarrativeStatePart.Current = new NarrativeStatePart();
            Assert.True(town.AddEntity(player, 10, 11));
            elder = Resident("Elder", 10, 10);
            baker = Role(true, 65, 8);
            hermit = Role(false, 25, 12);
            well = factory.CreateEntity("Well");
            Assert.True(town.AddEntity(well, 40, 12));
        }

        [TearDown]
        public void Leave()
        {
            ConversationManager.EndConversation();
            scope?.Dispose();
        }

        Entity Resident(string blueprint, int x, int y)
        {
            var actor = factory.CreateEntity(blueprint);
            actor.Properties["SettlementId"] = Posy;
            Assert.True(town.AddEntity(actor, x, y));
            actor.GetPart<BrainPart>().CurrentZone = town;
            return actor;
        }

        Entity Role(bool giver, int x, int y)
        {
            var actor = Resident("Villager", x, y);
            actor.GetPart<ConversationPart>().ConversationID = giver ? "Baker_Quest" : "Hermit_Quest";
            actor.GetPart<RenderPart>().RenderString = giver ? "b" : "h";
            if (giver) actor.AddPart(new QuestBeaconPart { Quest = Quest });
            actor.GetPart<BrainPart>().Stay(x, y);
            town.GetCell(x, y).IsInterior = true;
            return actor;
        }

        void HearLead()
        {
            var origin = new Zone("Overworld.4.9.0");
            manager.SetActiveZone(origin);
            var scribe = factory.CreateEntity("Scribe");
            var traveler = factory.CreateEntity("Player");
            Assert.True(origin.AddEntity(scribe, 10, 10));
            Assert.True(origin.AddEntity(traveler, 11, 10));
            Assert.IsNull(RegionalGuidance.TryRemember(origin, scribe, traveler, Posy));
            // Ordinary saved player properties restore independently of the speaker and source map.
            foreach (var note in traveler.Properties.Where(p => p.Key.StartsWith("RegionalTravelNote:")))
                player.Properties[note.Key] = note.Value;
            manager.SetActiveZone(town);
        }

        int Row(string text) => ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Text == text);
        void Pick(string text)
        {
            int row = Row(text);
            Assert.That(row, Is.GreaterThanOrEqualTo(0), text);
            Assert.True(ConversationManager.SelectChoice(row));
        }

        void Chat(Entity person)
        {
            ConversationManager.EndConversation();
            Assert.True(town.RemoveEntity(player));
            var at = town.GetEntityCell(person);
            Assert.True(town.AddEntity(player, at.X, at.Y + 1));
            Assert.True(ConversationManager.StartConversation(person, player));
        }

        void Accept()
        {
            Chat(baker);
            Pick(ConversationManager.VisibleChoices.Single(c => c.Text.StartsWith("[Accept]")).Text);
        }

        [TestCase("Elder")] [TestCase("Innkeeper")] [TestCase("Scribe")] [TestCase("House")]
        public void RememberedOfferCanBeAskedAboutWithoutTakingIt(string role)
        {
            var local = role == "Elder" ? elder : Resident(role == "House" ? "Merchant" : role, 15, 15);
            if (role == "House")
            {
                local.Properties.Remove("SettlementId");
                local.Properties["HouseDramaHomeZone"] = Posy;
                local.AddPart(new HouseDramaPart { DramaID = "Vex", NpcRole = "NamedAntagonist", NpcId = "kess" });
                local.GetPart<ConversationPart>().ConversationID = "Drama_Vex_NamedAntagonist";
            }
            Chat(local);
            Assert.AreEqual(-1, Row(Sender));
            HearLead();
            Chat(local);
            var notes = RegionalTravelNotes.Read(player).ToArray();
            int zones = manager.CachedZoneCount, money = TradeSystem.GetDrams(player);
            Assert.That(Row(Sender), Is.InRange(0, 1), "The remembered lead belongs on the first page.");
            Pick(Sender);
            Assert.That(ConversationManager.CurrentText, Does.Contain("baker wanted to send it").And.Contain("east of the well"));
            Assert.AreEqual(-1, Row(Sender));
            Pick("Thank you.");
            Assert.AreEqual("Start", ConversationManager.CurrentNode.ID);
            Assert.False(StoryletPart.Current.IsQuestActive(Quest));
            Assert.AreEqual(0, NarrativeStatePart.Current.GetFact("hermit_message_delivered"));
            Assert.AreEqual(money, TradeSystem.GetDrams(player));
            Assert.AreEqual(zones, manager.CachedZoneCount);
            CollectionAssert.AreEqual(notes, RegionalTravelNotes.Read(player));
        }

        [Test]
        public void BakerCanGiveDirectionsBeforeAndAfterAcceptanceWithoutReplayingEitherChoice()
        {
            Chat(baker);
            Pick(FromBaker);
            Assert.That(ConversationManager.CurrentText, Does.Contain("houses west of the well"));
            Pick("Thank you.");
            Pick(ConversationManager.VisibleChoices.Single(c => c.Target == "Words").Text);
            Pick(FromBaker);
            Pick("Thank you.");
            Assert.AreEqual("Words", ConversationManager.CurrentNode.ID);
            Assert.IsNull(StoryletPart.Current.GetClosure(Quest));
            Accept();
            Pick(FromBaker);
            Pick("Thank you.");
            Assert.AreEqual("Accepted", ConversationManager.CurrentNode.ID);
            Chat(baker);
            Pick(ConversationManager.VisibleChoices.Single(c => c.Target == "Waiting").Text);
            Pick(FromBaker);
            Pick("Thank you.");
            Assert.AreEqual("Waiting", ConversationManager.CurrentNode.ID);
            Assert.AreEqual(0, StoryletPart.Current.GetQuestState(Quest).CurrentStageIndex);
            Assert.AreEqual(0, NarrativeStatePart.Current.GetFact("hermit_message_delivered"));
        }

        [Test]
        public void EyeWitnessSeesThePersonWhileHiddenPositionsOnlyYieldUsualHouses()
        {
            Accept();
            Chat(elder);
            Assert.True(town.MoveEntity(hermit, 12, 10));
            Pick(ToHermit);
            Assert.That(ConversationManager.CurrentText, Does.Contain("I can see the hermit east of me"));
            Pick("Thank you.");
            Assert.True(town.MoveEntity(hermit, 75, 10));
            Pick(ToHermit);
            Assert.That(ConversationManager.CurrentText, Does.Contain("houses west of the well"));
            Pick("Thank you.");
            Assert.True(town.RemoveEntity(well));
            Pick(ToHermit);
            Assert.That(ConversationManager.CurrentText, Does.Contain("west part of the village").And.Not.Contain("well"));
            Pick("Thank you.");
            hermit.GetPart<BrainPart>().Staying = false;
            Pick(ToHermit);
            Assert.That(ConversationManager.CurrentText, Does.Contain("couldn't tell you where"));
        }

        [Test]
        public void SpokenReleaseAndDeliveredReportLeadBackWithoutStartingOrSettlingTheAccount()
        {
            Accept();
            Chat(baker);
            Pick(ConversationManager.VisibleChoices.Single(c => c.Target == "Released").Text);
            Chat(elder);
            Pick(Return);
            Assert.AreEqual(ClosureState.Refused, StoryletPart.Current.GetClosure(Quest).State);
            Accept();
            Chat(hermit);
            Pick(ConversationManager.VisibleChoices.Single(c => c.Target == "Received").Text);
            Pick(Return);
            Pick("Thank you.");
            Assert.AreEqual("Received", ConversationManager.CurrentNode.ID);
            StoryletPart.Current.OnTickEnd(NarrativeStatePart.Current);
            Chat(hermit);
            Pick(ConversationManager.VisibleChoices.Single(c => c.Target == "Reply").Text);
            Pick(Return);
            Pick("Thank you.");
            Assert.AreEqual("Reply", ConversationManager.CurrentNode.ID);
            Chat(elder);
            Assert.AreEqual(-1, Row(ToHermit));
            Pick(Return);
            Assert.That(ConversationManager.CurrentText, Does.Contain("baker"));
            Assert.False(StoryletPart.Current.IsQuestCompleted(Quest));
            Chat(baker);
            Assert.AreEqual(-1, Row(Return));
            Assert.AreEqual(-1, Row(FromBaker));
            StoryletPart.Current.MarkQuestCompleted(Quest);
            Chat(elder);
            Assert.AreEqual(-1, Row(Return));
            Assert.AreEqual(-1, Row(Sender));
        }

        [Test]
        public void AHiddenFollowerKeepsTheirHistoricalStationWithoutOfferingItAsADestination()
        {
            Accept();
            Chat(elder);
            hermit.GetPart<BrainPart>().PartyLeader = player;
            Pick(ToHermit);
            Assert.That(ConversationManager.CurrentText, Does.Contain("couldn't tell you where").And.Not.Contain("well"));
            Assert.True(hermit.GetPart<BrainPart>().Staying);
        }

        [Test]
        public void MissingHermitAndInvalidIndoorStationCannotGiveAHouseAsHisLocation()
        {
            Accept();
            Chat(elder);
            town.GetCell(25, 12).IsInterior = false;
            Pick(ToHermit);
            Assert.That(ConversationManager.CurrentText, Does.Contain("couldn't tell you where"));
            Pick("Thank you.");
            Assert.True(town.RemoveEntity(hermit));
            ConversationManager.RefreshVisibleChoices();
            Assert.AreEqual(-1, Row(ToHermit));
        }

        [TestCase("wrong place")] [TestCase("dead baker")] [TestCase("duplicate baker")] [TestCase("fake baker")]
        [TestCase("distant")] [TestCase("foreign witness")] [TestCase("wrong speaker role")] [TestCase("wrong note")]
        public void StaleInvitationRechecksActualPeoplePlaceAndPlayersRecord(string fault)
        {
            HearLead();
            Chat(elder);
            int offered = Row(Sender);
            Assert.That(offered, Is.GreaterThanOrEqualTo(0));
            switch (fault)
            {
                case "wrong place": manager.WorldMap.SetPOI(5, 9, new PointOfInterest(POIType.Village, "Elsewhere")); break;
                case "dead baker": baker.GetStat("Hitpoints").BaseValue = 0; break;
                case "duplicate baker": Role(true, 60, 6); break;
                case "fake baker": baker.GetPart<QuestBeaconPart>().Quest = "AnotherQuest"; break;
                case "distant": Assert.True(town.MoveEntity(player, 3, 3)); break;
                case "foreign witness": elder.Properties["SettlementId"] = "Overworld.1.1.0"; break;
                case "wrong speaker role": elder.BlueprintName = "Rock"; break;
                case "wrong note": player.Properties["RegionalTravelNote:" + Posy] = "{}"; break;
            }
            Assert.True(ConversationManager.SelectChoice(offered));
            Assert.AreEqual("Start", ConversationManager.CurrentNode.ID);
            Assert.AreEqual(-1, Row(Sender));
        }
    }
}
