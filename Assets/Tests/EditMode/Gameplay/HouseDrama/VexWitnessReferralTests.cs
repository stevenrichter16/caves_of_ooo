using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public class VexWitnessReferralTests
    {
        private EntityFactory factory;
        private Entity player, theron, sael, resident;
        private Zone village, previousActive;

        [SetUp]
        public void SetUp()
        {
            previousActive = SettlementRuntime.ActiveZone;
            string content = Path.Combine(Application.dataPath, "Resources/Content");
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(content, "Blueprints/Objects.json")));
            foreach (string file in new[] { "HouseVex", "Quartermaster" })
                ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(content, "Conversations", file + ".json")));

            village = SettlementRuntime.ActiveZone = new Zone(TineCompositionPlan.ZoneID);
            player = factory.CreateEntity("Player");
            Assert.True(village.AddEntity(player, 5, 5));
            theron = HouseMember("Elder", "theron", "DiminishedHead", 5, 6);
            sael = HouseMember("Scribe", "sael", "SilencedHelper", 8, 5);
            resident = Local(village);
        }

        private Entity HouseMember(string blueprint, string id, string role, int x, int y)
        {
            var person = factory.CreateEntity(blueprint);
            person.Properties["HouseDramaHomeZone"] = village.ZoneID;
            person.AddPart(new HouseDramaPart { DramaID = "Vex", NpcRole = role, NpcId = id });
            person.GetPart<ConversationPart>().ConversationID = "Drama_Vex_" + role;
            Assert.True(village.AddEntity(person, x, y));
            return person;
        }

        private Entity Local(Zone zone)
        {
            var person = factory.CreateEntity("Quartermaster");
            person.Properties["SettlementId"] = zone.ZoneID;
            Assert.True(zone.AddEntity(person, 6, 5));
            return person;
        }

        [TearDown]
        public void TearDown()
        {
            ConversationManager.EndConversation();
            SettlementRuntime.ActiveZone = previousActive;
        }

        private void Talk(Entity speaker)
        {
            ConversationManager.EndConversation();
            Assert.True(ConversationManager.StartConversation(speaker, player));
        }

        private static void Choose(string target)
        {
            int index = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Target == target);
            Assert.GreaterOrEqual(index, 0, target);
            Assert.True(ConversationManager.SelectChoice(index));
        }

        private void HearTheron()
        {
            Talk(theron);
            Choose("TheronWeight");
            Choose("PressTheron");
            Assert.That(ConversationManager.CurrentText, Does.Contain("ask Sael").And.Contain("loads the crates"));
        }

        private static int SaelQuestion() => ConversationManager.VisibleChoices.ToList()
            .FindIndex(c => c.GetAction("AskAfterHouseResident") == "Vex:sael");

        private string AskAfterSael(Entity speaker)
        {
            Talk(speaker);
            int index = SaelQuestion();
            Assert.GreaterOrEqual(index, 0, "A listener can follow up on Theron's words in this household's village.");
            Assert.That(ConversationManager.VisibleChoices[index].Text, Does.Contain("Sael"));
            Assert.True(ConversationManager.SelectChoice(index));
            Assert.AreEqual("HouseWitnessDirections", ConversationManager.CurrentNode.ID);
            return ConversationManager.CurrentText;
        }

        [Test]
        public void HearingTheronsReferralEarnsTheLocalQuestionAndFieldNoteThroughContinue()
        {
            var elder = factory.CreateEntity("Elder");
            elder.GetPart<RenderPart>().DisplayName = "Sael";
            Assert.True(village.AddEntity(elder, 4, 5));
            Talk(resident);
            Assert.AreEqual(-1, SaelQuestion());
            Talk(theron);
            Choose("TheronWeight");
            Assert.IsEmpty(HouseWitnessNotes.Read(player));
            Talk(resident);
            Assert.AreEqual(-1, SaelQuestion(), "Listening to Theron's worries alone names no contact.");

            HearTheron();
            string note = HouseWitnessNotes.Read(player).Single();
            Assert.That(note, Does.Contain("Theron").And.Contain("Sael").And.Contain("crates").And.Contain("road"));
            Choose("Start");
            Assert.That(AskAfterSael(resident), Does.Contain("I can see Sael").And.Contain("east of me"));
            Assert.AreEqual(note, HouseWitnessNotes.Read(player).Single(), "The current bearing is not a permanent workplace.");
            var elderCell = village.GetEntityCell(elder);
            elderCell.Explored = elderCell.IsVisible = true;
            Assert.IsNull(HouseWitnessNotes.Recognized(player, village, elder));

            ConversationManager.EndConversation();
            using var globals = new HotbarSaveFixture(false, false);
            var manager = OverworldZoneManager.CreateDetached(factory, 21);
            manager.SetActiveZone(village);
            var loaded = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("vex-referral", "test", manager, null, player));
            player = loaded.Player;
            village = SettlementRuntime.ActiveZone = loaded.ZoneManager.ActiveZone;
            Assert.AreEqual(note, HouseWitnessNotes.Read(player).Single());
            resident = village.GetAllEntities().Single(e => e.ID == resident.ID);
            Assert.That(AskAfterSael(resident), Does.Contain("east of me"));
            ConversationManager.EndConversation();

            var otherVillage = SettlementRuntime.ActiveZone = new Zone("Overworld.5.9.0");
            Assert.True(village.RemoveEntity(player));
            Assert.True(otherVillage.AddEntity(player, 5, 5));
            Talk(Local(otherVillage));
            Assert.AreEqual(-1, SaelQuestion(), "A different settlement's resident has no local lead on this Sael.");
            Assert.AreEqual(note, HouseWitnessNotes.Read(player).Single());
        }

        [Test]
        public void DistantSaelHasNoReportedWorkplaceUntilTheHouseholdKnowsAStation()
        {
            HearTheron();
            Assert.True(village.MoveEntity(sael, 70, 3));
            var brain = sael.GetPart<BrainPart>();
            Assert.False(brain.HasStartingCell, "No home cell has been assigned to this worker yet.");
            Assert.That(AskAfterSael(theron), Does.Contain("haven't seen").And.Not.Contain("usually works"));
            brain.Stay(8, 21);
            Assert.That(AskAfterSael(resident), Does.Contain("haven't seen").And.Not.Contain("southwest"));
            Assert.That(HouseWitnessNotes.Read(player).Single(), Does.Not.Contain("southwest"));
            Assert.That(AskAfterSael(theron), Does.Contain("usually works in the southwest").And.Not.Contain("northeast"));
            Assert.That(HouseWitnessNotes.Read(player).Single(), Does.Contain("household says Sael usually works in the southwest"));
        }
    }
}
