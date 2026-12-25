using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace CavesOfOoo.Tests
{
    // Queued native mouse states reach the saved HandleInput and real painted
    // grid/camera. This is not an OS click or a packaged-player acceptance claim.
    public sealed class WorldActionMenuPointerTests : ShortcutFixture
    {
        const string Meal = "prepare field meal (2 grain, 1 claspbean, 2 drams)";
        Mouse mouse;
        WorldActionMenuUI menu;
        RenderTexture display;
        List<InventoryAction> actions;

        [SetUp]
        public void AddNativeMouse()
        {
            mouse = InputSystem.AddDevice<Mouse>();
            mouse.MakeCurrent();
            Queue(new Vector2(-100, -100));
        }

        [TearDown]
        public void ReleaseOwnedTarget()
        {
            if (menu != null && menu.PopupCamera != null) menu.PopupCamera.targetTexture = null;
            if (display != null) { display.Release(); Object.DestroyImmediate(display); }
            // ShortcutFixture owns all created GameObjects and restores devices.
        }

        void Open(int width = 1280, int height = 800, bool wide = true)
        {
            menu = Component<WorldActionMenuUI>();
            menu.Tilemap = Tiles(); menu.BgTilemap = Tiles();
            menu.PopupCamera = OutsideCamera(); menu.PopupCamera.enabled = false;
            display = new RenderTexture(width, height, 0);
            menu.PopupCamera.targetTexture = display;
            menu.PopupCamera.transform.position = new Vector3(0, 0, -10);
            var viewport = new Rect(0, .15f, 940f / 1280f, .85f);
            float aspect = width * viewport.width / (height * viewport.height);
            CenteredPopupLayout.ConfigureOverlayCamera(menu.PopupCamera, viewport, aspect);
            var cellSize = new Vector3(CenteredPopupLayout.ComputeCellWidth(aspect), 1, 0);
            menu.Tilemap.layoutGrid.cellSize = cellSize;
            menu.BgTilemap.layoutGrid.cellSize = cellSize;
            actions = new List<InventoryAction> {
                new InventoryAction("Meal", wide ? Meal : "prepare meal", "PrepareMeal"),
                new InventoryAction("Examine", "examine", "Examine"),
                new InventoryAction("Back", "back", "Back")
            };
            Reopen();
        }

        void Reopen() => menu.Open(Player, Player, Zone.GetCell(10, 10), actions, Zone);

        void OpenLedger(InventoryAction first = null)
        {
            menu = Component<WorldActionMenuUI>();
            menu.PopupCamera = OutsideCamera();
            menu.PopupCamera.enabled = false;
            menu.PopupCamera.rect = new Rect(.08f, .18f, .66f, .72f);
            Set(menu, "UseLedgerView", true);
            actions = new List<InventoryAction> {
                first ?? new InventoryAction("Meal", Meal, "PrepareMeal"),
                new InventoryAction("Examine", "examine", "Examine"),
                new InventoryAction("Back", "back", "Back")
            };
            Reopen();
        }

        Text LedgerLabel(string text) => menu.GetComponentsInChildren<Text>()
            .Single(label => label.text == text);

        Vector2 LedgerPoint(string text)
        {
            Canvas.ForceUpdateCanvases();
            Call(Get(menu, "_ledger"), "LateUpdate");
            RectTransform label = LedgerLabel(text).rectTransform;
            return RectTransformUtility.WorldToScreenPoint(null, label.TransformPoint(label.rect.center));
        }

        Vector2 Point(int x, int y, bool requirePaint = false)
        {
            var cell = new Vector3Int((int)Get(menu, "_worldOriginX") + x,
                (int)Get(menu, "_worldTopY") - y, 0);
            if (requirePaint) Assert.NotNull(menu.Tilemap.GetTile(cell), "Point must hit an actually painted glyph.");
            Vector2 screen = menu.PopupCamera.WorldToScreenPoint(menu.Tilemap.GetCellCenterWorld(cell));
            Assert.True(CenteredPopupLayout.ScreenToGrid(menu.PopupCamera, menu.Tilemap, screen, out int gx, out int gy));
            Assert.AreEqual(cell.x, gx); Assert.AreEqual(cell.y, gy);
            return screen;
        }

        void Queue(Vector2 point, bool left = false, bool right = false)
        {
            var state = new MouseState { position = point };
            if (left) state = state.WithButton(MouseButton.Left);
            if (right) state = state.WithButton(MouseButton.Right);
            InputSystem.QueueStateEvent(mouse, state); InputSystem.Update();
        }

        void Frame(Vector2 point, bool left = false, bool right = false)
        { Queue(point, left, right); menu.HandleInput(); }

        void AssertSelected(int index)
        {
            Assert.True(menu.SelectionMade); Assert.False(menu.SelectionCancelled); Assert.False(menu.IsOpen);
            Assert.AreSame(actions[index], menu.SelectedAction);
            Assert.AreSame(Player, menu.SelectedTarget); Assert.AreSame(Zone.GetCell(10, 10), menu.SelectedCell);
            Assert.AreEqual(KeyCode.None, menu.SelectedActivationKey, "Mouse and confirm selection do not have a letter shortcut.");
        }

        void LongList(int rows, bool forge = false)
        {
            OpenLedger();
            actions = Enumerable.Range(0, rows).Select(i =>
                new InventoryAction("Supply", "supply " + i, "Give" + i)).ToList();
            if (forge) actions.Add(new InventoryAction("Finish", "finish here", "CraftKit"));
            Reopen();
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void BoxGuardDiagramPlacesTheReachAroundTheBox(int north)
        {
            var positions = new List<FieldSiteCoverage.Contact>();
            for (int i = 0; i < 8; i++)
            {
                var (dx, dy) = MovementSystem.DirectionToDelta(i);
                if (dy < 0 && north == 2) continue;
                positions.Add(new FieldSiteCoverage.Contact(Zone.GetCell(10 + dx, 10 + dy), i,
                    dy < 0 ? 0 : 6, dy >= 0 || north == 0));
            }
            var row = new InventoryAction("AssignFieldGuard", "assign camp guard frame", "preview")
            {
                Hint = "Five squares in reach.",
                BoxGuardReach = new FieldSiteCoverage.Report(positions, 0, 5, false, north > 0, false)
            };
            OpenLedger(row);
            Vector2 center = LedgerPoint("BOX");
            var labels = menu.GetComponentsInChildren<Text>();
            var hit = labels.Where(t => t.text == "+").ToArray();
            var miss = labels.Where(t => t.text == (north == 0 ? "−" : "?")).ToArray();
            Assert.AreEqual(5, hit.Length);
            Assert.AreEqual(3, miss.Length);
            float Y(Text t) => RectTransformUtility.WorldToScreenPoint(null,
                t.rectTransform.TransformPoint(t.rectTransform.rect.center)).y;
            Assert.True(miss.All(t => Y(t) > center.y));
            Assert.AreEqual(3, hit.Count(t => Y(t) < center.y - 1));
            Assert.AreEqual(2, hit.Count(t => Mathf.Abs(Y(t) - center.y) <= 1));
            Press(Key.DownArrow, menu.HandleInput);
            Assert.False(menu.GetComponentsInChildren<Text>().Any(t => t.text == "BOX"));
            Assert.False(menu.SelectionMade);
            Press(Key.UpArrow, menu.HandleInput);
            Press(Key.Enter, menu.HandleInput);
            AssertSelected(0);
        }

        [TestCase(Key.PageDown, 12, 12)]
        [TestCase(Key.End, 44, 33)]
        [TestCase(Key.PageUp, 32, 21)]
        [TestCase(Key.Home, 0, 0)]
        public void LongWorldListMovesOneWindowOrToAnEndpointBeforeSelecting(Key key, int index, int offset)
        {
            LongList(45);
            if (key == Key.Home || key == Key.PageUp) menu.RestoreHighlight(actions[44]);
            Press(key, menu.HandleInput);
            Assert.AreSame(actions[index], menu.HighlightedAction);
            Assert.AreEqual(offset, Get(menu, "_scrollOffset"));
            Assert.True(menu.IsOpen);
            Assert.False(menu.SelectionMade);
            Assert.NotNull(LedgerLabel(actions[index].Display));
            Assert.True(menu.GetComponentsInChildren<Text>().Any(t => t.text.Contains("PgUp") && t.text.Contains("End")));
            Press(Key.Enter, menu.HandleInput);
            AssertSelected(index);
        }

        [Test]
        public void LongWorldListKeepsTheFinishVisibleAndOutOfTheScrollingChoices()
        {
            LongList(32, true);
            Press(Key.PageDown, menu.HandleInput);
            Assert.AreSame(actions[11], menu.HighlightedAction);
            Assert.NotNull(LedgerLabel("finish here"));
            Press(Key.End, menu.HandleInput);
            Assert.AreSame(actions[31], menu.HighlightedAction);
            Assert.AreEqual(21, Get(menu, "_scrollOffset"));
            Press(Key.DownArrow, menu.HandleInput);
            Assert.AreSame(actions[32], menu.HighlightedAction);
            Press(Key.UpArrow, menu.HandleInput);
            Assert.AreSame(actions[31], menu.HighlightedAction);
            Assert.False(menu.SelectionMade);
            Frame(LedgerPoint("supply 24"), left: true);
            AssertSelected(24);
        }

        [Test]
        public void ClickingTheMealAndItsPriceWaitsForConfirmation()
        {
            var box = RoadsideTests.Fixture(new OverworldZoneManager(Factory, 64), Zone, Player, "CampBox", 11, 10);
            var parcel = Item("FieldMeal");
            Assert.True(box.GetPart<ContainerPart>().AddItem(parcel));
            Assert.True(box.GetPart<ContainerPart>().AddItem(Item("DriedMeat")));
            var cell = Zone.GetEntityCell(box);
            OpenLedger();
            actions = WorldMenuLayout.Target(box, cell, Player);
            menu.Open(Player, box, cell, actions, Zone);
            var offer = actions.Single(a => a.Display.Contains("wrapped field meal"));
            var location = LedgerPoint(offer.Display);
            Frame(location, left: true);
            Assert.False(menu.SelectionMade);
            Frame(location);
            var fee = LedgerPoint("4 drams");
            Frame(fee, left: true);
            Assert.False(menu.SelectionMade);
            Assert.False(box.HasPart<RoadsideOfferPart>());
            Frame(fee);
            Frame(LedgerPoint("Confirm"), left: true);
            Assert.AreSame(offer.WorldMenuOptions[2].Action, menu.SelectedAction);
            Assert.True(InventorySystem.PerformAction(Player, box, menu.SelectedAction.Command, Zone));
            Assert.AreSame(parcel, box.GetPart<RoadsideOfferPart>().Stock);
            Assert.AreEqual(4, box.GetPart<RoadsideOfferPart>().Fee);
        }

        [Test]
        public void LongWorldListKeepsTheChosenOptionWhenAlreadyAtTheEdge()
        {
            LongList(25);
            var first = actions[24];
            var second = new InventoryAction("Other", "spare", "Spare");
            actions[24] = first.WithWorldMenuOptions("two supplies", new[] { ("one", first), ("two", second) });
            Reopen();
            Press(Key.End, menu.HandleInput);
            Press(Key.RightArrow, menu.HandleInput);
            Assert.AreSame(second, menu.HighlightedAction);
            Press(Key.PageDown, menu.HandleInput);
            Press(Key.End, menu.HandleInput);
            Assert.AreSame(second, menu.HighlightedAction);
            Assert.False(menu.SelectionMade);
            Press(Key.PageUp, menu.HandleInput);
            Assert.AreSame(actions[12], menu.HighlightedAction);
            Press(Key.PageDown, menu.HandleInput);
            Assert.AreSame(first, menu.HighlightedAction);
            Assert.False(menu.SelectionMade);
        }

        [Test]
        public void LongWorldListKeepsDisabledRowsAndShortListsSafe()
        {
            LongList(45);
            actions[12].DisabledReason = "Missing a tool.";
            actions[12].DisabledCode = "missing";
            Reopen();
            Press(Key.PageDown, menu.HandleInput);
            Assert.AreSame(actions[12], menu.HighlightedAction);
            Press(Key.Enter, menu.HandleInput);
            Assert.False(menu.SelectionMade);
            Assert.True(menu.IsOpen);
            actions.RemoveRange(3, actions.Count - 3);
            Reopen();
            Assert.False(menu.GetComponentsInChildren<Text>().Any(t => t.text.Contains("PgUp")));
            Press(Key.UpArrow, menu.HandleInput);
            Assert.AreSame(actions[0], menu.HighlightedAction);
            Press(Key.End, menu.HandleInput);
            Assert.AreSame(actions[2], menu.HighlightedAction);
            Press(Key.DownArrow, menu.HandleInput);
            Assert.AreSame(actions[2], menu.HighlightedAction);
        }

        [TestCase(false)] [TestCase(true)]
        public void LedgerRendersCompleteLabelsAndKeepsMouseAndKeyboardSelectionInSync(bool click)
        {
            OpenLedger();
            var canvas = menu.GetComponentInChildren<Canvas>();
            Assert.NotNull(canvas);
            Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode);
            Assert.IsTrue(LedgerLabel(Meal).font.dynamic);
            Assert.IsNull(menu.Tilemap);

            Vector2 point = LedgerPoint("examine");
            Frame(point);
            Assert.AreSame(actions[1], menu.HighlightedAction);
            if (click)
            {
                Frame(point, left: true);
                AssertSelected(1);
            }
            else
            {
                Press(Key.UpArrow, menu.HandleInput);
                Assert.AreSame(actions[0], menu.HighlightedAction);
                Press(Key.Enter, menu.HandleInput);
                AssertSelected(0);
            }

            Assert.IsFalse(canvas.gameObject.activeSelf);
            Reopen();
            Assert.AreSame(canvas, menu.GetComponentInChildren<Canvas>());
            menu.HideForReader();
            Assert.IsFalse(canvas.gameObject.activeSelf);
        }

        [TestCase(Key.None)] [TestCase(Key.Enter)] [TestCase(Key.P)]
        public void LedgerDisabledActionShowsAndReportsReasonWithoutSelectingOrSpendingATurn(Key key)
        {
            const string reason = "Repair the probe before using it.";
            var locked = new InventoryAction("Probe", "probe the fixture", "ProbeDeclared", 'p', 30)
                { DisabledReason = reason, DisabledCode = "faulted", Time = ActionTime.OneAction };
            OpenLedger(locked);
            Assert.AreSame(locked, menu.HighlightedAction);
            Assert.That(LedgerLabel(reason).text, Is.EqualTo(reason));

            var input = Component<InputHandler>();
            input.PlayerEntity = Player;
            input.CurrentZone = Zone;
            input.WorldActionMenuUI = menu;
            input.TurnManager = new TurnManager();
            input.TurnManager.AddEntity(Player);
            input.TurnManager.ProcessUntilPlayerTurn();
            State(input, "_inputState", "WorldActionMenuOpen");
            State(input, "_worldActionMenuReturnState", "Normal");
            int before = input.TurnManager.TickCount;

            if (key == Key.None)
            {
                Vector2 point = LedgerPoint(locked.Display);
                Queue(point);
                Queue(point, left: true);
                Call(input, "HandleWorldActionMenuInput");
            }
            else Press(key, () => Call(input, "HandleWorldActionMenuInput"));

            Assert.IsTrue(menu.IsOpen);
            Assert.IsFalse(menu.SelectionMade);
            Assert.IsFalse(menu.SelectionCancelled);
            Assert.IsNull(menu.SelectedAction);
            Assert.AreEqual(KeyCode.None, menu.SelectedActivationKey);
            Assert.AreEqual("WorldActionMenuOpen", Get(input, "_inputState").ToString());
            Assert.AreEqual(before, input.TurnManager.TickCount);
            Assert.AreEqual(reason, MessageLog.GetLast());
        }

        [Test]
        public void ItemSelectionLedgersKeepTheirExistingLetterShortcuts()
        {
            var pickup = Component<PickupUI>();
            pickup.PlayerEntity = Player;
            pickup.CurrentZone = Zone;
            Set(pickup, "UseLedgerView", true);
            var items = Drops(1);
            pickup.Open(items);
            Assert.NotNull(pickup.GetComponentInChildren<Canvas>());
            Press(Key.A, pickup.HandleInput);
            Assert.IsTrue(Inventory.Contains(items[0]));
            Assert.AreEqual(KeyCode.A, pickup.ClosingActivationKey);
            Assert.IsNull(pickup.GetComponentInChildren<Canvas>());

            var picker = Component<ContainerPickerUI>();
            Set(picker, "UseLedgerView", true);
            var containers = new List<Entity> { Item("Chest"), Item("Sack") };
            picker.Open(containers);
            Assert.NotNull(picker.GetComponentInChildren<Canvas>());
            Press(Key.B, picker.HandleInput);
            Assert.AreSame(containers[1], picker.SelectedContainer);
            Assert.AreEqual(KeyCode.B, picker.SelectedActivationKey);
            Assert.IsNull(picker.GetComponentInChildren<Canvas>());
        }

        [TestCase(1280, 800, false)] [TestCase(1280, 800, true)]
        [TestCase(1920, 1080, true)]
        public void NativePressSelectsExactPaintedActionIncludingExpandedRightEdge(int width, int height, bool wide)
        {
            Open(width, height, wide);
            // The long label's final ')' lies beyond the old fixed-width menu.
            Vector2 point = Point(wide ? 54 : 5, 3, true);
            Frame(point); Frame(point, left: true); AssertSelected(0);
        }

        [TestCase(false)] [TestCase(true)]
        public void NativeHoverAndRightButtonMoveHighlightWithoutSelecting(bool right)
        {
            Open(); Vector2 point = Point(5, 4, true);
            Frame(point, right: right);
            Assert.True(menu.IsOpen); Assert.False(menu.SelectionMade); Assert.False(menu.SelectionCancelled);
            Assert.AreSame(actions[1], menu.HighlightedAction);
            Frame(point); Frame(point, left: true); AssertSelected(1);
        }

        [TestCase("outside")] [TestCase("border")] [TestCase("footer")]
        public void NativePressOutsideActionRowsCancelsWithoutBorrowingAnAction(string location)
        {
            Open();
            Vector2 point = location == "outside"
                ? new Vector2(menu.PopupCamera.pixelRect.xMax + 8, menu.PopupCamera.pixelRect.center.y)
                : Point(location == "border" ? 56 : 5,
                    location == "border" ? 3 : (int)Get(menu, "_popupH") - 1);
            Frame(point); Frame(point, left: true);
            Assert.True(menu.SelectionCancelled); Assert.False(menu.SelectionMade); Assert.IsNull(menu.SelectedAction);
            Assert.False(menu.IsOpen);
            Reopen(); point = Point(5, 4, true); Frame(point); Frame(point, left: true); AssertSelected(1);
        }

        [Test]
        public void HeldPressCannotSelectReopenedMenuButReleaseAndRepressCan()
        {
            Open(); Vector2 point = Point(5, 4, true);
            Frame(point); Frame(point, left: true); AssertSelected(1);
            Queue(point, left: true); Assert.False(mouse.leftButton.wasPressedThisFrame);
            Reopen(); menu.HandleInput();
            Assert.True(menu.IsOpen); Assert.False(menu.SelectionMade); Assert.False(menu.SelectionCancelled);
            Frame(point, left: true); Assert.True(menu.IsOpen);
            Frame(point); Frame(point, left: true); AssertSelected(1);
        }

        [Test]
        public void PointerParkedWhenOpenedCannotUndoRestoredOrKeyboardHighlight()
        {
            Open(); Vector2 point = Point(5, 3, true);
            Queue(point); Reopen(); menu.RestoreHighlight(actions[2]);
            Frame(point); Assert.AreSame(actions[2], menu.HighlightedAction);
            Press(Key.UpArrow, menu.HandleInput); Assert.AreSame(actions[1], menu.HighlightedAction);
            Release(); Frame(point); Assert.AreSame(actions[1], menu.HighlightedAction);
            Frame(Point(5, 3, true) + Vector2.right); Assert.AreSame(actions[0], menu.HighlightedAction);
            Assert.True(menu.IsOpen); Assert.False(menu.SelectionMade);
        }

        [Test]
        public void EnabledNativePointerSuppliesOneCoherentPositionAndLeftEdgePair()
        {
            Open(); Vector2 point = Point(5, 4, true);
            Queue(point); AssertPointer(point, false);
            Queue(point, right: true); AssertPointer(point, false);
            Queue(point); Queue(point, left: true); AssertPointer(point, true);
            Queue(point, left: true); AssertPointer(point, false);
            Queue(point); Queue(point, left: true); AssertPointer(point, true);
        }

        [TestCase(false)] [TestCase(true)]
        public void AbsentOrDisabledNativeMouseUsesActualLegacyPair(bool disabled)
        {
            Open(); Vector2 point = Point(5, 4, true);
            Queue(point, left: true); Assert.True(mouse.leftButton.wasPressedThisFrame);
            if (disabled) { InputSystem.DisableDevice(mouse); Assert.False(mouse.enabled); }
            else { InputSystem.RemoveDevice(mouse); Assert.IsNull(Mouse.current); }
            // Compare actual legacy values; this does not simulate a physical legacy click.
            AssertPointer(Input.mousePosition, Input.GetMouseButtonDown(0));
            if (disabled) InputSystem.EnableDevice(mouse); else mouse = InputSystem.AddDevice<Mouse>();
            mouse.MakeCurrent(); Queue(point); Queue(point, left: true); AssertPointer(point, true);
        }

        static void AssertPointer(Vector3 position, bool pressed)
        {
            var method = typeof(WorldActionMenuUI).GetMethod("ReadPointer", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(method, "The position and left-button edge must come from the same enabled pointer backend.");
            var args = new object[] { Vector3.zero, false }; method.Invoke(null, args);
            Assert.AreEqual(position, (Vector3)args[0]); Assert.AreEqual(pressed, (bool)args[1]);
        }
    }
}
