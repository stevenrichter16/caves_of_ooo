using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Tests
{
    public sealed class QuestJournalPagingTests
    {
        readonly InputTestFixture input = new InputTestFixture();
        readonly Dictionary<TileBase, char> glyphs = new Dictionary<TileBase, char>();
        Dictionary<string, StoryletData> registry, oldRegistry;
        bool oldLoaded;
        StoryletPart oldStory, story;
        Entity oldPlayer;
        NarrativeStatePart oldNarrative;
        GameObject host;
        QuestLogUI ui;
        Gamepad pad;
        sealed class Keys : IInputProbe
        {
            readonly KeyCode key;
            public Keys(KeyCode key) { this.key = key; }
            public bool GetKeyDown(KeyCode candidate) => candidate == key;
        }
        [SetUp] public void SetUp()
        {
            input.Setup();
            oldStory = StoryletPart.Current; oldPlayer = StoryletPart.LocalPlayer; oldNarrative = NarrativeStatePart.Current;
            registry = (Dictionary<string, StoryletData>)typeof(StoryletRegistry).GetField("_storylets", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            oldRegistry = new Dictionary<string, StoryletData>(registry);
            oldLoaded = (bool)typeof(StoryletRegistry).GetField("_loaded", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            StoryletRegistry.Reset(); StoryletPart.Current = story = new StoryletPart();
            StoryletPart.LocalPlayer = new Entity(); NarrativeStatePart.Current = null;
            host = new GameObject("quest journal paging"); ui = host.AddComponent<QuestLogUI>(); ui.Tilemap = host.AddComponent<Tilemap>();
            for (char c = ' '; c <= '~'; c++) { var tile = CP437TilesetGenerator.GetTextTile(c); Assert.NotNull(tile); glyphs[tile] = c; }
        }
        [TearDown] public void TearDown()
        {
            Object.DestroyImmediate(host); glyphs.Clear();
            StoryletPart.Current = oldStory; StoryletPart.LocalPlayer = oldPlayer; NarrativeStatePart.Current = oldNarrative;
            registry.Clear(); foreach (var pair in oldRegistry) registry.Add(pair.Key, pair.Value);
            typeof(StoryletRegistry).GetField("_loaded", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, oldLoaded);
            input.TearDown();
        }
        void LongJournal()
        {
            var objectives = new List<QuestObjectiveData>();
            for (int i = 0; i < 45; i++) objectives.Add(new QuestObjectiveData { ID = "obj" + i,
                Text = "Objective " + i + ": follow the old path beyond the hedge and carry the permitted sample back to the person beside the well. TAIL" + i + "." });
            StoryletRegistry.Register(new StoryletData { ID = "LongJourney", Quest = new QuestData { Stages = new List<QuestStageData> {
                new QuestStageData { ID = "outbound", Objectives = objectives }, new QuestStageData { ID = "FinalStage" } } } });
            story.StartQuest(new QuestState { QuestId = "LongJourney" });
            story.StartQuest(new QuestState { QuestId = "FinalActiveQuest" });
            story.UndertakeAct("closed", "ClosedHistory"); Assert.True(story.CloseAct("closed"));
            story.UndertakeAct("refused", "RefusedHistory"); Assert.True(story.RefuseAct("refused"));
            story.UndertakeAct("unspoken", "UnspokenHistory");
        }
        void Notes()
        {
            for (int i = 0; i < 17; i++) StoryletPart.LocalPlayer.Properties["RegionalTravelNote:" + i] = JsonUtility.ToJson(new RegionalTravelLead {
                DestinationName = "Recorded destination " + i + " beside a long and winding road across the low fields", OriginZoneID = "Overworld.1.1.0", DestinationZoneID = "Overworld.10." + i + ".0" });
        }
        void Key(KeyCode key) => Assert.True(ui.HandleInput(new Keys(key)));
        string Screen()
        {
            var result = new StringBuilder();
            for (int y = 0; y < 45; y++) { for (int x = 0; x < 80; x++) { var t = ui.Tilemap.GetTile(new Vector3Int(x, 44 - y, 0)); result.Append(t != null && glyphs.TryGetValue(t, out char c) ? c : ' '); } result.Append('\n'); }
            return result.ToString();
        }
        [TestCase(true)]
        [TestCase(false)]
        public void AlternativeWaysToFinishAreDistinctFromOptionalExtras(bool alternatives)
        {
            ui.Open();
            var stage = new QuestLogStageRow("work", QuestLogStageStatus.Current);
            var objectives = new[] {
                new QuestLogObjectiveRow("a", "Read the slate", false, true),
                new QuestLogObjectiveRow("b", "Talk to the innkeeper", false, true)
            };
            var entry = new QuestLogActiveEntry("sample", "work", 0, 0, new[] { stage }, objectives,
                chooseOneApproach: alternatives);
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(QuestLogUI).GetField("_snapshot", hidden).SetValue(ui, new QuestLogSnapshot(new[] { entry }, null));
            typeof(QuestLogUI).GetMethod("Render", hidden).Invoke(ui, null);
            string shown = Screen();
            StringAssert.Contains("Read the slate", shown);
            StringAssert.Contains("Talk to the innkeeper", shown);
            Assert.AreEqual(alternatives, shown.Contains("One approach is enough"));
            Assert.AreEqual(!alternatives, shown.Contains("(optional)"));
        }

        [Test] public void EveryWrappedObjectiveAndAllHistorySectionsAreReachableWithoutChangingStateOrTime()
        {
            LongJournal(); int? tick = TurnManager.Active?.TickCount; ui.Open();
            var first = Screen(); StringAssert.DoesNotContain("TAIL44", first);
            var pages = new List<string>();
            for (int i = 0; i < 14; i++) { pages.Add(Screen()); Key(KeyCode.PageDown); }
            string all = string.Join("\n", pages);
            for (int i = 0; i < 45; i++) StringAssert.Contains("TAIL" + i + ".", all);
            foreach (string s in new[] { "FinalStage", "FinalActiveQuest", "ClosedHistory", "UnspokenHistory", "RefusedHistory" }) StringAssert.Contains(s, all);
            Assert.Greater(pages.Distinct().Count(), 1);
            foreach (string page in pages) { StringAssert.Contains("QUEST LOG", page); StringAssert.Contains("1 closed  1 refused  3 open", page); }
            Assert.AreEqual(2, story.GetActiveQuests().Count); Assert.AreEqual(ClosureState.Refused, story.GetClosure("refused").State);
            Assert.AreEqual(tick, TurnManager.Active?.TickCount);
        }
        [Test] public void PageBoundariesClampAndReopeningResetsTheQuestPage()
        {
            LongJournal(); ui.Open(); string first = Screen(); Key(KeyCode.PageUp); Assert.AreEqual(first, Screen());
            Key(KeyCode.PageDown); Assert.AreNotEqual(first, Screen());
            for (int i = 0; i < 15; i++) Key(KeyCode.PageDown);
            string last = Screen(); Key(KeyCode.PageDown); Assert.AreEqual(last, Screen());
            Key(KeyCode.PageUp); Assert.AreNotEqual(last, Screen());
            ui.Close(); ui.Open(); Assert.AreEqual(first, Screen());
        }
        [Test] public void FieldNotesPointToHeardWordsEvenAfterSeveralPagesOfDirections()
        {
            Notes();
            KnowledgePart.Teach(StoryletPart.LocalPlayer, "vex.sael.war-camps", 3);
            ui.Open();
            Key(KeyCode.Tab);
            string first = Screen();
            StringAssert.Contains("Conversations p.", first);
            StringAssert.DoesNotContain("Valdris", first);
            for (int i = 0; i < 12 && !Screen().Contains("spear racks"); i++) Key(KeyCode.RightArrow);
            string page = Screen();
            StringAssert.Contains("Conversations p." + (ui.NotesPage + 1), page);
            StringAssert.Contains("Heard in conversation", page);
            StringAssert.Contains("spear racks", page);
            StringAssert.DoesNotContain("Valdris", page);
        }

        [Test] public void NotesAndQuestPagePositionsRemainIndependentAcrossTabs()
        {
            LongJournal(); Notes(); ui.Open(); string first = Screen(); Key(KeyCode.RightArrow); string questPage = Screen(); Assert.AreNotEqual(first, questPage);
            Key(KeyCode.Tab); Assert.True(ui.NotesVisible); Key(KeyCode.RightArrow); Assert.Greater(ui.NotesPage, 0); string notePage = Screen();
            Key(KeyCode.Tab); StringAssert.Contains("Supper at Sill", Screen());
            Key(KeyCode.Tab); Assert.False(ui.NotesVisible); Assert.AreEqual(questPage, Screen());
            Key(KeyCode.Tab); Assert.AreEqual(notePage, Screen());
            Key(KeyCode.LeftArrow); Assert.Zero(ui.NotesPage);
        }
        [Test] public void NativeShouldersReachTheNextQuestPageAndYAndBRetainTheirMeaning()
        {
            LongJournal(); pad = InputSystem.AddDevice<Gamepad>(); pad.MakeCurrent();
            State(new GamepadState()); NativeGamepadInput.SetContext(GamepadInputContext.Menu); State(new GamepadState()); ui.Open();
            string first = Screen(); Press(GamepadButton.RightShoulder); Assert.AreNotEqual(first, Screen());
            Press(GamepadButton.LeftShoulder); Assert.AreEqual(first, Screen());
            Press(GamepadButton.North); Assert.True(ui.NotesVisible);
            Press(GamepadButton.East); Assert.False(ui.IsOpen);
        }
        [TestCase(false)] [TestCase(true)] public void EmptyAndShortJournalsStayOnOnePage(bool shortQuest)
        {
            if (shortQuest) story.StartQuest(new QuestState { QuestId = "ShortQuest" });
            ui.Open(); string first = Screen(); StringAssert.Contains("page 1 / 1", first);
            Key(KeyCode.PageDown); Assert.AreEqual(first, Screen()); Key(KeyCode.PageUp); Assert.AreEqual(first, Screen());
        }
        [Test] public void ExistingTravelerCanDiscoverTrackAndUnpinSupperWithoutSpendingATurn()
        {
            int? before = TurnManager.Active?.TickCount;
            ui.Open();
            StringAssert.Contains("Learn", Screen());
            Key(KeyCode.L);
            StringAssert.Contains("Supper at Sill", Screen());
            Assert.False(story.IsQuestActive("LearnSupperAtSill"));
            Key(KeyCode.Return);
            Assert.True(story.IsQuestActive("LearnSupperAtSill"));
            Assert.AreEqual("LearnSupperAtSill", StoryletPart.LocalPlayer.GetProperty("Learn.Tracked"));
            ui.Close(); ui.Open(); Key(KeyCode.L); Key(KeyCode.Return);
            Assert.IsNull(StoryletPart.LocalPlayer.GetProperty("Learn.Tracked"));
            Assert.True(story.IsQuestActive("LearnSupperAtSill"));
            Assert.True(story.ReadLedger().Clean, "A voluntary tutorial must never block the ending.");
            story.CompleteQuest("LearnSupperAtSill");
            Assert.IsNull(story.GetClosure("LearnSupperAtSill"));
            Assert.AreEqual(before, TurnManager.Active?.TickCount);
        }

        [Test] public void FirstPlantingExplainsWhatMakesGrowthPauseBeforeTakingTheLesson()
        {
            ui.Open();
            Key(KeyCode.L);
            Key(KeyCode.DownArrow);
            Key(KeyCode.DownArrow);
            string text = Screen();
            StringAssert.Contains("Your first planting", text);
            StringAssert.Contains("soil dries", text);
            Assert.False(story.IsQuestActive(GuidedLesson.Plant));
        }

        [Test] public void EveryLearnQuestHasANamedObjectiveAndDirectionsBeforeEnrollment()
        {
            StoryletRegistry.LoadAll();
            foreach (var lesson in GuidedLesson.All)
            {
                var entry = StoryletRegistry.FindQuest(lesson.Id);
                Assert.NotNull(entry,lesson.Id);
                Assert.AreEqual(lesson.Title,entry.Name);
                Assert.IsNotEmpty(entry.Stages.Single().Objectives.Single().Text);
                Assert.IsNotEmpty(lesson.Next(StoryletPart.LocalPlayer).Direction);
                Assert.False(story.IsQuestActive(lesson.Id));
            }
        }

        [TestCase(1, "1 lesson")]
        [TestCase(4, "4 lessons")]
        public void JournalCountsLessonsSeparatelyFromPromisesToOthers(int count, string label)
        {
            StoryletRegistry.LoadAll();
            story.UndertakeAct("help", "A request");
            Assert.True(story.CloseAct("help"));
            foreach (var lesson in GuidedLesson.All.Take(count))
                story.MarkQuestCompleted(lesson.Id);
            story.StartQuest(new QuestState { QuestId = GuidedLesson.Workbench });
            ui.Open();
            var shown = Screen();
            StringAssert.Contains("Commitments  1 closed  0 refused  0 open", shown);
            StringAssert.Contains("From book to workbench (lesson)", shown);
            StringAssert.Contains($"COMPLETED ({count + 1} including {label})", shown);
            Assert.AreEqual(count + 1, QuestLogStateBuilder.Build(story).CompletedCount);
            Assert.AreEqual(1, story.Ledger.Count);
        }

        [Test] public void CompletedSupperKeepsItsInstructionsWithoutRestartingTheQuest()
        {
            StoryletRegistry.LoadAll();
            GuidedLesson.All[0].Toggle(StoryletPart.LocalPlayer);
            story.CompleteQuest(GuidedLesson.Supper, StoryletPart.LocalPlayer);
            ui.Open(); Key(KeyCode.L);
            StringAssert.Contains("How to do this again", Screen());
            StringAssert.Contains("Cook", Screen());
            Key(KeyCode.Return);
            Assert.True(story.IsQuestCompleted(GuidedLesson.Supper));
            Assert.IsNull(GuidedLesson.Tracked(StoryletPart.LocalPlayer));
        }

        [Test] public void WorkbenchStartsWithTheBookUnlessTheHoeRecipeIsAlreadyKnown()
        {
            var lesson = GuidedLesson.All.Single(l => l.Title == "From book to workbench");
            var actor = StoryletPart.LocalPlayer;
            StringAssert.Contains("book", lesson.Next(actor).Direction.ToLowerInvariant());
            actor.AddPart(new RecipeKnowledgePart { KnownIds = new[] { "make_wooden_hoe" } });
            StringAssert.Contains("timber", lesson.Next(actor).Direction.ToLowerInvariant());
        }

        [TestCase(10)] [TestCase(11)] [TestCase(15)]
        public void WorkbenchGuidesToAnAccessibleGroundBookWithoutRequiringPickup(int bookX)
        {
            var lesson = GuidedLesson.All.Single(l => l.Id == GuidedLesson.Workbench);
            var zone = WorkbenchGround();
            var book = PlaceWorkbenchBook(zone, bookX);
            var step = lesson.Next(StoryletPart.LocalPlayer);
            Assert.AreSame(zone.GetEntityCell(book), step.Target);
            if (bookX <= 11)
            {
                StringAssert.Contains("Use C", step.Direction);
                StringAssert.Contains("choose Read", step.Direction);
                StringAssert.Contains("Everything here", step.Direction);
                StringAssert.DoesNotContain("pick it up", step.Direction);
                Assert.True(WorldInteractionSystem.GatherActions(book, StoryletPart.LocalPlayer)
                    .Any(row => row.Name == RecipeBookPart.ReadCommand && !row.IsDisabled));
            }
            else StringAssert.Contains("Walk east", step.Direction);
            Assert.False(StoryletPart.LocalPlayer.HasPart<RecipeKnowledgePart>());
            Assert.IsEmpty(StoryletPart.LocalPlayer.GetPart<InventoryPart>().Objects);
            Assert.AreSame(zone.GetCell(bookX, 10), zone.GetEntityCell(book));
        }

        [TestCase("hidden")] [TestCase("unexplored")] [TestCase("out of sight")]
        [TestCase("owned")] [TestCase("unrelated lessons")]
        public void WorkbenchDoesNotPointToUnknownPrivateOrUnhelpfulGroundBooks(string condition)
        {
            var zone = WorkbenchGround();
            var book = PlaceWorkbenchBook(zone, 11);
            var cell = zone.GetEntityCell(book);
            if (condition == "hidden") book.GetPart<RenderPart>().Visible = false;
            if (condition == "unexplored") cell.Explored = false;
            if (condition == "out of sight") cell.IsVisible = false;
            if (condition == "owned") book.Properties["OwnerID"] = "someone else";
            if (condition == "unrelated lessons")
            {
                book.GetPart<RecipeBookPart>().TeachAll = false;
                book.GetPart<RecipeBookPart>().RecipeIds = "bandage";
            }
            var step = GuidedLesson.All.Single(l => l.Id == GuidedLesson.Workbench).Next(StoryletPart.LocalPlayer);
            Assert.IsNull(step.Target);
            StringAssert.Contains("Find your God Recipe Book", step.Direction);
        }

        [Test] public void WorkbenchSkipsPrivateBooksAndPreservesPackAndPackedBookGuidance()
        {
            var lesson = GuidedLesson.All.Single(l => l.Id == GuidedLesson.Workbench);
            var zone = WorkbenchGround();
            PlaceWorkbenchBook(zone, 11).Properties["OwnerID"] = "someone else";
            var publicBook = PlaceWorkbenchBook(zone, 14);
            Assert.AreSame(zone.GetEntityCell(publicBook), lesson.Next(StoryletPart.LocalPlayer).Target);

            var pack = StoryletPart.LocalPlayer.GetPart<InventoryPart>();
            var carried = WorkbenchBook("carried book");
            Assert.True(pack.AddObject(carried));
            var packedStep = lesson.Next(StoryletPart.LocalPlayer);
            Assert.IsNull(packedStep.Target);
            StringAssert.Contains("Select carried book", packedStep.Direction);
            StringAssert.Contains("Read action", packedStep.Direction);

            var satchel = new Entity { ID = "lesson-satchel", BlueprintName = "FieldSatchel" };
            satchel.AddPart(new PhysicsPart { Takeable = true });
            satchel.AddPart(new RenderPart { DisplayName = "field satchel" });
            satchel.AddPart(new ContainerLoadPart());
            satchel.AddPart(new ContainerPart());
            Assert.True(pack.RemoveObject(carried));
            Assert.True(satchel.GetPart<ContainerPart>().AddItem(carried));
            Assert.True(pack.AddObject(satchel));
            var storedStep = lesson.Next(StoryletPart.LocalPlayer);
            Assert.IsNull(storedStep.Target);
            StringAssert.Contains("Take the recipe book out of field satchel", storedStep.Direction);
            Assert.AreSame(satchel, carried.GetPart<PhysicsPart>().InInventory);
        }

        Zone WorkbenchGround()
        {
            var actor = StoryletPart.LocalPlayer;
            actor.ID = "workbench-reader";
            actor.AddPart(new PhysicsPart());
            actor.AddPart(new InventoryPart { MaxWeight = 100 });
            var zone = new Zone("workbench lesson");
            Assert.True(zone.AddEntity(actor, 10, 10));
            return zone;
        }
        static Entity WorkbenchBook(string name)
        {
            var book = new Entity { ID = name, BlueprintName = RecipeBookPart.StarterBlueprint };
            book.AddPart(new PhysicsPart { Takeable = true });
            book.AddPart(new RenderPart { DisplayName = name, Visible = true });
            book.AddPart(new RecipeBookPart { TeachAll = true });
            return book;
        }
        static Entity PlaceWorkbenchBook(Zone zone, int x)
        {
            var book = WorkbenchBook("ground book " + x);
            Assert.True(zone.AddEntity(book, x, 10));
            zone.GetCell(x, 10).IsVisible = zone.GetCell(x, 10).Explored = true;
            return book;
        }

        void State(GamepadState state) { InputSystem.QueueStateEvent(pad, state); InputSystem.Update(); InputHelper.GetKey(KeyCode.None); }
        void Press(GamepadButton button) { State(new GamepadState()); State(new GamepadState().WithButton(button)); Assert.True(ui.HandleInput()); State(new GamepadState()); }
    }
}
