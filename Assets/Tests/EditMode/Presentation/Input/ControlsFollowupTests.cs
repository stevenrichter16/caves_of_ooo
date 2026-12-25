using System.Linq;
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
    public class ControlsFollowupTests : LookKeyFixture
    {
        InputHandler input;
        QuestLogUI journal;
        StoryletPart previousStory;
        Entity previousPlayer;

        [SetUp]
        public void SetUpControls()
        {
            previousPlayer = StoryletPart.LocalPlayer;
            previousStory = StoryletPart.Current;
            StoryletPart.LocalPlayer = Player;
            StoryletPart.Current = new StoryletPart();
            // LookKeyFixture.Input() turns off repeat gating. Use the shipped component defaults.
            input = Component<InputHandler>();
            input.PlayerEntity = Player;
            input.CurrentZone = Zone;
            input.TurnManager = new TurnManager();
            input.TurnManager.AddEntity(Player);
            input.TurnManager.ProcessUntilPlayerTurn();
            input.WorldActionMenuUI = Component<WorldActionMenuUI>();
            input.PickupUI = Component<PickupUI>();
            input.PickupUI.PlayerEntity = Player;
            input.PickupUI.CurrentZone = Zone;
            input.EntityFactory = Factory;
            input.QuestLogUI = journal = input.gameObject.AddComponent<QuestLogUI>();
            journal.Tilemap = Tiles();
            for (int x = 8; x <= 14; x++)
                for (int y = 9; y <= 11; y++)
                    Zone.GetCell(x,y).IsVisible = Zone.GetCell(x,y).Explored = true;
            Assert.AreEqual(.12f, input.MoveRepeatDelay);
            Set(input, "_lastMoveTime", -999f);
        }

        [TearDown]
        public void RestoreStory()
        {
            StoryletPart.LocalPlayer = previousPlayer;
            StoryletPart.Current = previousStory;
            if (journal && journal.GameplayCamera)
            {
                var texture = journal.GameplayCamera.targetTexture;
                journal.GameplayCamera.targetTexture = null;
                Object.DestroyImmediate(texture);
            }
        }

        (int,int,(int,int)) StateNow() =>
            (input.TurnManager.TickCount, input.TurnManager.GetEnergy(Player), Zone.GetEntityPosition(Player));

        // Backdate only the last dispatch, so the real keyboard edges and time comparison run.
        void Elapsed(int ms) => Set(input, "_lastMoveTime", Time.time - ms / 1000f);
        void Tap(Key key, int ms = 250) => Press(key, () => { Elapsed(ms); Tick(input); });

        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void FinishingChatReleasesLookButBackingOutOfTheMenuKeepsIt(bool look, bool escape)
        {
            var talk = new ConversationData { ID = "ChatFromLook" };
            talk.Nodes.Add(new NodeData
            {
                ID = "Start", Text = "What brings you here this morning?", AllowEscape = true,
                Choices = new System.Collections.Generic.List<ChoiceData> { new ChoiceData { Text = "Farewell.", Target = "End" } }
            });
            ConversationLoader.Register(talk);
            var speaker = Item("Elder");
            speaker.GetPart<ConversationPart>().ConversationID = talk.ID;
            Assert.True(Zone.AddEntity(speaker, 11, 10));
            input.DialogueUI = Component<DialogueUI>();
            input.DialogueUI.Tilemap = Tiles();
            input.DialogueUI.PopupCamera = OutsideCamera();
            var before = StateNow();
            if (look)
            {
                Tap(Key.L);
                Tap(Key.RightArrow);
                Tap(Key.Enter);
                Assert.AreEqual("WorldActionMenuOpen", Mode(input));
                Tap(Key.Escape);
                Assert.AreEqual("LookMode", Mode(input));
                Assert.True(Cursor(input).Active);
                Assert.AreEqual((11, 10), (Cursor(input).X, Cursor(input).Y));
                Tap(Key.Enter);
            }
            else
            {
                Tap(Key.C);
                Tap(Key.RightArrow);
            }
            Assert.AreEqual("WorldActionMenuOpen", Mode(input));
            Tap(Key.C);
            Assert.AreEqual("DialogueOpen", Mode(input));
            if (!escape) Tap(Key.Space);
            Tap(escape ? Key.Escape : Key.A);
            Assert.AreEqual("Normal", Mode(input));
            Assert.False(Cursor(input).Active, "a conversation has no Look cursor to return to");
            Assert.AreEqual(before, StateNow());
            Tap(Key.L);
            Assert.AreEqual((10, 10), (Cursor(input).X, Cursor(input).Y));
            Tap(Key.Escape);
            Assert.AreEqual(before, StateNow());
        }

        [Test, Combinatorial]
        public void FastInteractionUsesEachNewKeyOnce(
            [Values(Key.D, Key.RightArrow, Key.L, Key.B, Key.Period, Key.Numpad5)] Key key,
            [Values(30,60,100,150,250)] int ms)
        {
            var chest = Item("Chest");
            var dagger = Item("Dagger");
            var container = chest.GetPart<ContainerPart>();
            Assert.True(container.AddItem(dagger));
            var (x,y) = key == Key.B ? (9,11) : key == Key.Period || key == Key.Numpad5 ? (10,10) : (11,10);
            Assert.True(Zone.AddEntity(chest,x,y));
            var before = StateNow();
            int hp = chest.GetPart<DestructiblePart>().HP;
            Tap(Key.C);
            Assert.AreEqual("AwaitingTalkDirection", Mode(input));
            Keys(Key.C,key); // second down before releasing the first
            Elapsed(ms);
            Tick(input);
            Assert.AreEqual("WorldActionMenuOpen", Mode(input));
            Assert.AreSame(chest,input.WorldActionMenuUI.SelectedTarget);
            AssertHeld(key);
            Elapsed(250);
            Tick(input);
            Assert.AreEqual("OpenContainer", input.WorldActionMenuUI.HighlightedAction.Command);
            Tap(Key.Enter,ms);
            Assert.AreEqual("PickupOpen", Mode(input));
            AssertHeld(Key.Enter);
            Elapsed(250);
            Tick(input);
            Assert.True(input.PickupUI.IsOpen);
            Assert.AreSame(dagger,container.Contents.Single());
            Assert.False(Inventory.Contains(dagger));
            Assert.AreEqual(hp,chest.GetPart<DestructiblePart>().HP);
            Assert.AreEqual(before,StateNow());
        }

        [TestCase(30)] [TestCase(60)] [TestCase(100)] [TestCase(150)] [TestCase(250)]
        public void CancelThenLookAndQuickLearnStayLocal(int ms)
        {
            var before = StateNow();
            Tap(Key.C);
            Tap(Key.Escape,ms);
            Assert.AreEqual("Normal",Mode(input));
            Tap(Key.L,ms);
            Assert.AreEqual("LookMode",Mode(input));
            Tap(Key.Escape,ms);
            Tap(Key.Q,ms);
            Assert.AreEqual("QuestLogOpen",Mode(input));
            Tap(Key.L,ms);
            Assert.AreEqual(2,Get(journal,"_section"));
            Keys(Key.L,Key.Escape);
            Elapsed(ms);
            Tick(input);
            Keys(Key.L);
            Elapsed(250);
            Tick(input);
            Assert.AreEqual("Normal",Mode(input));
            Assert.False(Cursor(input).Active);
            Assert.AreEqual(before,StateNow());
        }

        [TestCase(30)] [TestCase(60)] [TestCase(100)] [TestCase(150)] [TestCase(250)]
        public void LearnCanOpenImmediatelyFromTheJournal(int ms)
        {
            var before = StateNow();
            Tap(Key.Q);
            Tap(Key.L,ms);
            Assert.AreEqual("QuestLogOpen",Mode(input));
            Assert.AreEqual(2,Get(journal,"_section"));
            Assert.AreEqual(before,StateNow());
        }

        [Test]
        public void HeldStepNeverAnswersInteractionOrWalksIntoTheChestOnCancel()
        {
            var chest = Item("Chest");
            Assert.True(Zone.AddEntity(chest,12,10));
            int hp = chest.GetPart<DestructiblePart>().HP;
            Tap(Key.D);
            Assert.AreEqual((11,10),Zone.GetEntityPosition(Player));
            var before = StateNow();
            Keys(Key.D,Key.C);
            Elapsed(30);
            Tick(input);
            Assert.AreEqual("AwaitingTalkDirection",Mode(input));
            Keys(Key.D);
            Elapsed(250);
            Tick(input);
            Assert.AreEqual("AwaitingTalkDirection",Mode(input));
            Tap(Key.D,30);
            Assert.AreEqual("WorldActionMenuOpen",Mode(input));
            Keys(Key.D,Key.Escape);
            Elapsed(30);
            Tick(input);
            Assert.AreEqual("Normal",Mode(input));
            Keys(Key.D);
            Elapsed(250);
            Tick(input);
            Assert.AreEqual(before,StateNow());
            Assert.AreEqual(hp,chest.GetPart<DestructiblePart>().HP);
            Tap(Key.A);
            Assert.AreEqual((10,10),Zone.GetEntityPosition(Player));
        }

        [Test]
        public void MovementRepeatAndWaitKeepIndependentCadences()
        {
            Tap(Key.D);
            var afterStep = StateNow();
            AssertHeld(Key.D);
            Elapsed(100);
            Tick(input);
            Assert.AreEqual(afterStep,StateNow());
            AssertHeld(Key.D);
            Elapsed(150);
            Tick(input);
            Assert.AreEqual((12,10),Zone.GetEntityPosition(Player));
            Tap(Key.Period);
            var afterWait = StateNow();
            AssertHeld(Key.Period);
            Set(input,"_lastWaitTime",Time.time - .060f);
            Tick(input);
            Assert.AreEqual(afterWait,StateNow());
            AssertHeld(Key.Period);
            Elapsed(110);
            Set(input,"_lastWaitTime",Time.time - .110f);
            Tick(input);
            Assert.Greater(input.TurnManager.TickCount,afterWait.Item1);
        }

        [TestCase(Key.Period)] [TestCase(Key.Numpad5)]
        public void HeldUnderfootKeyDoesNotBecomeWaitAfterMenuCancel(Key key)
        {
            Assert.True(Zone.AddEntity(Item("Chest"),10,10));
            var before = StateNow();
            Tap(Key.C);
            Tap(key,30);
            Keys(key,Key.Escape);
            Elapsed(30);
            Tick(input);
            Assert.AreEqual("Normal",Mode(input));
            Keys(key);
            Elapsed(250);
            Tick(input);
            Assert.AreEqual(before,StateNow());
            Tap(key);
            Assert.Greater(input.TurnManager.TickCount,before.Item1);
        }

        Entity WestChest()
        {
            var chest = Item("Chest");
            chest.GetPart<RenderPart>().DisplayName = "West chest";
            Assert.True(Zone.AddEntity(chest,9,10));
            return chest;
        }

        [TestCase(Key.D)] [TestCase(Key.A)] [TestCase(Key.Period)]
        public void LessonPriorityGuidesWithoutSelecting(Key choice)
        {
            bool here = choice == Key.Period;
            var book = TrackBook(here ? 0 : 1,0);
            var chest = WestChest();
            var hp = chest.GetPart<DestructiblePart>().HP;
            var before = StateNow();
            Assert.That(Draw(), Does.Contain(here ? "C then Period" : "C then D"));
            Tap(Key.C);
            Tap(Key.C,30);
            var hint = input.QueryWorldGuide(Zone,Player);
            Assert.That(hint.Summary.ToLowerInvariant(), Does.Contain("recipe book"));
            Assert.That(hint.Keys, Does.Contain(here ? "Period underfoot" : "D east").And.Contain("Any direction"));
            Tap(choice,30);
            Assert.AreEqual("WorldActionMenuOpen", Mode(input));
            Assert.AreSame(choice == Key.A ? chest : book, input.WorldActionMenuUI.SelectedTarget);
            Assert.AreEqual(hp, chest.GetPart<DestructiblePart>().HP);
            Assert.AreSame(Zone.GetCell(here ? 10 : 11,10),Zone.GetEntityCell(book));
            Assert.False(Inventory.Contains(book));
            Assert.False(GuidedLesson.KnowsHoe(Player));
            Assert.AreEqual(before, StateNow());
        }

        [TestCase("remove")] [TestCase("hide")] [TestCase("owned")] [TestCase("untrack")]
        public void LessonPriorityLosesItsTargetWithoutRedirecting(string reason)
        {
            var book = TrackBook(1,0);
            WestChest();
            var before = StateNow();
            Tap(Key.C);
            Assert.That(input.QueryWorldGuide(Zone,Player).Keys, Does.Contain("D east"));
            if (reason=="remove") Zone.RemoveEntity(book);
            if (reason=="hide") book.GetPart<RenderPart>().Visible=false;
            if (reason=="owned") book.SetTag("NoTake");
            if (reason=="untrack") GuidedLesson.Tracked(Player).Toggle(Player);
            var hint = input.QueryWorldGuide(Zone,Player);
            Assert.That(hint.Keys, Does.Contain("Any direction").And.Not.Contain("D east").And.Not.Contain("A west"));
            Assert.That(hint.Summary.ToLowerInvariant(), Does.Not.Contain("book").And.Not.Contain("chest"));
            Tap(Key.Escape,30);
            Tap(Key.L,30);
            Assert.AreEqual("LookMode",Mode(input));
            Assert.AreEqual(before,StateNow());
        }

        [TestCase("none")] [TestCase("distant")] [TestCase("inventory")] [TestCase("hidden")]
        public void LessonPriorityLeavesOrdinarySuggestionsAlone(string kind)
        {
            WestChest();
            if (kind=="distant") TrackBook(3,0);
            if (kind=="hidden") TrackBook(1,0).GetPart<RenderPart>().Visible=false;
            if (kind=="inventory")
            {
                SetupCamera();
                Give(Player,"Hearthbulb");
                Assert.True(Zone.AddEntity(Item("Campfire"),11,10));
                GuidedLesson.All.Single(l=>l.Id==GuidedLesson.Supper).Toggle(Player);
                Assert.That(Draw(), Does.Contain("pack"));
                Assert.True(Edge.isActiveAndEnabled);
            }
            Tap(Key.C);
            var hint = input.QueryWorldGuide(Zone,Player);
            Assert.AreEqual("West chest",hint.Summary);
            Assert.That(hint.Keys, Does.Contain("A west"));
        }

        void SetupCamera()
        {
            var camera = journal.GameplayCamera = OutsideCamera();
            camera.targetTexture = new RenderTexture(1024,640,0);
            camera.orthographicSize = 20;
            camera.aspect = 1.6f;
            camera.transform.position = new Vector3(24, CavesOfOoo.Core.Zone.Height - 17, -10);
        }

        Entity TrackBook(int dx, int dy)
        {
            SetupCamera();
            var book = Item("GodRecipeBook");
            Assert.True(Zone.AddEntity(book, 10+dx, 10+dy));
            GuidedLesson.All.Single(l => l.Id == GuidedLesson.Workbench).Toggle(Player);
            return book;
        }

        string Draw()
        {
            Call(journal, "LateUpdate");
            var label = (Text)Get(journal, "_guideText");
            return label && label.isActiveAndEnabled ? label.text : "";
        }

        Image Edge => ((Image[])Get(journal, "_markerEdges"))[0];

        [Test]
        public void CursorDoesNotDragTheLessonMarkerAndActionsTemporarilyHideIt()
        {
            TrackBook(1,0);
            var before = StateNow();
            var normal = Draw();
            Assert.True(Edge.isActiveAndEnabled);
            Vector2 position = Edge.rectTransform.anchoredPosition;
            Tap(Key.L);
            Assert.That(Draw(), Does.Contain("From book to workbench").And.Not.Contain("Press C"));
            Assert.True(Edge.isActiveAndEnabled);
            Tap(Key.RightArrow);
            Assert.That(Draw(), Does.Contain("Enter").And.Not.Contain("Press C"));
            Assert.That(input.QueryWorldGuide(Zone, Player).Summary, Does.Contain("recenter"));
            Tap(Key.DownArrow);
            Assert.That(Draw(), Does.Not.Contain("Enter"));
            Assert.AreEqual(position, Edge.rectTransform.anchoredPosition);
            Assert.AreEqual((11,11), (Cursor(input).X, Cursor(input).Y));
            Tap(Key.UpArrow);
            Tap(Key.Enter);
            Assert.AreEqual("WorldActionMenuOpen", Mode(input));
            Assert.IsEmpty(Draw());
            Assert.False(Edge.isActiveAndEnabled);
            Tap(Key.Escape);
            Assert.That(Draw(), Does.Contain("Enter"));
            Tap(Key.Escape);
            Assert.AreEqual(normal, Draw());
            Assert.AreEqual(before, StateNow());
        }

        [Test]
        public void SupperKeepsTheFireMarkedButSavesThePackShortcutForPlay()
        {
            SetupCamera();
            Give(Player, "Hearthbulb");
            Assert.True(Zone.AddEntity(Item("Campfire"),11,10));
            GuidedLesson.All.Single(l => l.Id == GuidedLesson.Supper).Toggle(Player);
            string normal = Draw();
            Assert.That(normal, Does.Contain("Cook").And.Contain("pack"));
            Assert.True(Edge.isActiveAndEnabled);
            var location = Edge.rectTransform.anchoredPosition;
            Tap(Key.L);
            Tap(Key.RightArrow);
            Assert.That(Draw(), Does.Contain("Supper at Sill").And.Contain("cooking")
                .And.Not.Contain("Press C").And.Not.Contain("(I)"));
            Assert.True(Edge.isActiveAndEnabled);
            Assert.AreEqual(location, Edge.rectTransform.anchoredPosition);
            Tap(Key.Escape);
            Assert.AreEqual(normal, Draw());
        }

        [Test]
        public void EnteringLookRechecksEligibilityEvenOnAnUnchangedTile()
        {
            var book = TrackBook(1,0);
            Assert.That(Draw(), Does.Contain("C then D"));
            book.SetTag("NoTake");
            Tap(Key.L);
            Tap(Key.RightArrow);
            Assert.That(Draw(), Does.Not.Contain("Enter"));
            Assert.False(Edge.isActiveAndEnabled);
            book.Tags.Remove("NoTake");
            Tap(Key.Escape);
            Assert.That(Draw(), Does.Contain("C then D"));
            Assert.True(Edge.isActiveAndEnabled);
        }

        [Test]
        public void VisibilityChangesWhileAimingRestoreTheSameTileWithoutMoving()
        {
            var book = TrackBook(1,0);
            Tap(Key.L);
            Tap(Key.RightArrow);
            Assert.That(Draw(), Does.Contain("Enter"));
            var cell = Zone.GetEntityCell(book);
            cell.IsVisible = false;
            Assert.That(Draw(), Does.Not.Contain("Enter"));
            Assert.False(Edge.isActiveAndEnabled);
            cell.IsVisible = true;
            Assert.That(Draw(), Does.Contain("Enter"));
            Assert.True(Edge.isActiveAndEnabled);
        }

        [TestCase("cell")] [TestCase("object")] [TestCase("removed")] [TestCase("unexplored")]
        public void LosingTheTargetClearsTheMarkerWithoutATurn(string reason)
        {
            var book = TrackBook(1,0);
            Draw();
            Assert.True(Edge.isActiveAndEnabled);
            if (reason == "object") book.GetPart<RenderPart>().Visible = false;
            if (reason == "cell") Zone.GetEntityCell(book).IsVisible = false;
            if (reason == "unexplored") Zone.GetEntityCell(book).Explored = false;
            if (reason == "removed") Assert.True(Zone.RemoveEntity(book));
            Assert.That(Draw(), Does.Not.Contain("Press C"));
            Assert.False(Edge.isActiveAndEnabled);
            Tap(Key.L);
            Assert.That(Draw(), Does.Not.Contain("Enter"));
            Assert.False(Edge.isActiveAndEnabled);
        }

        [TestCase(-1,-1,"Y")] [TestCase(0,-1,"W")] [TestCase(1,-1,"U")]
        [TestCase(-1,0,"A")] [TestCase(0,0,"Period")] [TestCase(1,0,"D")]
        [TestCase(-1,1,"B")] [TestCase(0,1,"S")] [TestCase(1,1,"N")]
        public void GroundBookNamesTheActualKey(int dx, int dy, string key)
        {
            TrackBook(dx,dy);
            Assert.That(Draw(), Does.Contain("C then " + key + " ").And.Contain("recipe book").And.Contain("Read"));
            Tap(Key.C);
            Assert.That(input.QueryWorldGuide(Zone,Player).Keys, Does.StartWith(key + " "));
            Tap((Key)System.Enum.Parse(typeof(Key),key));
            Assert.AreSame(Zone.GetCell(10+dx,10+dy), input.WorldActionMenuUI.SelectedCell);
        }

        [Test]
        public void DirectionsFollowTheSubjectAndTheReader()
        {
            var book = TrackBook(3,0);
            Assert.That(Draw(), Does.Contain("Walk east").And.Not.Contain("C then"));
            Tap(Key.L);
            for (int i=0;i<3;i++) Tap(Key.RightArrow);
            Assert.That(Draw(), Does.Not.Contain("Enter").And.Not.Contain("Press C"));
            Assert.True(Zone.MoveEntity(book,9,11));
            Tap(Key.Escape);
            Assert.That(Draw(), Does.Contain("C then B"));
            Assert.True(Zone.MoveEntity(Player,9,11));
            Assert.That(Draw(), Does.Contain("C then Period"));
        }

        [Test]
        public void ControllerUsesTheMarkedTileAndLookConfirmation()
        {
            var book = TrackBook(1,0);
            InputSystem.AddDevice<Gamepad>().MakeCurrent();
            Assert.True(NativeGamepadInput.ShowHints);
            Assert.That(Draw(), Does.Contain("left stick").And.Contain("press A").And.Not.Contain("C then"));
            Call(input,"EnterLookMode");
            Call(input,"MoveLookCursor",1,0);
            Assert.That(Draw(), Does.Contain("Press A").And.Not.Contain("Enter").And.Not.Contain("Press C"));
            Call(input,"ExitLookMode");
            Assert.True(Zone.MoveEntity(book,10,10));
            Assert.That(Draw(), Does.Contain("X to recenter").And.Contain("then A"));
        }
    }
}
