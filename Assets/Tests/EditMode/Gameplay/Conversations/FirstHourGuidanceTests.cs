using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    internal sealed class FirstHourGuidanceFixture : IDisposable
    {
        readonly HotbarSaveFixture scope = new HotbarSaveFixture(false, false);
        readonly StoryletPart oldStory = StoryletPart.Current;
        readonly Entity oldPlayer = StoryletPart.LocalPlayer;
        readonly NarrativeStatePart oldFacts = NarrativeStatePart.Current;
        public readonly EntityFactory Factory = new EntityFactory();
        public readonly OverworldZoneManager Manager;
        public Zone Zone;
        public Entity Player, Speaker;
        public FirstHourGuidanceFixture(string conversation = "BMO_Quest")
        {
            Factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
            Manager = OverworldZoneManager.CreateDetached(Factory, 64);
            Zone = new Zone(conversation == "Warden_1" ? ReferenceGladePlan.ZoneID : WorldMap.StartingZoneID);
            Manager.SetActiveZone(Zone);
            Player = Actor("Player"); Player.Tags["Player"] = "true"; Player.AddPart(new InventoryPart());
            Speaker = Actor(conversation == "Warden_1" ? "Warden" : "Villager");
            Speaker.AddPart(new ConversationPart { ConversationID = conversation });
            if (conversation != "Warden_1") Speaker.AddPart(new QuestBeaconPart { Quest = conversation == "BMO_Quest" ? "BmoCartridge" : "RootBeerGuyCase" });
            Assert.True(Zone.AddEntity(Player, 39, 12)); Assert.True(Zone.AddEntity(Speaker, 40, 12));
            StoryletPart.Current = new StoryletPart(); StoryletPart.LocalPlayer = Player; NarrativeStatePart.Current = new NarrativeStatePart();
            var file = conversation == "Warden_1" ? "Wardens" : conversation;
            ConversationManager.CurrentConversation = JsonUtility.FromJson<ConversationFileData>(Resources.Load<TextAsset>("Content/Conversations/" + file).text).Conversations.Single(c => c.ID == conversation);
            ConversationManager.Speaker = Speaker; ConversationManager.Listener = Player; Node("Start");
        }
        public static Entity Actor(string blueprint)
        {
            var e = new Entity { ID = Guid.NewGuid().ToString("N"), BlueprintName = blueprint };
            e.AddPart(new PhysicsPart()); e.AddPart(new RenderPart { DisplayName = blueprint });
            e.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 40, Max = 40, Owner = e }; return e;
        }
        public void Node(string id) { ConversationManager.CurrentNode = ConversationManager.CurrentConversation.GetNode(id); Assert.NotNull(ConversationManager.CurrentNode); ConversationManager.RefreshVisibleChoices(); }
        public Entity Marker(int x, int y)
        {
            var e = new Entity { ID = "OldStump", BlueprintName = "OldStump" };
            e.AddPart(new PhysicsPart()); e.AddPart(new QuestMarkerTriggerPart { Fact = "bmo_stump_reached", Value = 1 });
            Assert.True(Zone.AddEntity(e, x, y)); return e;
        }
        public Entity Book()
        {
            var item = new Entity { ID = "DetectiveNotebook", BlueprintName = "DetectiveNotebook" };
            item.AddPart(new PhysicsPart { Takeable = true }); Player.GetPart<InventoryPart>().AddObject(item); return item;
        }
        public string Text => ConversationManager.CurrentText;
        public void Dispose() { ConversationManager.EndConversation(); scope.Dispose(); StoryletPart.Current = oldStory; StoryletPart.LocalPlayer = oldPlayer; NarrativeStatePart.Current = oldFacts; }
    }

    public class FirstHourGuidanceTests
    {
        [TestCase("Start")][TestCase("PassingThrough")][TestCase("AboutVillage")][TestCase("Threats")][TestCase("OfferHelp")][TestCase("Creatures")]
        public void GladeWardenDoesNotInventVillageServicesOrRewards(string node)
        {
            using (var f = new FirstHourGuidanceFixture("Warden_1"))
            {
                f.Node(node); var authored = ConversationManager.CurrentNode.Text;
                Assert.AreNotEqual(authored, f.Text); StringAssert.DoesNotContain("elder", f.Text.ToLowerInvariant());
                StringAssert.DoesNotContain("merchant", f.Text.ToLowerInvariant()); StringAssert.DoesNotContain("reward", f.Text.ToLowerInvariant());
                Assert.AreEqual(authored, ConversationManager.CurrentNode.Text);
            }
        }
        [Test] public void GladeLeadUsesActualMapWithoutGeneratingOrRecordingNotes()
        {
            using (var f = new FirstHourGuidanceFixture("Warden_1"))
            {
                f.Node("PassingThrough"); int count = f.Manager.CachedZoneCount;
                StringAssert.Contains("Sill", f.Text); StringAssert.Contains("west", f.Text);
                Assert.AreEqual(count, f.Manager.CachedZoneCount); Assert.IsEmpty(RegionalTravelNotes.Read(f.Player));
                f.Manager.WorldMap.GetPOI(10, 10).Name = "Changed village";
                StringAssert.Contains("Changed village", f.Text); StringAssert.DoesNotContain("Sill", f.Text);
            }
        }
        [Test] public void GladeChoiceLabelsAreContextualCopiesAndVillageWardensKeepAuthoredChoices()
        {
            using (var f = new FirstHourGuidanceFixture("Warden_1"))
            {
                var original = ConversationManager.CurrentNode.Choices.Single(c => c.Target == "AboutVillage");
                var offered = ConversationManager.VisibleChoices.Single(c => c.Target == "AboutVillage");
                Assert.AreNotSame(original, offered); StringAssert.DoesNotContain("village", offered.Text);
                Assert.AreEqual("Tell me about this village.", original.Text);
                var village = new Zone(WorldMap.StartingZoneID); f.Zone.RemoveEntity(f.Player); f.Zone.RemoveEntity(f.Speaker);
                village.AddEntity(f.Player,39,12); village.AddEntity(f.Speaker,40,12); f.Manager.SetActiveZone(village); f.Node("Start");
                Assert.AreEqual(ConversationManager.CurrentNode.Text, f.Text);
                Assert.AreSame(original, ConversationManager.VisibleChoices.Single(c => c.Target == "AboutVillage"));
            }
        }
        [TestCase(45,12,"east")][TestCase(35,12,"west")][TestCase(40,7,"north")][TestCase(40,17,"south")]
        [TestCase(45,7,"northeast")][TestCase(35,7,"northwest")][TestCase(45,17,"southeast")][TestCase(35,17,"southwest")]
        public void EllunPointsFromCurrentSpeakerToActualMarker(int x, int y, string direction)
        {
            using (var f = new FirstHourGuidanceFixture())
            {
                f.Marker(x,y);
                foreach (var node in new[] { "Start", "Accepted", "Looking" }) { f.Node(node); StringAssert.Contains(direction, f.Text); StringAssert.DoesNotContain("past the buildings", f.Text); }
            }
        }
        [Test] public void EllunTracksCurrentMovedMarkerAndDoesNotCacheDirection()
        {
            using (var f = new FirstHourGuidanceFixture())
            {
                var stump=f.Marker(45,12); StringAssert.Contains("east",f.Text);
                f.Zone.RemoveEntity(stump); f.Zone.AddEntity(stump,35,12); StringAssert.Contains("west",f.Text);
                f.Zone.RemoveEntity(stump); StringAssert.Contains("can't point",f.Text);
            }
        }
        [Test] public void EllunPreacceptanceFactDoesNotAskPlayerToVisitAgain()
        {
            using (var f = new FirstHourGuidanceFixture())
            { f.Marker(35,12); NarrativeStatePart.Current.SetFact("bmo_stump_reached",1); StringAssert.Contains("found",f.Text); StringAssert.DoesNotContain("west",f.Text); Assert.False(StoryletPart.Current.IsQuestActive("BmoCartridge")); }
        }
        [TestCase(false,false)][TestCase(true,false)][TestCase(false,true)][TestCase(true,true)]
        public void HallunNamesOnlyRemainingObjectivesIncludingPreacceptanceProgress(bool book, bool gremlin)
        {
            using (var f = new FirstHourGuidanceFixture("RootBeerGuy_Quest"))
            {
                if(book)f.Book(); if(gremlin)NarrativeStatePart.Current.SetFact("rbg_gremlin_routed",1);
                foreach(var node in new[]{"Start","Accepted","Searching"})
                {
                    f.Node(node);
                    Assert.AreEqual(!book,f.Text.Contains("Find my witness-book"));
                    Assert.AreEqual(!gremlin,f.Text.Contains("Drive off the soot gremlin"));
                    if(book&&gremlin)StringAssert.Contains("both accounted for",f.Text);
                }
                Assert.False(StoryletPart.Current.IsQuestActive("RootBeerGuyCase"));
            }
        }
        [TestCase("RootBeerGuyCase", false, true)]
        [TestCase("RootBeerGuyCase", true, false)]
        [TestCase("RootBeerGuyCase", true, true)]
        [TestCase("RootBeerGuyCase", false, false)]
        [TestCase("BmoCartridge", false, true)]
        [TestCase("BmoCartridge", false, false)]
        [TestCase("RootBeerGuyCase", false, false, "book moved")]
        [TestCase("RootBeerGuyCase", false, false, "unmet trigger")]
        [TestCase("BmoCartridge", false, false, "other giver")]
        public void AcceptingASearchCreditsOnlyWhatTheSpeakerAcknowledgesBeforeTheFirstStep(
            string quest, bool book, bool priorFact, string change = null)
        {
            var saved = StoryletRegistry.GetAll();
            try
            {
                StoryletRegistry.Reset();
                StoryletRegistry.LoadFromJson(Resources.Load<TextAsset>("Content/Data/Storylets/" + quest).text);
                bool hallun = quest == "RootBeerGuyCase";
                using var f = new FirstHourGuidanceFixture(hallun ? "RootBeerGuy_Quest" : "BMO_Quest");
                if (book) f.Book();
                if (priorFact) NarrativeStatePart.Current.SetFact(hallun ? "rbg_gremlin_routed" : "bmo_stump_reached", 1);
                f.Node("Start");
                var sp = StoryletPart.Current;
                Assert.False(sp.IsQuestActive(quest));
                if (change == "book moved")
                {
                    var item = f.Book();
                    f.Node("Start");
                    item.GetPart<PhysicsPart>().InInventory = f.Speaker;
                }
                if (change == "unmet trigger")
                {
                    NarrativeStatePart.Current.SetFact("rbg_gremlin_routed", 1);
                    StoryletRegistry.FindQuest(quest).Stages[0].Objectives.Single(o => o.ID == "drive_off_gremlin")
                        .Triggers.Single().Value = "rbg_gremlin_routed:>=:2";
                }
                if (change == "other giver")
                {
                    NarrativeStatePart.Current.SetFact("bmo_stump_reached", 1);
                    f.Speaker.GetPart<QuestBeaconPart>().Quest = "RootBeerGuyCase";
                }
                var accepted = ConversationManager.VisibleChoices.Single(c => c.Target == "Accepted");
                int? tick = TurnManager.Active?.TickCount;
                Assert.True(ConversationManager.SelectChoice(ConversationManager.VisibleChoices.ToList().IndexOf(accepted)));
                Assert.AreEqual("Accepted", ConversationManager.CurrentNode.ID);
                Assert.AreEqual(tick, TurnManager.Active?.TickCount);
                Assert.True(sp.IsQuestActive(quest));
                Assert.False(sp.IsQuestCompleted(quest));
                bool ready = priorFact && (!hallun || book);
                var entry = CavesOfOoo.Rendering.QuestLogStateBuilder.Build(sp).Active.Single(e => e.QuestId == quest);
                Assert.AreEqual(ready ? 1 : 0, entry.CurrentStageIndex);
                if (!ready)
                {
                    bool Checked(string id) => entry.CurrentObjectives.Single(o => o.ObjectiveId == id).Done;
                    Assert.AreEqual(priorFact, Checked(hallun ? "drive_off_gremlin" : "reach_stump"));
                    if (hallun) Assert.AreEqual(book, Checked("find_notebook"));
                }
                f.Node("Start");
                Assert.AreEqual(ready, ConversationManager.VisibleChoices.Any(c => c.GetAction("CompleteQuest") == quest));
                Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "Accepted"));
                Assert.False(sp.IsQuestCompleted(quest), "The player still needs to report back.");
            }
            finally
            {
                StoryletRegistry.Reset();
                foreach (var story in saved) StoryletRegistry.Register(story);
            }
        }

        [Test] public void HallunOffersAVisualClueAndOnlyTheDistrictHeRemembers()
        {
            using (var f = new FirstHourGuidanceFixture("RootBeerGuy_Quest"))
            {
                StringAssert.Contains("two gold bands", f.Text);
                StringAssert.DoesNotContain("square", f.Text);
                f.Speaker.Properties["WitnessBookArea"] = "near the village square";
                f.Node("Searching");
                StringAssert.Contains("near the village square", f.Text);
                f.Book();
                StringAssert.DoesNotContain("square", f.Text);
                StringAssert.DoesNotContain("gold bands", f.Text);
            }
        }

        [Test] public void HallunStickyObjectiveRemainsFinishedEvenWhenBookIsNoLongerCarried()
        {
            using(var f=new FirstHourGuidanceFixture("RootBeerGuy_Quest"))
            {
                var state=new QuestState{QuestId="RootBeerGuyCase"};state.FinishedObjectives.Add("find_notebook");StoryletPart.Current.StartQuest(state);
                f.Node("Searching");StringAssert.DoesNotContain("Find my witness-book",f.Text);StringAssert.Contains("Drive off the soot gremlin",f.Text);
            }
        }
        [TestCase("BMO_Quest",120,40)][TestCase("RootBeerGuy_Quest",150,60)]
        public void AuthoredQuestRewardsAndReportGateRemainUnchanged(string conversation,int xp,int drams)
        {
            using(var f=new FirstHourGuidanceFixture(conversation))
            {
                var choice=ConversationManager.CurrentNode.Choices.Single(c=>c.Actions?.Any(a=>a.Key=="CompleteQuest")==true);
                Assert.AreEqual(xp.ToString(),choice.GetAction("AwardXP"));Assert.AreEqual(drams.ToString(),choice.GetAction("GiveDrams"));
                Assert.That(choice.GetPredicate("IfQuestStage"),Does.EndWith(":report"));
                Assert.False(ConversationManager.VisibleChoices.Contains(choice));
            }
        }
    }
}
