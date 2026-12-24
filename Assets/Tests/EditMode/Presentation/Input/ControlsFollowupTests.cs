using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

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
    }
}
