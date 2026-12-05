using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class TurnbankReturnConversationTests
    {
        private HaulingContentScope content;
        private OverworldZoneManager manager;
        private Zone town;
        private Entity player, keeper, previousPlayer;
        private Zone previousZone;
        private StoryletPart previousStory;

        [SetUp]
        public void SetUp()
        {
            previousPlayer = StoryletPart.LocalPlayer;
            previousStory = StoryletPart.Current;
            previousZone = SettlementRuntime.ActiveZone;
            content = new HaulingContentScope();
            content.Seed(64);
            manager = OverworldZoneManager.CreateDetached(content.Factory, 64, true);
            town = new Zone("Overworld.5.9.0");
            manager.SetActiveZone(town);
            SettlementRuntime.ActiveZone = town;
            player = content.Factory.CreateEntity("Player");
            keeper = content.Factory.CreateEntity("Innkeeper");
            Assert.True(town.AddEntity(player, 10, 10));
            Assert.True(town.AddEntity(keeper, 11, 10));
            StoryletPart.Current = new StoryletPart();
            StoryletPart.LocalPlayer = player;
        }

        [TearDown]
        public void TearDown()
        {
            ConversationManager.EndConversation();
            StoryletPart.LocalPlayer = previousPlayer;
            StoryletPart.Current = previousStory;
            SettlementRuntime.ActiveZone = previousZone;
            content?.Dispose();
        }

        private ChoiceData News => ConversationManager.VisibleChoices.SingleOrDefault(c =>
            c.Actions?.Any(a => a.Key == "ShareTurnbankNews") == true);

        private static void Select(ChoiceData choice)
        {
            int index = ConversationManager.VisibleChoices.ToList().IndexOf(choice);
            Assert.GreaterOrEqual(index, 0);
            Assert.True(ConversationManager.SelectChoice(index));
        }

        private void Talk(Entity speaker)
        {
            ConversationManager.EndConversation();
            Assert.True(ConversationManager.StartConversation(speaker, player));
            Assert.AreEqual("Start", ConversationManager.CurrentNode.ID);
        }

        private void RememberReport(Entity speaker)
        {
            Talk(speaker);
            Select(ConversationManager.VisibleChoices.Single(c => c.Target == "Rumors"));
            Select(ConversationManager.VisibleChoices.Single(c => c.Text.Contains("Remember Turnbank")));
        }

        private void Visit(bool returnKey)
        {
            ConversationManager.EndConversation();
            var site = manager.GetZone(manager.Wayhouse.ZoneID);
            var sign = site.GetReadOnlyEntities().Single(e => e.GetProperty("SpreadWayhouse.Role") == "notice");
            var cell = site.GetEntityCell(sign);
            Assert.True(town.RemoveEntity(player));
            manager.SetActiveZone(site);
            SettlementRuntime.ActiveZone = site;
            Assert.True(site.AddEntity(player, cell.X, cell.Y + 1));
            cell.Explored = cell.IsVisible = true;
            var memory = typeof(SpreadDiscoveryNotes).Assembly.GetType("CavesOfOoo.Core.TurnbankVisit");
            memory.GetMethod("RememberReading", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[]
                { player, sign, site, cell, sign.GetPart<ExaminablePart>().BuildWorldExamineLine(site, cell, player) });
            if (returnKey)
            {
                var sack = site.GetReadOnlyEntities().Single(e => e.GetProperty("SpreadWayhouse.Role") == "key-sack");
                var sackCell = site.GetEntityCell(sack);
                Assert.True(site.MoveEntity(player, sackCell.X, sackCell.Y + 1));
                var key = sack.GetPart<ContainerPart>().Contents.Single();
                Assert.True(InventorySystem.TakeFromContainer(player, sack, key));
                Assert.True(InventorySystem.PutInContainer(player, sack, key));
            }
            Assert.True(site.RemoveEntity(player));
            Assert.True(town.AddEntity(player, 10, 10));
            manager.SetActiveZone(town);
            SettlementRuntime.ActiveZone = town;
        }

        private void Continue()
        {
            ConversationManager.EndConversation();
            string keeperId = keeper.ID;
            var loaded = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("turnbank", "test", manager, new TurnManager(), player));
            manager = loaded.ZoneManager;
            town = manager.ActiveZone;
            player = loaded.Player;
            keeper = town.GetReadOnlyEntities().Single(e => e.ID == keeperId);
            StoryletPart.LocalPlayer = player;
            SettlementRuntime.ActiveZone = town;
        }

        [Test]
        public void OriginalInformantCanReceiveNewsAfterRecordingAnotherSourceAndContinuing()
        {
            RememberReport(keeper);
            var other = content.Factory.CreateEntity("Innkeeper");
            other.GetPart<RenderPart>().DisplayName = "second innkeeper";
            var stranger = content.Factory.CreateEntity("Innkeeper");
            Assert.True(town.AddEntity(other, 10, 11));
            Assert.True(town.AddEntity(stranger, 9, 10));
            RememberReport(other);
            Assert.That(SpreadDiscoveryNotes.Read(player, manager.Exploration.WorldKey).Single(), Does.Contain("second innkeeper"));
            Talk(keeper);
            Assert.IsNull(News);
            Visit(false);
            Continue();

            Talk(town.GetReadOnlyEntities().Single(e => e.ID == stranger.ID));
            Assert.IsNull(News);
            Talk(keeper);
            Assert.NotNull(News, "The original reporting innkeeper still knows the traveler heard the route from them.");
            Select(News);
            Assert.That(ConversationManager.CurrentText, Does.Contain("Thank you"));
            Talk(town.GetReadOnlyEntities().Single(e => e.ID == other.ID));
            Assert.That(News.Text, Does.Contain("I found Turnbank"), "Each informant receives the traveler's news independently.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NewsRequiresSavedSourceAndVisitAndTheRecipientRemembersWhatWasSaidAfterContinue(bool returnKey)
        {
            RememberReport(keeper);
            string oldAccount = SpreadDiscoveryNotes.Read(player, manager.Exploration.WorldKey).Single();
            Talk(keeper);
            Assert.IsNull(News, "The report alone gives no firsthand answer.");
            Visit(returnKey);
            Talk(keeper);
            var share = News;
            Assert.NotNull(share);
            Assert.Less(ConversationManager.VisibleChoices.ToList().IndexOf(share), 2);
            Assert.AreEqual(returnKey, share.Text.Contains("key"));
            string annotated = SpreadDiscoveryNotes.Read(player, manager.Exploration.WorldKey).Single();
            Assert.That(annotated, Does.StartWith(oldAccount).And.Contain("On your visit"));
            Select(share);
            Assert.That(ConversationManager.CurrentText, Does.Contain("Thank you"));
            Assert.AreEqual(returnKey, ConversationManager.CurrentText.Contains("outside sack"));
            Assert.False(ConversationActions.TryExecuteAll(share.Actions, keeper, player), "A spent topic cannot be applied twice.");

            int farewell = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Text == "Good travels.");
            Assert.That(farewell, Is.GreaterThanOrEqualTo(0));
            Assert.False(ConversationManager.SelectChoice(farewell));
            Assert.False(ConversationManager.IsActive, "A farewell should let the traveler open their field notes immediately.");

            var other = content.Factory.CreateEntity("Innkeeper");
            Assert.True(town.AddEntity(other, 10, 11));
            Talk(other);
            Assert.IsNull(News);
            RememberReport(other);
            Assert.That(ConversationManager.CurrentText, Does.Not.Contain("I tell travelers"));
            Talk(other);
            Assert.That(News.Text, Does.Not.Contain("What do you tell"), "Re-recording a source never transfers the first recipient's memory.");
            ConversationManager.EndConversation();

            Continue();
            Talk(keeper);
            Assert.That(News.Text, Does.Contain("What do you tell"));
            Select(News);
            Assert.That(ConversationManager.CurrentText, Does.Contain("you found the wayhouse notice"));
            Assert.AreEqual(returnKey, ConversationManager.CurrentText.Contains("you put the key back"));
            Select(ConversationManager.VisibleChoices.Single(c => c.Target == "Start"));
            Select(ConversationManager.VisibleChoices.Single(c => c.Target == "Rumors"));
            Assert.True(ConversationManager.VisibleChoices.Any(c => c.Text == "Remember the route to Turnbank"));
            Assert.That(ConversationManager.CurrentText, Does.Contain("unconfirmed when heard").And.Contain("I tell travelers you found"));
            Assert.AreEqual(returnKey, ConversationManager.CurrentText.Contains("you put the key back"));
        }

        [Test]
        public void ASecondTripCanAddTheKeysWhereaboutsOnceEvenWhenTheSiteIsUnloaded()
        {
            RememberReport(keeper);
            Visit(false);
            Talk(keeper);
            Select(News);
            Visit(true);
            var destination = manager.Wayhouse.ZoneID;
            Assert.True(manager.CachedZones.Remove(destination));
            Talk(keeper);
            Assert.That(News.Text, Does.StartWith("I put Turnbank's key back"));
            var update = News;
            Select(update);
            Assert.That(ConversationManager.CurrentText, Does.Contain("I'll add that"));
            Assert.False(ConversationActions.TryExecuteAll(update.Actions, keeper, player));
            Talk(keeper);
            Select(News);
            Assert.That(ConversationManager.CurrentText, Does.Contain("you put the key back"));
            Assert.False(manager.CachedZones.ContainsKey(destination), "Conversation must never load the distant sack.");
        }

        [Test]
        public void VisitingWithoutAnInformantGivesNoTopicAndStaleOffersCannotSpeakForSomeoneElse()
        {
            Visit(false);
            Talk(keeper);
            Assert.IsNull(News);
            RememberReport(keeper);
            Talk(keeper);
            var old = News;
            Assert.NotNull(old);
            Assert.True(town.MoveEntity(keeper, 18, 10));
            Assert.False(ConversationActions.TryExecuteAll(old.Actions, keeper, player));
            Assert.True(town.MoveEntity(keeper, 11, 10));
            var other = content.Factory.CreateEntity("Innkeeper");
            Assert.True(town.AddEntity(other, 10, 11));
            Talk(other);
            Assert.IsNull(News);
            Assert.False(ConversationActions.TryExecuteAll(old.Actions, other, player));
            Talk(keeper);
            Assert.That(News.Text, Does.Contain("I found Turnbank"));
        }
    }
}
