using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public class HouseDispatchTallyActionTests
    {
        private const string ReadLabel = "read the offered dispatch tally";
        private const string Page = "House salt. One load dispatched on the upland route. Receipt marked paid. The balance column is blank.";
        private EntityFactory factory;
        private Entity reader, holt, maren;
        private Zone village, previousZone;

        [SetUp]
        public void SetUp()
        {
            factory = new EntityFactory();
            string content = Path.Combine(Application.dataPath, "Resources/Content");
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(content, "Blueprints/Objects.json")));
            ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(content, "Conversations/HouseThresker.json")));
            previousZone = SettlementRuntime.ActiveZone;
            village = SettlementRuntime.ActiveZone = new Zone("Overworld.16.11.0");
            reader = factory.CreateEntity("Player");
            Assert.True(village.AddEntity(reader, 5, 5));
            holt = Resident("Scribe", "SilencedHelper", "holt", 6, 5);
            maren = Resident("Merchant", "NamedAntagonist", "maren", 5, 6);

            Entity Resident(string blueprint, string role, string name, int x, int y)
            {
                var person = factory.CreateEntity(blueprint);
                person.Properties["HouseDramaHomeZone"] = village.ZoneID;
                person.AddPart(new HouseDramaPart { DramaID = "Thresker", NpcRole = role, NpcId = name });
                person.GetPart<ConversationPart>().ConversationID = "Drama_Thresker_" + role;
                Assert.True(village.AddEntity(person, x, y));
                var cell = village.GetEntityCell(person);
                cell.Explored = cell.IsVisible = true;
                return person;
            }
        }

        [TearDown]
        public void TearDown()
        {
            ConversationManager.EndConversation();
            SettlementRuntime.ActiveZone = previousZone;
        }

        private void OpenTally()
        {
            Assert.True(ConversationManager.StartConversation(holt, reader));
            foreach (string target in new[] { "HoltDeflects", "HoltEdge", "HoltOpening", "HoltBreaks" })
                Choose(target);
            ConversationManager.EndConversation();
            Assert.True(ConversationManager.StartConversation(maren, reader));
            Choose("MarenTallyOffer");
            Assert.False(SelectAction("OfferHouseSaltTally"), "Maren holds the page open when the conversation ends.");
        }

        private static int ChoiceForAction(string key) => ConversationManager.VisibleChoices.ToList().FindIndex(choice =>
            choice.Actions?.Any(action => action.Key == key) == true);

        private static bool SelectAction(string key)
        {
            int index = ChoiceForAction(key);
            Assert.GreaterOrEqual(index, 0, key);
            return ConversationManager.SelectChoice(index);
        }

        private static void Choose(string target)
        {
            int index = ConversationManager.VisibleChoices.ToList().FindIndex(choice => choice.Target == target);
            Assert.GreaterOrEqual(index, 0, target);
            Assert.True(ConversationManager.SelectChoice(index));
        }

        private InventoryAction TallyRow(Entity resident) =>
            WorldMenuLayout.Target(resident, village.GetEntityCell(resident), reader)
                .SingleOrDefault(row => row.Display == ReadLabel);

        private static int DisplayedPages() => MessageLog.GetPendingAnnouncementsSnapshot().Count(text => text == Page);

        [Test]
        public void ReturningToHoltClarifiesOnlyTheFullLocalAccountAndPreservesLegacyWordsThroughContinue()
        {
            const string action = "ClarifyHouseSaltStore";
            const string oldWords = "Holt said full crates were hidden behind the grain in the lower cellar.";
            const string clarification = "Holt clarified that his count was at the old store three seasons ago. He has no current count. Maren handled the last dispatch he saw.";
            string key = "HouseWitnessNote:" + village.ZoneID + "|Thresker|maren";
            Assert.True(ConversationManager.StartConversation(holt, reader));
            Assert.Less(ChoiceForAction(action), 0, "No testimony yet.");
            Choose("HoltNervous");
            Choose("HoltWatching");
            ConversationManager.EndConversation();
            Assert.True(ConversationManager.StartConversation(holt, reader));
            Assert.Less(ChoiceForAction(action), 0, "A hint does not identify the old count.");
            ConversationManager.EndConversation();

            reader.Properties[key] = "{\"DramaId\":\"Thresker\",\"NpcId\":\"maren\",\"Name\":\"Maren\",\"Description\":\"cloth merchant\",\"Note\":\"" + oldWords + "\"}";
            Assert.True(ConversationManager.StartConversation(maren, reader));
            Assert.Less(ChoiceForAction(action), 0);
            Assert.NotNull(ConversationActions.ExecuteRequired(action, holt, reader, ""));
            ConversationManager.EndConversation();
            Assert.True(ConversationManager.StartConversation(holt, reader));
            Assert.AreEqual(oldWords, HouseWitnessNotes.Read(reader).Single(), "Browsing the question preserves the original account.");
            holt.Properties["HouseDramaHomeZone"] = "Overworld.7.8.0";
            SelectAction(action);
            Assert.AreEqual("Start", ConversationManager.CurrentNode.ID, "A previous household's question cannot be used here.");
            holt.Properties["HouseDramaHomeZone"] = village.ZoneID;
            ConversationManager.EndConversation();
            Assert.True(ConversationManager.StartConversation(holt, reader));
            SelectAction(action);
            var notes = HouseWitnessNotes.Read(reader).ToArray();
            Assert.That(notes, Has.Length.EqualTo(2));
            Assert.AreEqual(oldWords, notes[0]);
            Assert.That(notes[1], Does.EndWith(clarification));
            Assert.NotNull(ConversationActions.ExecuteRequired(action, holt, reader, ""), "The selected question has left Start.");
            ConversationManager.EndConversation();

            using var globals = new HotbarSaveFixture(false, false);
            var zones = new OverworldZoneManager(factory, 21);
            zones.CachedZones[village.ZoneID] = village;
            zones.SetActiveZone(village);
            var restored = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("old-store", "test", zones, null, reader));
            reader = restored.Player;
            village = SettlementRuntime.ActiveZone = restored.ZoneManager.ActiveZone;
            holt = village.GetAllEntities().Single(e => e.ID == holt.ID);
            Assert.True(ConversationManager.StartConversation(holt, reader));
            SelectAction(action);
            CollectionAssert.AreEqual(notes, HouseWitnessNotes.Read(reader));
        }

        [Test]
        public void FoldingAnUnreadTallyClosesOnlyTheCurrentReadersInvitationUntilSheOffersAgain()
        {
            const string fold = "FoldHouseSaltTally";
            OpenTally();
            var notes = HouseWitnessNotes.Read(reader).ToArray();
            string command = TallyRow(maren).Command;
            var other = factory.CreateEntity("Player");
            Assert.True(village.AddEntity(other, 4, 6));
            string key = "HouseWitnessNote:" + village.ZoneID + "|Thresker|maren";
            other.Properties[key] = reader.Properties[key];
            Assert.True(ConversationManager.StartConversation(maren, other));
            Choose("MarenTallyOffer");
            Assert.NotNull(ConversationActions.ExecuteRequired(fold, maren, reader, ""), "Only the current listener can decline.");
            Assert.False(SelectAction(fold), "Declining before accepting succeeds.");
            Assert.NotNull(TallyRow(maren));

            Assert.True(ConversationManager.StartConversation(maren, reader));
            Assert.NotNull(ConversationActions.ExecuteRequired(fold, maren, reader, ""), "A previous invitation stays open at Start.");
            Choose("MarenTallyOffer");
            Assert.False(SelectAction(fold));
            Assert.Null(TallyRow(maren));
            Assert.False(InventorySystem.PerformAction(reader, maren, command, village));
            CollectionAssert.AreEqual(notes, HouseWitnessNotes.Read(reader));
            Assert.True(ConversationManager.StartConversation(maren, reader));
            Choose("MarenTallyOffer");
            Assert.False(SelectAction("OfferHouseSaltTally"));
            Assert.True(InventorySystem.PerformAction(reader, maren, TallyRow(maren).Command, village));
        }

        [Test]
        public void BrowsingPreservesTheUsualMenuAndReadingShowsExactlyOnePagePerSelection()
        {
            var initialMenu = WorldMenuLayout.Target(maren, village.GetEntityCell(maren), reader);
            Assert.True(initialMenu.Any(row => row.Command == "Chat"));
            Assert.False(initialMenu.Any(row => row.Display == ReadLabel));
            int initialPages = DisplayedPages();
            OpenTally();
            var testimony = HouseWitnessNotes.Read(reader).ToArray();
            Assert.That(testimony, Has.Length.EqualTo(1));
            Assert.Null(TallyRow(holt));
            var offered = WorldMenuLayout.Target(maren, village.GetEntityCell(maren), reader);
            CollectionAssert.IsSubsetOf(initialMenu.Select(row => row.Command), offered.Select(row => row.Command));
            var read = TallyRow(maren);
            Assert.NotNull(read);
            Assert.False(read.IsDisabled);
            Assert.AreEqual(ActionTime.Free, read.Time);
            CollectionAssert.AreEqual(testimony, HouseWitnessNotes.Read(reader));
            Assert.AreEqual(initialPages, DisplayedPages());
            var carried = reader.GetPart<InventoryPart>().Objects.ToArray();
            var stock = maren.GetPart<InventoryPart>().Objects.ToArray();

            Assert.True(InventorySystem.PerformAction(reader, maren, read.Command, village));
            var observed = HouseWitnessNotes.Read(reader).ToArray();
            Assert.That(observed, Has.Length.EqualTo(testimony.Length + 1));
            Assert.AreEqual(initialPages + 1, DisplayedPages());
            Assert.True(InventorySystem.PerformAction(reader, maren, TallyRow(maren).Command, village));
            CollectionAssert.AreEqual(observed, HouseWitnessNotes.Read(reader));
            Assert.AreEqual(initialPages + 2, DisplayedPages());
            CollectionAssert.AreEqual(carried, reader.GetPart<InventoryPart>().Objects);
            CollectionAssert.AreEqual(stock, maren.GetPart<InventoryPart>().Objects);
        }

        [Test]
        public void AskingMarenHowToRecognizeCorvinEarnsTheLocalDirectionsQuestion()
        {
            OpenTally();
            Assert.True(InventorySystem.PerformAction(reader, maren, TallyRow(maren).Command, village));
            Assert.True(ConversationManager.StartConversation(maren, reader));
            Choose("MarenTallyBread");
            Assert.False(HouseWitnessNotes.ForZone(reader, village).Any(lead => lead.NpcId == "corvin"));
            Choose("MarenNamesCorvin");
            var description = HouseWitnessNotes.ForZone(reader, village).Single(lead => lead.NpcId == "corvin");
            Assert.AreEqual("elder", description.Description);
            Assert.IsTrue(string.IsNullOrEmpty(description.WorkArea));
            Choose("Start");
            Assert.That(ConversationManager.VisibleChoices.Any(choice => choice.Text == "Have you seen Corvin?"));
        }

        [Test]
        public void LosingSightOrMovingTheMerchantDuringSelectionLeavesNoPageOrObservation()
        {
            OpenTally();
            var notes = HouseWitnessNotes.Read(reader).ToArray();
            int pages = DisplayedPages();
            string command = TallyRow(maren).Command;
            var cell = village.GetEntityCell(maren);
            cell.IsVisible = false;
            Assert.Null(TallyRow(maren));
            Assert.False(InventorySystem.PerformAction(reader, maren, command, village));
            cell.IsVisible = true;
            Assert.False(InventorySystem.PerformAction(reader, holt, command, village));

            var destination = village.GetCell(6, 6);
            destination.Explored = destination.IsVisible = true;
            reader.AddPart(new MoveMerchantAfterSelection { Merchant = maren, Destination = destination, Command = command });
            Assert.False(InventorySystem.PerformAction(reader, maren, command, village));
            Assert.AreSame(destination, village.GetEntityCell(maren), "The failed read preserves the merchant's actual move.");
            Assert.NotNull(TallyRow(maren), "The player can select her again at the new adjacent spot.");
            CollectionAssert.AreEqual(notes, HouseWitnessNotes.Read(reader));
            Assert.AreEqual(pages, DisplayedPages());
        }

        private sealed class MoveMerchantAfterSelection : Part
        {
            public Entity Merchant;
            public Cell Destination;
            public string Command;
            public override string Name => "MoveMerchantAfterSelection";

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction" && e.GetStringParameter("Command") == Command)
                    Destination.ParentZone.MoveEntity(Merchant, Destination.X, Destination.Y);
                return true;
            }
        }
    }
}
