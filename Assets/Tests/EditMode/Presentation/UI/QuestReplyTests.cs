using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CavesOfOoo.Tests
{
    public sealed class QuestReplyTests : ShortcutFixture
    {
        StoryletPart previous;
        NarrativeStatePart narrative;
        Entity priorPlayer;
        EntityFactory factory;
        Zone priorZone;

        [SetUp]
        public void Offers()
        {
            previous = StoryletPart.Current;
            narrative = NarrativeStatePart.Current;
            priorPlayer = StoryletPart.LocalPlayer;
            factory = ConversationActions.Factory;
            priorZone = SettlementRuntime.ActiveZone;
            StoryletRegistry.Reset();
            StoryletPart.Current = new StoryletPart();
            StoryletPart.LocalPlayer = Player;
            NarrativeStatePart.Current = new NarrativeStatePart();
            ConversationActions.Factory = Factory;
            SettlementRuntime.ActiveZone = Zone;
            string Read(string id) => File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content", id + ".json"));
            foreach (string file in new[] { "EndingRoutes", "PruningContract", "BogBodyCourier" })
                StoryletRegistry.LoadFromJson(Read("Data/Storylets/" + file));
            foreach (string file in new[] { "StillleafArchive", "FriendlyNPCs", "RotChoir" })
                ConversationLoader.LoadFromJson(Read("Conversations/" + file), file);
        }

        [TearDown]
        public void Restore()
        {
            ConversationManager.EndConversation();
            StoryletRegistry.Reset();
            StoryletPart.Current = previous;
            StoryletPart.LocalPlayer = priorPlayer;
            NarrativeStatePart.Current = narrative;
            ConversationActions.Factory = factory;
            SettlementRuntime.ActiveZone = priorZone;
        }

        static string Tag(ChoiceData answer)
        {
            var method = typeof(DialogueUI).GetMethod("InferChoiceTag", BindingFlags.NonPublic | BindingFlags.Static);
            object[] args = { answer, null, null };
            method.Invoke(null, args);
            return (string)args[1];
        }

        [TestCase("StillleafSearcher_1", "Stone", "KeepTheWorld")]
        [TestCase("StillleafIndexer_1", "MuteStone", "KeepTheWorld")]
        [TestCase("ChoirTendril_1", "Thread", "GatherTheWorld")]
        [TestCase("CurationSorter_1", "Carriage", "BogBodyCourier")]
        [TestCase("ConcordFactor_1", "Contract", "PruningContract")]
        public void OnlyTheFirstUndertakingIsANewQuest(string dialogue, string node, string quest)
        {
            var offer = ConversationLoader.Get(dialogue).GetNode(node).Choices.Single(c => c.GetAction("StartQuest") == quest);
            var journal = StoryletPart.Current;
            Assert.IsNotEmpty(offer.GetAction("GiveItem"));
            Assert.AreEqual("[New quest]", Tag(offer));
            Assert.False(journal.IsQuestActive(quest), "A label must not start a quest.");
            journal.StartQuest(new QuestState { QuestId = quest });
            Assert.AreEqual("[Give]", Tag(offer), "A later ingredient can still change hands.");
            Assert.True(journal.RefuseQuest(quest, Player));
            Assert.AreEqual("[New quest]", Tag(offer));
            journal.MarkQuestCompleted(quest);
            Assert.AreEqual("[Give]", Tag(offer));
        }

        [TestCase("StartAttack", "[Attack]")]
        [TestCase("StartTrade", "[Trade]")]
        [TestCase("RentItem", "[Inspect]")]
        [TestCase("GiveItem", "[Give]")]
        [TestCase("TakeItem", "[Take]")]
        public void OtherActionsKeepTheirMeaning(string key, string expected)
        {
            var answer = new ChoiceData { Actions = new System.Collections.Generic.List<ConversationParam>
                { new ConversationParam { Key = key, Value = "MemoryMarble" } } };
            Assert.AreEqual(expected, Tag(answer));
            answer.Actions.Add(new ConversationParam { Key = "StartQuest", Value = "not-an-act" });
            Assert.AreEqual(expected, Tag(answer));
        }

        [Test]
        public void CarryingTheStoneNamesTheCommitmentBeforeTheKeyPress()
        {
            var speaker = new Entity { BlueprintName = "Searcher" };
            speaker.AddPart(new ConversationPart { ConversationID = "StillleafSearcher_1" });
            speaker.AddPart(new RenderPart { DisplayName = "Hollin", RenderString = "H" });
            Assert.True(Zone.AddEntity(speaker, 11, 10));
            void Choose(string node)
            {
                int index = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Target == node);
                Assert.GreaterOrEqual(index, 0, node);
                ConversationManager.SelectChoice(index);
            }
            Assert.True(ConversationManager.StartConversation(speaker, Player));
            Choose("Stone");
            var ui = Component<DialogueUI>();
            ui.PlayerEntity = Player;
            ui.CurrentZone = Zone;
            ui.UseLedgerView = true;
            ui.Open();
            Canvas.ForceUpdateCanvases();
            var labels = ui.GetComponentsInChildren<Text>(false).Where(x => x.isActiveAndEnabled).ToList();
            Assert.That(labels.Any(x => x.text.Contains("I'll carry it.")));
            var badge = labels.SingleOrDefault(x => x.text == "New quest");
            Assert.NotNull(badge, string.Join(" / ", labels.Select(x => x.text)));
            Assert.LessOrEqual(badge.preferredWidth, badge.rectTransform.rect.width + 1);
            Assert.False(StoryletPart.Current.IsQuestActive("KeepTheWorld"));
            Press(Key.Space, ui.HandleInput);
            Assert.False(StoryletPart.Current.IsQuestActive("KeepTheWorld"));
            Press(Key.A, ui.HandleInput);
            Assert.True(StoryletPart.Current.IsQuestActive("KeepTheWorld"));
            Assert.AreEqual(1, Inventory.Objects.Count(o => o.BlueprintName == "MemoryMarble"));
            Assert.True(ConversationManager.StartConversation(speaker, Player));
            Choose("KeepReleased");
            Assert.False(StoryletPart.Current.IsQuestActive("KeepTheWorld"));
            Assert.AreEqual("KeepReleased", ConversationManager.CurrentNode.ID);
        }
    }
}
