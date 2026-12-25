using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Tests
{
    public class InteractionGuideTests : LookKeyFixture
    {
        private InputHandler input;
        private Entity chest;
        private string Guide()
        {
            var guide = input.QueryWorldGuide(Zone, Player);
            return guide.Summary + " " + guide.Keys;
        }

        [SetUp]
        public void Prepare()
        {
            input = Input();
            input.WorldActionMenuUI = Component<WorldActionMenuUI>();
            input.PickupUI = Component<PickupUI>();
            input.PickupUI.PlayerEntity = Player;
            input.PickupUI.CurrentZone = Zone;
            input.EntityFactory = Factory;
            chest = Item("Chest");
            Assert.True(Zone.AddEntity(chest, 11, 10));
            chest.GetPart<RenderPart>().DisplayName = "East chest";
            for (int x = 9; x <= 13; x++)
                for (int y = 9; y <= 11; y++)
                    Zone.GetCell(x, y).Explored = Zone.GetCell(x, y).IsVisible = true;
        }

        private void Tap(Key key) => Press(key, () => Tick(input));

        [Test]
        public void DirectionPromptSurvivesWrongKeyAndCancelsWithoutSpending()
        {
            int tick = input.TurnManager.TickCount, energy = input.TurnManager.GetEnergy(Player);
            StringAssert.Contains("F1", Guide());
            Assert.AreSame(chest, input.QueryWorldAffordance(Zone, Player)?.Target);
            Tap(Key.C);
            string prompt = Guide();
            StringAssert.Contains("East chest", prompt);
            StringAssert.Contains("D east", prompt);
            StringAssert.Contains("Esc", prompt);
            StringAssert.Contains("Period here", prompt);
            Assert.IsNull(input.QueryWorldAffordance(Zone, Player));
            Assert.False(input.CanShowCombatIntent(Zone, Player));
            Tap(Key.C);
            Tap(Key.Z);
            Assert.AreEqual(prompt, Guide());
            Assert.AreEqual("AwaitingTalkDirection", Mode(input));
            Tap(Key.Escape);
            StringAssert.Contains("F1", Guide());
            Tap(Key.L);
            StringAssert.Contains("recenter", Guide());
            Tap(Key.RightArrow);
            StringAssert.Contains("Enter", Guide());
            Tap(Key.Enter);
            Assert.AreSame(chest, input.WorldActionMenuUI.SelectedTarget);
            StringAssert.DoesNotContain("recenter", Guide());
            Tap(Key.Escape);
            StringAssert.Contains("recenter", Guide());
            Tap(Key.Period);
            Assert.AreEqual((10, 10), (Cursor(input).X, Cursor(input).Y));
            Tap(Key.Escape);
            Assert.AreEqual("Normal", Mode(input));
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
            Assert.AreEqual(tick, input.TurnManager.TickCount);
            Assert.AreEqual(energy, input.TurnManager.GetEnergy(Player));
        }

        [Test]
        public void CompactHotbarKeepsTheLastKeyInPlayAndBothLookPromptsAtRange()
        {
            var tiles = Tiles();
            var hud = new GameplayHotbarRenderer(tiles, Tiles());
            var camera = OutsideCamera();
            void Draw() => hud.RenderWithGuide(null, camera, input.QueryWorldGuide(Zone, Player));
            void Expect(int x, string label)
            {
                for (int i = 0; i < label.Length; i++)
                    if (label[i] != ' ')
                        Assert.AreSame(HudPixelFont.GetTile(label[i]), tiles.GetTile(
                            new UnityEngine.Vector3Int(x + i, GameplayHotbarLayout.GridHeight - 1, 0)), label);
            }
            void ExpectEnd(string text) => Expect(GameplayHotbarLayout.GridWidth - 1 - text.Length, text);
            Draw();
            ExpectEnd("Enter");
            Tap(Key.C);
            Draw();
            Expect(1, "East chest");
            ExpectEnd("Esc cancel");
            Tap(Key.Escape);
            Assert.True(Zone.MoveEntity(chest, 13, 10));
            Tap(Key.L);
            for (int i = 0; i < 3; i++) Tap(Key.RightArrow);
            Draw();
            Expect(1, "Look  Arrows  . recenter  Esc exit");
            ExpectEnd("Move closer to act");
        }

        [TestCase("moved")]
        [TestCase("hidden")]
        [TestCase("locked")]
        [TestCase("replaced")]
        public void SuggestionMustStayOnTheOriginalVisibleTarget(string change)
        {
            Tap(Key.C);
            StringAssert.Contains("D east", Guide());
            if (change == "moved") Assert.True(Zone.MoveEntity(chest, 9, 10));
            if (change == "hidden") Zone.GetEntityCell(chest).IsVisible = false;
            if (change == "locked") chest.GetPart<ContainerPart>().Locked = true;
            if (change == "replaced")
            {
                Assert.True(Zone.RemoveEntity(chest));
                Assert.True(Zone.AddEntity(Item("Chest"), 11, 10));
            }
            StringAssert.DoesNotContain("East chest", Guide());
            StringAssert.DoesNotContain("D east", Guide());
            StringAssert.Contains("direction", Guide());
            Assert.AreEqual("AwaitingTalkDirection", Mode(input));
        }

        private WorldActionMenuUI Menu => input.WorldActionMenuUI;
        private List<InventoryAction> Rows => (List<InventoryAction>)Get(Menu, "_actions");
        private char[] Shortcuts => (char[])Get(Menu, "_shortcuts");
        private (int, int, (int, int)) State()
            => (input.TurnManager.TickCount, input.TurnManager.GetEnergy(Player), Zone.GetEntityPosition(Player));

        private string[] Snapshot()
        {
            Assert.AreEqual("WorldActionMenuOpen", Mode(input));
            Assert.True(Menu.IsOpen);
            return Rows.Select((a, i) => $"{Shortcuts[i]} {a.Command} {a.Display} {a.DisabledCode} {a.DisabledReason}")
                .Prepend($"selected {Menu.HighlightedAction.Command} on {Menu.SelectedTarget?.ID}").ToArray();
        }

        private void Select(string command)
        {
            Assert.That(Rows.Select(r => r.Command), Has.Member(command));
            int row = Rows.FindIndex(r => r.Command == command);
            for (int i = 0; i < Rows.Count && Menu.HighlightedAction.Command != command; i++)
                Tap((int)Get(Menu, "_cursorIndex") < row ? Key.DownArrow : Key.UpArrow);
            Assert.AreEqual(command, Menu.HighlightedAction.Command);
            Tap(Key.Enter);
        }

        private void OpenEast(bool look)
        {
            Tap(look ? Key.L : Key.C);
            Tap(Key.RightArrow);
            if (look) Tap(Key.Enter);
            Assert.AreEqual("WorldActionMenuOpen", Mode(input));
            Assert.AreSame(Zone.GetCell(11, 10), Menu.SelectedCell);
        }

        private void Cancel(bool look)
        {
            StringAssert.Contains(look ? "Return to Look" : "Return to play", Guide());
            Tap(Key.Escape);
            if (look)
            {
                Assert.AreEqual("LookMode", Mode(input));
                Tap(Key.Escape);
            }
            Assert.AreEqual("Normal", Mode(input));
        }

        [Test]
        public void ThreeRoutesReachTheSameStockedChestAndOnlyAnExplicitOpenShowsLoot()
        {
            var storage = chest.GetPart<ContainerPart>();
            var dagger = Item("Dagger");
            Assert.True(storage.AddItem(dagger));
            int hp = chest.GetPart<DestructiblePart>().HP;
            var before = State();
            void Unchanged()
            {
                Assert.AreEqual(before, State());
                Assert.AreEqual(hp, chest.GetPart<DestructiblePart>().HP);
                Assert.AreSame(dagger, storage.Contents.Single());
                Assert.False(Inventory.Contains(dagger));
            }
            string[] expected = null;
            foreach (var route in new[] { Key.D, Key.RightArrow, Key.L })
            {
                if (route == Key.D) { Tap(Key.C); Tap(Key.D); }
                else OpenEast(route == Key.L);
                Assert.AreSame(chest, Menu.SelectedTarget);
                Assert.AreEqual("OpenContainer", Menu.HighlightedAction.Command);
                Assert.False(input.PickupUI.IsOpen);
                var rows = Snapshot();
                CollectionAssert.AreEqual(expected ??= rows, rows);
                Unchanged();
                Tap(Key.Enter);
                Assert.AreEqual("PickupOpen", Mode(input));
                Assert.AreSame(chest, Get(input.PickupUI, "_sourceContainer"));
                Unchanged();
                Tap(Key.Escape);
                Assert.AreEqual("Normal", Mode(input));
            }
        }

        private void BringVillageChest(string location = VillagePopulationBuilder.StartingVillageZoneId)
        {
            var poi = new PointOfInterest(POIType.Village, "Test village", "Villagers");
            var village = new Zone(location);
            Assert.True(new VillageBuilder(BiomeType.Cave, poi).BuildZone(village, Factory, new System.Random(42)));
            Assert.True(new VillagePopulationBuilder(poi).BuildZone(village, Factory, new System.Random(42)));
            Zone.RemoveEntity(chest);
            chest = village.GetAllEntities().Single(e => e.BlueprintName == "Chest");
            Assert.True(village.TryTransferEntityTo(chest, Zone, 11, 10));
            Assert.That(chest.GetPart<ContainerPart>().Contents, Is.Not.Empty);
        }

        [TestCase(false, VillagePopulationBuilder.StartingVillageZoneId)]
        [TestCase(true, "Overworld.8.12.0")]
        public void WalkingIntoTheVillageBookChestKeepsTheBooksTogether(bool look, string village)
        {
            BringVillageChest(village);
            var contents = chest.GetPart<ContainerPart>().Contents;
            var books = contents.ToArray();
            int hp = chest.GetPart<DestructiblePart>().HP;
            var before = State();
            MessageLog.Clear();
            Tap(Key.RightArrow);
            Assert.AreEqual(hp, chest.GetPart<DestructiblePart>().HP);
            Tap(Key.D);
            Tap(Key.D);
            Assert.AreEqual(before, State());
            Assert.AreEqual(hp, chest.GetPart<DestructiblePart>().HP);
            CollectionAssert.AreEqual(books, contents);
            const string reason = "You can't walk through the village book chest. Use C for actions.";
            Assert.AreEqual(1, MessageLog.GetMessages().Count(message => message == reason));

            OpenEast(look);
            Assert.AreSame(chest, Menu.SelectedTarget);
            Assert.AreEqual("OpenContainer", Menu.HighlightedAction.Command);
            Tap(Key.Enter);
            Assert.AreSame(chest, Get(input.PickupUI, "_sourceContainer"));
            Assert.AreEqual("PickupOpen", Mode(input));
            Tap(Key.Escape);
            Assert.AreEqual(before, State());
            OpenEast(look);
            Select("Break");
            Assert.Less(chest.GetPart<DestructiblePart>().HP, hp);
            Assert.AreNotEqual(before, State());
        }

        [Test]
        public void UnseenVillageChestNeitherSpillsNorAnnouncesItself()
        {
            BringVillageChest();
            Zone.GetEntityCell(chest).IsVisible = false;
            int hp = chest.GetPart<DestructiblePart>().HP;
            var before = State();
            MessageLog.Clear();
            Tap(Key.D);
            Assert.AreEqual(hp, chest.GetPart<DestructiblePart>().HP);
            Assert.AreEqual(before, State());
            Assert.False(MessageLog.GetMessages().Any(m => m.Contains("chest") || m.Contains("Use C")));
        }

        [Test]
        public void OrdinaryChestWithTheSameNameAndBooksStillTakesBumpDamage()
        {
            chest.GetPart<RenderPart>().DisplayName = "village book chest";
            foreach (var book in new[] { "PurifyWaterGrimoire", "MendingRiteGrimoire", "KindleRiteGrimoire" })
                Assert.True(chest.GetPart<ContainerPart>().AddItem(Item(book)));
            int hp = chest.GetPart<DestructiblePart>().HP;
            Tap(Key.D);
            Assert.Less(chest.GetPart<DestructiblePart>().HP, hp);
        }

        [TestCase(true)] [TestCase(false)]
        public void BumpAndExplicitBreakStillStrike(bool bump)
        {
            int hp = chest.GetPart<DestructiblePart>().HP;
            var before = State();
            if (bump) Tap(Key.D);
            else { OpenEast(false); Select("Break"); }
            Assert.Less(chest.GetPart<DestructiblePart>().HP, hp);
            Assert.AreEqual("Normal", Mode(input));
            Assert.AreNotEqual(before, State());
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
        }

        [TestCase("Villager", "Chat")]
        [TestCase("Dagger", "Take")]
        [TestCase("MendleafPlant", "Harvest")]
        [TestCase("Grass", "Examine")]
        [TestCase("VillageDoor", DoorPart.CloseCommand)]
        public void NearbyRoutesAgreeOnAvailableCommandsAndReturnToTheirOwnScreen(string blueprint, string command)
        {
            Zone.RemoveEntity(chest);
            var target = Item(blueprint);
            Assert.True(Zone.AddEntity(target, 11, 10));
            var oldFactory = HarvestablePart.Factory;
            try
            {
                HarvestablePart.Factory = Factory;
                var before = State();
                OpenEast(false);
                Assert.AreSame(target, Menu.SelectedTarget);
                Assert.That(Rows.Select(r => r.Command), Has.Member(command));
                if (command == "Chat") Assert.AreEqual('c', Shortcuts[Rows.FindIndex(a => a.Command == command)]);
                var expected = Snapshot();
                Cancel(false);
                OpenEast(true);
                Assert.AreSame(target, Menu.SelectedTarget);
                CollectionAssert.AreEqual(expected, Snapshot());
                Cancel(true);
                Assert.AreEqual(before, State());
            }
            finally { HarvestablePart.Factory = oldFactory; }
        }

        [Test]
        public void ComparePileThenPickerThenTheSameItem()
        {
            Zone.RemoveEntity(chest);
            var item = Item("Dagger");
            Assert.True(Zone.AddEntity(item, 11, 10));
            Assert.True(Zone.AddEntity(Item("HealingTonic"), 11, 10));
            var before = State();
            string[] Follow(bool look)
            {
                OpenEast(look);
                Assert.True(Menu.SelectedCellIsPile);
                var summary = Snapshot();
                Select(WorldInteractionSystem.PickCellCommand);
                Assert.True(Menu.IsTargetPicker);
                var picker = Snapshot();
                Select(WorldInteractionSystem.PickTargetCommandPrefix + item.ID);
                Assert.AreSame(item, Menu.SelectedTarget);
                var commands = Snapshot();
                Select(WorldInteractionSystem.PickCellCommand);
                CollectionAssert.AreEqual(picker, Snapshot());
                Cancel(look);
                return summary.Concat(picker).Concat(commands).ToArray();
            }
            CollectionAssert.AreEqual(Follow(false), Follow(true));
            Assert.AreEqual(before, State());
        }

        [TestCase(false)] [TestCase(true)]
        public void GroupBackReturnsToParentBeforeExiting(bool look)
        {
            Zone.RemoveEntity(chest);
            var grass = Item("Grass");
            grass.AddPart(new CultivatedSoilPart());
            Assert.True(Zone.AddEntity(grass, 11, 10));
            Give(Player, "KnotflaxSeed");
            Give(Player, "PitchpodSeed");
            var old = SeedPart.Factory;
            try
            {
                SeedPart.Factory = Factory;
                OpenEast(look);
                Select(WorldInteractionSystem.ToolGroupPrefix + ToolGroups.Plant);
                StringAssert.Contains("previous menu", Guide());
                Tap(Key.Escape);
                Assert.AreSame(grass, Menu.SelectedTarget);
                Cancel(look);
            }
            finally { SeedPart.Factory = old; }
        }

        [TestCase(Key.Period)] [TestCase(Key.Numpad5)]
        public void UnderfootMatchesLookAtOrigin(Key key)
        {
            Zone.RemoveEntity(chest);
            Assert.True(Zone.AddEntity(chest, 10, 10));
            Tap(Key.C);
            StringAssert.Contains("underfoot", Guide());
            Tap(key);
            Assert.AreSame(chest, Menu.SelectedTarget);
            var here = Snapshot();
            Cancel(false);
            Tap(Key.L);
            Tap(Key.Enter);
            CollectionAssert.AreEqual(here, Snapshot());
            Cancel(true);
        }

        [Test]
        public void SuggestionDoesNotBindTheDirectionOrStealEast()
        {
            var other = Item("Dagger");
            Assert.True(Zone.AddEntity(other, 9, 11));
            Tap(Key.C);
            StringAssert.Contains("D east", Guide());
            Tap(Key.B);
            Assert.AreSame(other, Menu.SelectedTarget);
            Cancel(false);
            Tap(Key.C);
            Tap(Key.L);
            Assert.AreSame(chest, Menu.SelectedTarget);
        }

        [Test]
        public void DistantActionsRespectReachAndUnseenCellsLoseThePrompt()
        {
            Assert.True(Zone.MoveEntity(chest, 13, 10));
            var before = State();
            Tap(Key.L);
            for (int i = 0; i < 3; i++) Tap(Key.RightArrow);
            StringAssert.Contains("closer", Guide());
            Tap(Key.Enter);
            Assert.AreSame(chest, Menu.SelectedTarget);
            Select("OpenContainer");
            Assert.AreEqual("LookMode", Mode(input));
            Assert.False(input.PickupUI.IsOpen);
            Zone.GetEntityCell(chest).IsVisible = false;
            StringAssert.DoesNotContain("Enter", Guide());
            Assert.IsNull(input.QueryWorldAffordance(Zone, Player));
            Tap(Key.Period);
            Assert.AreEqual((10, 10), (Cursor(input).X, Cursor(input).Y));
            Assert.AreEqual(before, State());
        }

        [Test]
        public void TabSwitchesSurfacesWithoutOfferingTheLowerChestAbove()
        {
            var layout = new UpperLevelLayout();
            Assert.True(layout.TryAddSurface(12, 10, UpperSupport.Solid));
            Assert.True(layout.TryAddSurface(11, 10, UpperSupport.Span));
            Assert.True(layout.TryAddStair(12, 11, 12, 10));
            Assert.True(Zone.TryInstallUpperLevel(layout));
            var upper = Zone.GetCell(11, 10, WalkLevel.Upper);
            upper.IsVisible = upper.Explored = true;
            var before = State();
            Tap(Key.L);
            Tap(Key.RightArrow);
            StringAssert.Contains("Tab", Guide());
            Tap(Key.Tab);
            Assert.AreSame(upper, Cursor(input).FocusCell(Player));
            Assert.IsNull(input.QueryWorldAffordance(Zone, Player));
            StringAssert.DoesNotContain("Enter", Guide());
            Tap(Key.Enter);
            Assert.AreEqual("LookMode", Mode(input));
            Tap(Key.Tab);
            StringAssert.Contains("Enter", Guide());
            Assert.AreEqual(before, State());
        }

        [Test]
        public void LookDropsInstructionsWhenACellEmptiesOrBecomesHidden()
        {
            Tap(Key.L);
            Tap(Key.RightArrow);
            StringAssert.Contains("Enter", Guide());
            Assert.True(Zone.MoveEntity(chest, 9, 10));
            Assert.Null(input.QueryWorldAffordance(Zone, Player));
            StringAssert.DoesNotContain("Enter", Guide());
            Assert.True(Zone.MoveEntity(chest, 11, 10));
            Zone.GetEntityCell(chest).Explored = false;
            StringAssert.DoesNotContain("Enter", Guide());
            Assert.Null(input.QueryWorldAffordance(Zone, Player));
        }

        [TestCase(Key.G)] [TestCase(Key.Comma)]
        public void PickupDetailsReturnToLootAndTabTakesAll(Key key)
        {
            var items = Drops(2);
            input.AnnouncementUI = Component<AnnouncementUI>();
            Tap(key);
            Assert.AreEqual("PickupOpen", Mode(input));
            Tap(Key.F1);
            Assert.AreEqual("AnnouncementOpen", Mode(input));
            Tap(Key.Escape);
            Assert.AreEqual("PickupOpen", Mode(input));
            Tap(Key.Tab);
            Assert.True(items.All(Inventory.Contains));
            Assert.AreEqual("Normal", Mode(input));
        }
    }
}
