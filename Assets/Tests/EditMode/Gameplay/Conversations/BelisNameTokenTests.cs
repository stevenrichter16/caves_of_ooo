using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class BelisNameTokenTests
    {
        const string Id = "CrunchyLocket";
        FirstHourGuidanceFixture visit;
        Entity token;
        InventoryPart Pack => visit.Player.GetPart<InventoryPart>();
        StoryletPart Journal => StoryletPart.Current;

        [SetUp]
        public void SetUp()
        {
            StoryletRegistry.Reset();
            StoryletRegistry.LoadFromJson(Resources.Load<TextAsset>("Content/Data/Storylets/" + Id).text);
            visit = new FirstHourGuidanceFixture("Crunchy_Quest");
            visit.Speaker.GetPart<QuestBeaconPart>().Quest = Id;
            visit.Player.Statistics["Experience"] = new Stat { Name = "Experience", Max = 1000, Owner = visit.Player };
            TradeSystem.SetDrams(visit.Player, 7);
            token = new Entity { ID = Id, BlueprintName = Id };
            token.AddPart(new PhysicsPart { Takeable = true, Weight = 1 });
            token.AddPart(new RenderPart { DisplayName = "carved name-token" });
            token.AddPart(new CompleteObjectiveOnTaken { Quest = Id, Objective = "find_locket" });
        }

        [TearDown]
        public void TearDown()
        {
            visit?.Dispose();
            StoryletRegistry.Reset();
        }

        static bool Offers(string target) => ConversationManager.VisibleChoices.Any(c => c.Target == target);

        static void Choose(string target)
        {
            var options = ConversationManager.VisibleChoices;
            var i = Enumerable.Range(0, options.Count).Single(index => options[index].Target == target);
            Assert.True(ConversationManager.SelectChoice(i));
        }

        void CheckUnpaid()
        {
            Assert.False(Journal.IsQuestCompleted(Id));
            Assert.AreEqual(0, visit.Player.GetStatValue("Experience"));
            Assert.AreEqual(7, TradeSystem.GetDrams(visit.Player));
        }

        void CompleteOnce()
        {
            Choose("Thanks");
            Assert.AreEqual("Thanks", ConversationManager.CurrentNode.ID);
            Assert.True(Journal.IsQuestCompleted(Id));
            Assert.False(Pack.Objects.Contains(token));
            Assert.AreEqual(130, visit.Player.GetStatValue("Experience"));
            Assert.AreEqual(62, TradeSystem.GetDrams(visit.Player));
            visit.Node("Start");
            Assert.That(visit.Text, Does.Not.Contain("I lost"));
            Assert.True(Offers("Done"));
            Assert.False(Offers("Recognized") || Offers("Accepted") || Offers("Thanks"));
        }

        [Test]
        public void FoundBeforeMeetingBelisCanBeShownAndReturnedWithoutAnotherPickupOrTick()
        {
            Pack.AddObject(token);
            visit.Node("Start");
            Assert.That(visit.Text, Does.Contain("carved name-token"));
            Assert.False(Offers("Accepted"));
            Assert.False(Journal.IsQuestActive(Id));
            Choose("Recognized");
            Assert.AreEqual(1, Journal.GetQuestState(Id).CurrentStageIndex);
            Assert.True(Pack.Objects.Contains(token));
            CheckUnpaid();
            CompleteOnce();
        }

        [TestCase(0)]
        [TestCase(1)]
        public void AcceptedSaveRecognizesACarriedTokenAtEitherStage(int stage)
        {
            Pack.AddObject(token);
            Journal.StartQuest(new QuestState { QuestId = Id, CurrentStageIndex = stage });
            visit.Node("Start");
            Assert.False(Offers("Searching"));
            Assert.That(visit.Text, Does.Contain("Any word"));
            Choose("Recognized");
            Assert.AreEqual(1, Journal.GetQuestState(Id).CurrentStageIndex);
            CheckUnpaid();
            CompleteOnce();
        }

        [Test]
        public void AcceptFirstAndRecheckPossessionAtHandOverEvenIfTheOfferIsStale()
        {
            visit.Node("Start");
            Assert.False(Offers("Recognized"));
            Choose("Accepted");
            visit.Node("Start");
            Assert.True(Offers("Searching"));
            Pack.AddObject(token);
            Journal.OnTickEnd(NarrativeStatePart.Current);
            Assert.AreEqual(1, Journal.GetQuestState(Id).CurrentStageIndex);
            visit.Node("Start");
            Choose("Recognized");
            Assert.True(Offers("Thanks"));
            Pack.RemoveObject(token);
            Choose("Thanks");
            Assert.AreEqual("Recognized", ConversationManager.CurrentNode.ID);
            Assert.False(Offers("Thanks"));
            CheckUnpaid();
            visit.Node("Start");
            Assert.True(Offers("Missing"));
            Assert.False(Offers("Recognized") || Offers("Thanks"));
            Pack.AddObject(token);
            visit.Node("Start");
            Choose("Recognized");
            CompleteOnce();
        }
    }
}
