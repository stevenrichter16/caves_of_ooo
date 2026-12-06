using System.IO;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class QuillholdCollationTests
    {
        const string Concern = "quillhold.lamps", City = "Overworld.14.9.0", Entry = "quillhold.collation.entry";
        readonly string quest = ConcernRegistry.QuestIdFor(Concern);
        EntityFactory factory;
        Zone zone, priorActive;
        OverworldZoneManager world;
        Entity player, giver, scribe, copy;
        StoryletPart story;
        NarrativeStatePart ledger;

        [OneTimeSetUp] public void LoadFactory()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            FactionManager.Initialize(Resources.Load<TextAsset>("Content/Data/Factions").text);
        }

        [SetUp] public void SetUp()
        {
            priorActive = SettlementRuntime.ActiveZone;
            StoryletRegistry.Reset(); ConcernRegistry.LoadAll(); ReadableDocumentCatalog.ResetForTests();
            ConversationActions.Factory = factory;
            NarrativeStatePart.Current = ledger = new NarrativeStatePart();
            StoryletPart.Current = story = new StoryletPart();
            StoryletPart.LocalPlayer = player = factory.CreateEntity("Player");
            PlayerReputation.Reset(); MessageLog.Clear();
            world = new OverworldZoneManager(factory, 84);
            world.SetActiveZone(City);
            SettlementRuntime.ActiveZone = zone = world.ActiveZone;
            scribe = zone.GetReadOnlyEntitiesWithPart<ConversationPart>().Single(e => e.BlueprintName == "Scribe" && e.GetProperty("SettlementId") == City);
            HouseDramaLoader.LoadAll();
            Assert.True(new HouseDramaZoneBuilder("Thresker").BuildZone(zone, factory, new System.Random(84)));
            giver = zone.GetReadOnlyEntitiesWithPart<HouseDramaPart>().Single(e => e.GetPart<HouseDramaPart>().NpcId == "holt");
            Assert.AreEqual("Drama_Thresker_SilencedHelper", giver.GetPart<ConversationPart>().ConversationID);
            // Exercise the unstamped household layout still possible in an older save.
            giver.Properties.Remove("HouseDramaHomeZone");
            Assert.IsNull(giver.GetProperty("SettlementId"));
            var at = zone.GetEntityCell(giver);
            Assert.True(zone.AddEntity(player, at.X, at.Y));
            Assert.True(ConversationManager.StartConversation(giver, player));
            Assert.IsNull(ConcernConversation.Accept(giver, player, Concern));
            copy = zone.GetReadOnlyEntitiesWithPart<ReadableDocumentPart>().Single(e => e.GetPart<ReadableDocumentPart>().DocumentId == "codex-13");
        }

        [TearDown] public void TearDown()
        {
            HouseDramaRuntime.Reset();
            ConversationManager.EndConversation(); SettlementRuntime.ActiveZone = priorActive; SettlementManager.ResetCurrent();
            NarrativeStatePart.Current = null; StoryletPart.Current = null; StoryletPart.LocalPlayer = null;
            StoryletRegistry.Reset(); ConcernRegistry.Reset(); ConversationActions.Factory = null; MessageLog.Clear();
        }

        void Approach(Entity entity)
        {
            var at = zone.GetEntityCell(entity);
            if (zone.GetEntityCell(player) != at) Assert.True(zone.MoveEntity(player, at.X, at.Y));
            at.IsVisible = at.Explored = true;
        }

        void Read()
        {
            ConversationManager.EndConversation();
            Approach(copy);
            Assert.True(copy.GetPart<ReadableDocumentPart>().TryRead(player, zone));
            story.OnTickEnd(ledger);
            Assert.Zero(ledger.GetFact(Entry));
            Assert.False(world.SettlementManager.HasExistingCondition(City, "Quillhold.ReportCollated"));
            Assert.AreEqual(0, story.GetQuestState(quest).CurrentStageIndex);
        }

        void Status(Entity resident)
        {
            Approach(resident);
            Assert.True(ConversationManager.StartConversation(resident, player));
            Assert.IsNull(ConcernConversation.Open(resident, player, "status|" + Concern));
            ConversationManager.RefreshVisibleChoices();
        }

        ChoiceData Select(string text)
        {
            var choices = ConversationManager.VisibleChoices.ToList();
            var row = choices.Single(c => c.Text.Contains(text));
            Assert.True(ConversationManager.SelectChoice(choices.IndexOf(row)));
            return row;
        }

        [Test] public void ScribesGiveTheUsualPublicStartingPlaceBeforeReading()
        {
            var (x, y) = VillageBuilder.GetVillageSquareCenter();
            Assert.True(zone.GetCell(x, y).Objects.Any(e => e.BlueprintName == "Well" && e.HasPart<WellPart>()));
            var sheet = zone.GetEntityCell(copy);
            Assert.False(sheet.IsInterior);
            Assert.That(System.Math.Max(System.Math.Abs(sheet.X - x), System.Math.Abs(sheet.Y - y)), Is.LessThanOrEqualTo(4));

            var pitch = ConcernConversation.BuildNode("pitch|" + Concern, scribe, player).Text;
            Assert.That(pitch, Does.Contain("crossroads").And.Contain("loose sheet"));
            foreach (var resident in new[] { giver, scribe })
            {
                Status(resident);
                Assert.That(ConversationManager.CurrentNode.Text, Does.Contain("crossroads").And.Contain("well").And.Contain("loose sheet"));
            }
            Read();
            Status(scribe);
            Assert.That(ConversationManager.CurrentNode.Text, Does.Not.Contain("loose sheet"));
            Assert.True(ConversationManager.VisibleChoices.Any(row => row.Text.Contains("file my collation")));
        }

        [Test] public void DirectionsDoNotFollowALooseCopyOrRevealItsBearer()
        {
            Status(scribe);
            string publicWords = ConversationManager.CurrentNode.Text;
            Assert.That(publicWords, Does.Contain("start").And.Contain("loose sheet"));
            Assert.True(zone.MoveEntity(copy, 2, 2));
            Status(scribe);
            Assert.AreEqual(publicWords, ConversationManager.CurrentNode.Text);
            zone.RemoveEntity(copy);
            var satchel = factory.CreateEntity("FieldSatchel");
            Assert.True(satchel.GetPart<ContainerPart>().AddItem(copy));
            Assert.True(giver.GetPart<InventoryPart>().AddObject(satchel));
            ConcernWorld.OnZoneEntered(player, zone);
            Status(scribe);
            Assert.AreEqual(publicWords, ConversationManager.CurrentNode.Text);
            Assert.False(zone.GetReadOnlyEntities().Any(item => item.ID == copy.ID));
            Assert.Contains(copy, satchel.GetPart<ContainerPart>().Contents);
        }

        [Test] public void WithoutTheTownWellTheScribeStillSuggestsTheMiddleOfTown()
        {
            var (x, y) = VillageBuilder.GetVillageSquareCenter();
            var well = zone.GetCell(x, y).Objects.Single(e => e.BlueprintName == "Well");
            zone.RemoveEntity(well);
            Status(scribe);
            Assert.That(ConversationManager.CurrentNode.Text, Does.Contain("middle of town").And.Contain("loose sheet").And.Not.Contain("well"));
        }

        [Test] public void BuyersCanDistinguishLampOilFromWardOilBeforeSpendingDrams()
        {
            string lamp = factory.CreateEntity("LampOil").GetPart<RenderPart>().DisplayName;
            var ward = factory.CreateEntity("WardOil");
            string watch = ward.GetPart<RenderPart>().DisplayName;
            var pitch = ConcernConversation.BuildNode("pitch|" + Concern, scribe, player).Text.ToLowerInvariant();
            Assert.That(pitch, Does.Contain(lamp).And.Contain(watch).And.Contain("watch"));
            Status(scribe);
            string before = ConversationManager.CurrentNode.Text.ToLowerInvariant();
            Assert.That(before, Does.Contain(lamp).And.Contain(watch).And.Contain("watch").And.Contain("settled oil").And.Contain("one flask"));
            Assert.True(player.GetPart<InventoryPart>().AddObject(ward));
            Status(scribe);
            Assert.AreEqual(before, ConversationManager.CurrentNode.Text.ToLowerInvariant());
            Assert.False(ConversationManager.VisibleChoices.Any(row => row.GetAction(ConcernConversation.SupplyAction) != null));
            Assert.Contains(ward, player.GetPart<InventoryPart>().Objects);
        }

        [TestCase(1, "greater scraping", "blade cut into clean vellum", true)]
        [TestCase(2, "conservator’s recommendation", "recoverable line", false)]
        [TestCase(3, "without a marginal note", "margin clear", false)]
        public void ReadWalkFileAndClaimOnce(int entry, string choice, string receipt, bool useGiver)
        {
            Read();
            Entity resident = useGiver ? giver : scribe;
            if (!useGiver) Assert.AreNotSame(giver, scribe, "A second real resident can take the collation.");
            Status(resident);
            Select("file my collation");
            int ink = RentalSystem.GetInk(player);
            int xp = player.GetStat("Experience").BaseValue;
            var row = Select(choice);
            Assert.AreEqual(entry, ledger.GetFact(Entry));
            Assert.True(world.SettlementManager.HasExistingCondition(City, "Quillhold.ReportCollated"));
            Assert.False(world.SettlementManager.HasExistingCondition(City, "Quillhold.DesksLit"));
            Assert.That(ConversationManager.CurrentNode.Text, Does.Contain(receipt).And.Contain("either copy desk"));
            Assert.AreEqual(ink, RentalSystem.GetInk(player)); Assert.AreEqual(xp, player.GetStat("Experience").BaseValue);
            Assert.False(ConversationActions.TryExecuteAll(row.Actions, resident, player));
            using var memory = new MemoryStream(); ledger.Save(new SaveWriter(memory)); memory.Position = 0;
            var loaded = new NarrativeStatePart(); loaded.Load(new SaveReader(memory, factory));
            Assert.AreEqual(entry, loaded.GetFact(Entry));
            var report = Select("Glad to help");
            Assert.AreEqual(ink + 3, RentalSystem.GetInk(player)); Assert.AreEqual(xp + 50, player.GetStat("Experience").BaseValue);
            Assert.False(ConversationActions.TryExecuteAll(report.Actions, resident, player));
        }

        [Test] public void LeaveRegisterOpenAndGiveOilInstead()
        {
            Status(giver);
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Text.Contains("file my collation")));
            Read(); Status(giver);
            for (int i = 0; i < 3; i++) Assert.True(player.GetPart<InventoryPart>().AddObject(factory.CreateEntity("LampOil")));
            Select("file my collation");
            var old = ConversationManager.VisibleChoices.First();
            Select("Hold off");
            Assert.False(ConversationActions.TryExecuteAll(old.Actions, giver, player));
            Select("Hand over 3");
            Status(giver);
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Text.Contains("file my collation")));
            story.OnTickEnd(ledger);
            Assert.True(world.SettlementManager.HasExistingCondition(City, "Quillhold.DesksLit"));
            Assert.False(world.SettlementManager.HasExistingCondition(City, "Quillhold.ReportCollated"));
            Assert.Zero(ledger.GetFact(Entry));
        }

        [TestCase("speaker")][TestCase("dead")][TestCase("visitor")][TestCase("player")][TestCase("different world")]
        [TestCase("new ledger")][TestCase("new quest")][TestCase("paid oil")][TestCase("moved")]
        public void StaleFilingCannotChangeTheTown(string change)
        {
            Read(); Status(giver); Select("file my collation");
            var old = ConversationManager.VisibleChoices.First();
            Entity actor = player, speaker = giver;
            switch (change)
            {
                case "speaker": speaker = scribe; break;
                case "dead": giver.GetStat("Hitpoints").BaseValue = 0; break;
                case "visitor": giver.Properties["SettlementId"] = "Overworld.10.10.0"; break;
                case "player": actor = factory.CreateEntity("Player"); break;
                case "different world": new OverworldZoneManager(factory, 85); break;
                case "new ledger": NarrativeStatePart.Current = new NarrativeStatePart(); break;
                case "new quest": StoryletPart.Current = new StoryletPart(); break;
                case "paid oil": ledger.SetFact(ConcernRegistry.DoneFact(Concern, "oil"), 1); break;
                case "moved": var at = zone.GetEntityCell(player); Assert.True(zone.MoveEntity(player, at.X + 1, at.Y)); break;
            }
            Assert.False(ConversationActions.TryExecuteAll(old.Actions, speaker, actor));
            Assert.Zero(ledger.GetFact(Entry)); Assert.Zero(ledger.GetFact(ConcernRegistry.ApproachFact(Concern)));
            Assert.False(world.SettlementManager.HasExistingCondition(City, "Quillhold.ReportCollated"));
        }

        [Test] public void AForeignHouseHelperCannotUseTheOriginalGiversOldHomeFallback()
        {
            Read();
            var foreign = factory.CreateEntity("Scribe");
            foreign.AddPart(new HouseDramaPart { DramaID = "Thresker", NpcId = "holt", NpcRole = "SilencedHelper" });
            foreign.GetPart<ConversationPart>().ConversationID = "Drama_Thresker_SilencedHelper";
            Assert.True(zone.AddEntity(foreign, 21, 12));
            Status(foreign);
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Text.Contains("file my collation")));
            Status(giver); Select("file my collation"); Select("greater scraping");
            var receipt = ConversationManager.VisibleChoices.Single(row => row.GetAction(ConcernConversation.ReportAction) != null);
            Assert.False(ConversationActions.TryExecuteAll(receipt.Actions, foreign, player));
            Assert.False(story.IsQuestCompleted(quest));
            NarrativeStatePart.Current = new NarrativeStatePart();
            Assert.False(ConversationActions.TryExecuteAll(receipt.Actions, giver, player));
            NarrativeStatePart.Current = ledger;
            Status(giver);
            Assert.False(ConversationActions.TryExecuteAll(receipt.Actions, giver, player));
            Select("Glad to help");
            Assert.True(story.IsQuestCompleted(quest));
        }

        [Test] public void ASecondEntryAndOilCannotInterleaveWithFiling()
        {
            Read(); Status(giver);
            for (int i = 0; i < 3; i++) Assert.True(player.GetPart<InventoryPart>().AddObject(factory.CreateEntity("LampOil")));
            Select("file my collation");
            var second = ConversationManager.VisibleChoices.Single(row => row.Text.Contains("without a marginal note"));
            bool attempted = false;
            var previous = MessageLog.OnMessage;
            try
            {
                MessageLog.OnMessage = line =>
                {
                    if (attempted || !line.StartsWith("Objective complete")) return;
                    attempted = true;
                    Assert.False(ConversationActions.TryExecuteAll(second.Actions, giver, player));
                    Assert.IsNotNull(ConcernConversation.HandSupply(giver, player, Concern + "|oil"));
                };
                Select("greater scraping");
            }
            finally { MessageLog.OnMessage = previous; }
            Assert.True(attempted); Assert.AreEqual(1, ledger.GetFact(Entry));
            Assert.AreEqual(3, ConcernItems.CountCarried(player, "LampOil"));
            Assert.False(world.SettlementManager.HasExistingCondition(City, "Quillhold.DesksLit"));
        }

        [Test] public void OldReportReadyAndClosedWorkKeepTheirUnattributedRecord()
        {
            Read();
            // This is the exact old work transition; those saves carried no reader selection.
            Assert.True(story.FinishObjective(quest, "collate", player));
            Status(giver);
            Assert.That(ConversationManager.CurrentNode.ID, Does.Contain("report|"));
            Assert.That(ConversationManager.CurrentNode.Text, Does.Not.Contain("greater scraping").And.Not.Contain("recoverable line"));
            Select("Glad to help");
            Assert.True(story.IsQuestCompleted(quest));
            Assert.Zero(ledger.GetFact(Entry)); Assert.True(world.SettlementManager.HasExistingCondition(City, "Quillhold.ReportCollated"));
            Assert.IsNotNull(ConcernConversation.Open(giver, player, "collation|" + Concern));
        }
    }
}
