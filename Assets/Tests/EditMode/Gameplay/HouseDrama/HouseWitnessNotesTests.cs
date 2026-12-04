using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public class HouseWitnessNotesTests
    {
        EntityFactory factory;
        Entity player, holt, maren, corvin, petra;
        Zone village, previousActive;

        [SetUp]
        public void SetUp()
        {
            previousActive = SettlementRuntime.ActiveZone;
            factory = new EntityFactory();
            string content = Path.Combine(Application.dataPath, "Resources/Content");
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(content, "Blueprints/Objects.json")));
            ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(content, "Conversations/HouseThresker.json")));
            ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(content, "Conversations/Villagers.json")));
            village = new Zone("Overworld.16.11.0");
            SettlementRuntime.ActiveZone = village;
            player = factory.CreateEntity("Player");
            Assert.True(village.AddEntity(player, 5, 5));
            holt = Person("Scribe", "SilencedHelper", "holt", 6, 5);
            corvin = Person("Elder", "DiminishedHead", "corvin", 5, 6);
            maren = Person("Merchant", "NamedAntagonist", "maren", 8, 5);
            petra = Person("Villager", "RisingInheritor", "petra", 9, 5);
        }

        Entity Person(string blueprint, string role, string id, int x, int y)
        {
            var entity = factory.CreateEntity(blueprint);
            entity.AddPart(new HouseDramaPart { DramaID = "Thresker", NpcRole = role, NpcId = id });
            entity.GetPart<ConversationPart>().ConversationID = "Drama_Thresker_" + role;
            Assert.True(village.AddEntity(entity, x, y));
            return entity;
        }

        [TearDown]
        public void TearDown()
        {
            ConversationManager.EndConversation();
            SettlementRuntime.ActiveZone = previousActive;
        }

        static void Choose(string target)
        {
            int index = ConversationManager.VisibleChoices.ToList().FindIndex(choice => choice.Target == target);
            Assert.GreaterOrEqual(index, 0, target);
            Assert.True(ConversationManager.SelectChoice(index));
        }

        void AskHolt()
        {
            Assert.True(ConversationManager.StartConversation(holt, player));
            Choose("HoltDeflects");
            Choose("HoltEdge");
            Choose("HoltOpening");
            Choose("HoltBreaks");
        }

        [Test]
        public void SaltTestimonyIsRecordedOnHearingItEvenIfThePlayerLeavesImmediately()
        {
            Assert.IsEmpty(HouseWitnessNotes.Read(player));
            Assert.True(ConversationManager.StartConversation(holt, player));
            Choose("HoltDeflects");
            Assert.IsEmpty(HouseWitnessNotes.Read(player));
            ConversationManager.EndConversation();
            AskHolt();
            Assert.That(ConversationManager.CurrentText, Does.Contain("Maren, the cloth merchant"));
            ConversationManager.EndConversation();
            string heard = HouseWitnessNotes.Read(player).Single();
            Assert.That(heard, Does.Contain("Holt").And.Contain("Slip").And.Contain("lower cellar").And.Contain("Maren"));
            Assert.That(heard, Does.Not.Contain("satchel"), "later testimony remains unheard");
            AskHolt();
            ConversationManager.EndConversation();
            Assert.AreEqual(heard, HouseWitnessNotes.Read(player).Single());

            using var bytes = new MemoryStream();
            var writer = new SaveWriter(bytes);
            writer.WriteEntityReference(player);
            writer.WriteQueuedEntityBodies();
            bytes.Position = 0;
            var reader = new SaveReader(bytes, factory);
            var restored = reader.ReadEntityReference();
            reader.ReadEntityBodies();
            Assert.AreEqual(heard, HouseWitnessNotes.Read(restored).Single());
        }

        [Test]
        public void CorvinAndHoltTeachDifferentPeopleWithIndependentVisibilityAndLocality()
        {
            Assert.True(ConversationManager.StartConversation(corvin, player));
            Choose("PetraHope");
            Assert.That(ConversationManager.CurrentText, Does.Contain("weaver").And.Contain("Petra"));
            ConversationManager.EndConversation();
            Assert.AreEqual("petra", HouseWitnessNotes.ForZone(player, village).Single().NpcId);
            var cell = village.GetEntityCell(petra);
            cell.Explored = true;
            cell.IsVisible = false;
            Assert.IsNull(HouseWitnessNotes.Recognized(player, village, petra));
            cell.IsVisible = true;
            Assert.AreEqual("Petra", HouseWitnessNotes.Recognized(player, village, petra).Name);
            village.GetEntityCell(maren).Explored = village.GetEntityCell(maren).IsVisible = true;
            Assert.IsNull(HouseWitnessNotes.Recognized(player, village, maren));
            AskHolt();
            Assert.AreEqual("cloth merchant", HouseWitnessNotes.Recognized(player, village, maren).Description);
            maren.GetPart<RenderPart>().Visible = false;
            Assert.IsNull(HouseWitnessNotes.Recognized(player, village, maren));
            ConversationManager.EndConversation();
            var other = new Zone("Overworld.10.10.0");
            Assert.True(village.RemoveEntity(player));
            Assert.True(other.AddEntity(player, 5, 5));
            Assert.IsEmpty(HouseWitnessNotes.ForZone(player, other));
            Assert.IsNull(HouseWitnessNotes.Recognized(player, village, petra));
            Assert.AreEqual(2, HouseWitnessNotes.Read(player).Count, "testimony travels with the listener");
        }

        string AskWhereMarenIs(Entity witness)
        {
            Assert.True(ConversationManager.StartConversation(witness, player));
            int ask = ConversationManager.VisibleChoices.ToList().FindIndex(choice =>
                choice.GetAction("AskAfterHouseResident") == "Thresker:maren");
            Assert.GreaterOrEqual(ask, 0, "earned direction question");
            Assert.True(ConversationManager.SelectChoice(ask));
            Assert.AreEqual("HouseWitnessDirections", ConversationManager.CurrentNode.ID);
            string answer = ConversationManager.CurrentText;
            ConversationManager.EndConversation();
            return answer;
        }

        [Test]
        public void ARelativeCanRecallTheWorkersHomeWithoutSeeingWhereTheyWent()
        {
            AskHolt();
            ConversationManager.EndConversation();
            Assert.That(HouseWitnessNotes.Read(player).Single(), Does.Not.Contain("southwest"));
            var marensBrain = maren.GetPart<BrainPart>();
            marensBrain.Stay(7, 21);
            Assert.True(village.MoveEntity(maren, 70, 3));

            var local = factory.CreateEntity("Elder");
            local.Properties["SettlementId"] = village.ZoneID;
            Assert.True(village.AddEntity(local, 4, 5));
            Assert.That(AskWhereMarenIs(local), Does.Contain("haven't seen").And.Not.Contain("southwest"));
            Assert.That(HouseWitnessNotes.Read(player).Single(), Does.Not.Contain("southwest"));

            string directions = AskWhereMarenIs(corvin);
            Assert.That(directions, Does.Contain("usually works in the southwest").And.Not.Contain("I can see"));
            string remembered = HouseWitnessNotes.Read(player).Single();
            Assert.That(remembered, Does.Contain("household").And.Contain("southwest"));
            Assert.True(village.MoveEntity(maren, 72, 21));
            Assert.AreEqual(directions, AskWhereMarenIs(corvin));

            marensBrain.Staying = false;
            Assert.That(AskWhereMarenIs(corvin), Does.Contain("haven't seen"));
            marensBrain.Staying = true;
            marensBrain.StartingCellX = -1;
            Assert.That(AskWhereMarenIs(corvin), Does.Contain("haven't seen"));
            Assert.True(village.RemoveEntity(maren));
            Assert.That(AskWhereMarenIs(corvin), Does.Contain("haven't seen"));
            Assert.AreEqual(remembered, HouseWitnessNotes.Read(player).Single());

            var other = new Zone("Overworld.10.10.0");
            Assert.True(village.RemoveEntity(player));
            Assert.True(other.AddEntity(player, 5, 5));
            Assert.IsEmpty(HouseWitnessNotes.ForZone(player, other));
            Assert.AreEqual(remembered, HouseWitnessNotes.Read(player).Single(), "historical note away from Slip");
        }

        [Test]
        public void LiveSightCanGiveABearingButANearbyDeadSubjectCannot()
        {
            AskHolt();
            ConversationManager.EndConversation();
            Assert.True(village.MoveEntity(maren, 8, 6));
            Assert.That(AskWhereMarenIs(corvin), Does.Contain("I can see Maren").And.Contain("east"));
            Assert.That(HouseWitnessNotes.Read(player).Single(), Does.Not.Contain("east of me"),
                "a live bearing need not stay true after movement");
            maren.SetStatValue("Hitpoints", 0);
            Assert.That(AskWhereMarenIs(corvin), Does.Not.Contain("I can see").And.Not.Contain("Right here"));
        }

        [Test]
        public void PileNamesOnlyTheEarnedVisibleMerchantAndSelectsHerExactEntity()
        {
            var cell = village.GetEntityCell(maren);
            var otherMerchant = factory.CreateEntity("Merchant");
            Assert.True(village.AddEntity(otherMerchant, cell.X, cell.Y));
            Assert.True(village.AddEntity(factory.CreateEntity("SilverSand"), cell.X, cell.Y));
            cell.Explored = cell.IsVisible = true;
            string command = WorldInteractionSystem.PickTargetCommandPrefix + maren.ID;
            string other = WorldInteractionSystem.PickTargetCommandPrefix + otherMerchant.ID;
            Assert.False(WorldInteractionSystem.BuildPileSummaryActions(cell, player).Any(row => row.Command == command));
            AskHolt();
            ConversationManager.EndConversation();
            Assert.True(village.MoveEntity(player, 7, 5));
            var summary = WorldInteractionSystem.BuildPileSummaryActions(cell, player);
            var named = summary.Single(row => row.Command == command);
            Assert.That(named.Display, Does.Contain("Maren").And.Contain("cloth merchant"));
            Assert.AreSame(maren, WorldInteractionSystem.FindInCell(cell,
                named.Command.Substring(WorldInteractionSystem.PickTargetCommandPrefix.Length)));
            Assert.False(summary.Any(row => row.Command == other));
            Assert.True(WorldInteractionSystem.BuildTargetPickerActions(cell, player).Any(row => row.Command == other),
                "the general picker still includes the other merchant");

            cell.IsVisible = false;
            Assert.False(WorldInteractionSystem.BuildPileSummaryActions(cell, player).Any(row => row.Command == command));
            cell.IsVisible = true;
            maren.GetPart<RenderPart>().Visible = false;
            Assert.False(WorldInteractionSystem.BuildPileSummaryActions(cell, player).Any(row => row.Command == command));
        }
    }
}
