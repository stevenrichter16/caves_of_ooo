using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Tests
{
    /// <summary>CPU checks of the actual retained paint/hit rectangles and production
    /// dispatcher. Camera conversions are real; no OS mouse, GPU or Deck-feel claim.</summary>
    public sealed partial class InventoryLedgerInteractionTests
    {
        const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [TestCase("PaintedTab")] [TestCase("KeyboardTab")] [TestCase("GamepadY")]
        public void InventoryEntrySelectsAndPaintsARealCarriedItem(string entry)
        {
            using (var input = new NativeNavigationScope())
            using (var r = new Rig())
            {
                r.Carry("HealingTonic"); r.Carry("DriedMeat");
                var before = r.Pack.Objects.ToArray();
                int tick = TurnManager.Active?.TickCount ?? 0;
                r.Open(); Assert.AreEqual(0, Get(r.UI, "_panel"), "Opening still starts with Equipment focus.");
                var first = r.Rows("_rows").Cast<object>().Select(row => Get(row, "Item"))
                    .OfType<InventoryScreenData.ItemDisplay>().First().Item;
                if (entry == "PaintedTab") r.Tab(1);
                else
                {
                    if (entry == "KeyboardTab") input.Keys(Key.Tab); else input.Button(GamepadButton.North);
                    Assert.True(InputHelper.GetKeyDown(KeyCode.Tab));
                    r.UI.HandleInput(); Canvas.ForceUpdateCanvases();
                }
                AssertSelectedItemIsPainted(r, first);
                CollectionAssert.AreEqual(before, r.Pack.Objects);
                Assert.That(before.All(item => item.GetPart<StackerPart>().StackCount == 1), Is.True);
                Assert.AreEqual(tick, TurnManager.Active?.TickCount ?? 0);
                Assert.IsNull(Get(r.UI, "_itemActionPopup")); Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.IsNull(r.UI.ConsumePendingThrowRequest());
            }
        }

        [TestCase(9, Key.L, "l) ")]
        [TestCase(10, Key.M, "m) ")]
        [TestCase(23, Key.Z, "z) ")]
        [TestCase(24, Key.Enter, "")]
        public void LongPackListKeepsNavigationAndDepositsInTheAdvertisedBasket(int row, Key choose, string prefix)
        {
            using var input = new NativeNavigationScope();
            using var r = new Rig();
            var item = r.Carry("HealingTonic");
            for (int i = 0; i < 26; i++)
            {
                var basket = r.Factory.CreateEntity("WovenBasket");
                basket.GetPart<RenderPart>().DisplayName = "basket #" + (100 + i);
                Assert.True(r.UI.CurrentZone.AddEntity(basket, 10, 10));
            }
            r.Open();
            Assert.True(r.UI.ReopenItemActionPopupFor(item));
            var popup = Get(r.UI, "_itemActionPopup");
            var actions = (IList)Get(popup, "Actions");
            var target = (Entity)Get(actions[row], "Container");
            Assert.NotNull(target);
            popup.GetType().GetField("CursorIndex", Members).SetValue(popup, row);
            Call(r.UI, "Render");
            input.Keys(Key.K);
            // Match the input handler's device observation before painting shortcuts.
            NativeGamepadInput.ObserveHintDevice();
            Assert.False(NativeGamepadInput.ShowHints);
            r.UI.HandleInput();
            Assert.AreEqual(row - 1, Get(popup, "CursorIndex"));
            input.Keys(Key.J);
            r.UI.HandleInput();
            Assert.AreEqual(row, Get(popup, "CursorIndex"));
            Assert.True(r.Pack.Contains(item));
            string expected = prefix + "Put in " + target.GetDisplayName();
            Assert.That(r.Labels().Select(label => label.Content), Does.Contain(expected));
            if (choose == Key.Enter)
                Assert.False(r.Labels().Any(label => label.Content.EndsWith(") " + expected)));
            Assert.False(r.Labels().Any(label => label.Content.StartsWith("j) ") || label.Content.StartsWith("k) ")));
            if (choose != Key.Enter)
            {
                input.Keys(Key.K);
                r.UI.HandleInput();
                Assert.AreEqual(row - 1, Get(popup, "CursorIndex"));
            }
            input.Keys(choose);
            r.UI.HandleInput();
            Assert.AreSame(target, item.GetPart<PhysicsPart>().InInventory);
            Assert.False(r.Pack.Contains(item));
        }

        [Test]
        public void RebuildPreservesExactSelectedOwnerWhenEarlierRowsDisappear()
        {
            using (var input = new NativeNavigationScope())
            using (var r = new Rig())
            {
                for (int i = 0; i < 3; i++) r.Carry("Dagger", "matching dagger");
                r.Open(); r.Tab(1); CountedToggle(r);
                var ordered = r.Rows("_rows").Cast<object>().Select(row => Get(row, "Item"))
                    .OfType<InventoryScreenData.ItemDisplay>().Select(display => display.Item).ToArray();
                Assert.AreEqual(3, ordered.Length);
                Entity selected = ordered[1]; int oldRow = r.InventoryRow(selected);
                Call(r.UI, "SelectLedgerHit", r.FindHit("Item", oldRow)); Call(r.UI, "Render");
                AssertSelectedItemIsPainted(r, selected);
                r.Tab(4); Assert.True(r.Pack.RemoveObject(ordered[0]));
                Call(r.UI, "Rebuild"); Call(r.UI, "Render");
                Assert.Less(r.InventoryRow(selected), oldRow, "Actual row index changed while exact owner survived.");
                r.Tab(1); AssertSelectedItemIsPainted(r, selected);
                var snapshot = Get(r.UI, "_ledgerSelectionDocument");
                for (int i = 0; i < 3; i++) Call(r.UI, "Render");
                Assert.AreSame(snapshot, Get(r.UI, "_ledgerSelectionDocument"), "An incidental repaint must reuse its inspection snapshot.");
                AssertSelectedItemIsPainted(r, selected);
                Assert.True(r.Pack.Contains(ordered[2])); Assert.False(r.Pack.Contains(ordered[0]));
                Assert.False(r.UI.ConsumePendingEverydayTurn()); Assert.IsNull(Get(r.UI, "_itemActionPopup"));
            }
        }

        [Test]
        public void RebuildRetiresRemovedSelectionAndChoosesCurrentRemainingOwner()
        {
            using (var input = new NativeNavigationScope())
            using (var r = new Rig())
            {
                r.Carry("Dagger", "remaining dagger"); r.Carry("Dagger", "departing dagger");
                r.Open(); r.Tab(1);
                var ordered = r.Rows("_rows").Cast<object>().Select(row => Get(row, "Item"))
                    .OfType<InventoryScreenData.ItemDisplay>().Select(display => display.Item).ToArray();
                Entity remaining = ordered[0], departing = ordered[1];
                Call(r.UI, "SelectLedgerHit", r.FindHit("Item", r.InventoryRow(departing))); Call(r.UI, "Render");
                AssertSelectedItemIsPainted(r, departing);
                Assert.True(r.Pack.RemoveObject(departing));
                Call(r.UI, "Rebuild"); Call(r.UI, "Render");
                AssertSelectedItemIsPainted(r, remaining);
                Assert.That(r.Labels().Any(label => label.Content == departing.GetDisplayName()), Is.False, "Removed-owner title cannot survive in the detail panel.");
                Assert.AreEqual(1, r.Pack.Objects.Count); Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.IsNull(Get(r.UI, "_itemActionPopup"));
            }
        }

        [Test]
        public void EmptyPackStaysNeutralUntilARealItemArrives()
        {
            using (var input = new NativeNavigationScope())
            using (var r = new Rig())
            {
                r.Open(); r.Tab(1);
                Assert.Zero(r.Rows("_rows").Count); Assert.IsNull(Get(r.UI, "_ledgerSelectionDocument"));
                Assert.That(r.Labels().Any(label => label.Content == "Your pack is empty."), Is.True);
                Assert.False(r.Hits().Any(hit => Kind(hit) == "Item" || Kind(hit) == "Details"));
                var tonic = r.Carry("HealingTonic"); Call(r.UI, "Rebuild"); Call(r.UI, "Render");
                AssertSelectedItemIsPainted(r, tonic);
                Assert.IsNull(Get(r.UI, "_itemActionPopup")); Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [Test]
        public void SearchSuppressesDetailsAndRestoresCurrentMatchingSelection()
        {
            using (var input = new NativeNavigationScope())
            using (var r = new Rig())
            {
                var tonic = r.Carry("HealingTonic", "ledger tonic"); r.Carry("DriedMeat");
                var before = r.Pack.Objects.ToArray(); r.Open(); r.Tab(1);
                Call(r.UI, "SelectLedgerHit", r.FindHit("Item", r.InventoryRow(tonic))); Call(r.UI, "Render");
                AssertSelectedItemIsPainted(r, tonic);
                var retained = Get(r.UI, "_ledgerSelectionDocument");
                Action hidden = () =>
                {
                    Assert.AreSame(retained, Get(r.UI, "_ledgerSelectionDocument"), "Keep the private snapshot to avoid another description query on cancel.");
                    Assert.IsNull(r.UI.SelectedDecisionPresentation(out var text)); Assert.IsNull(text, "No retained prose is exposed while typing.");
                    Assert.False(r.Hits().Any(hit => Kind(hit) == "Details"));
                };
                Call(r.UI, "BeginInventorySearch");
                Assert.True((bool)Get(r.UI, "_inventorySearchActive")); hidden();
                Call(r.UI, "SetInventoryQuery", "zzznomatchingitem");
                Assert.Zero(r.Rows("_rows").Count); hidden();
                Assert.False(r.Hits().Any(hit => Kind(hit) == "Item" || Kind(hit) == "Details"));
                Call(r.UI, "SetInventoryQuery", "ledger tonic");
                Assert.GreaterOrEqual(r.InventoryRow(tonic), 0);
                hidden();
                input.Keys(Key.Enter); r.UI.HandleInput();
                Assert.False((bool)Get(r.UI, "_inventorySearchActive")); AssertSelectedItemIsPainted(r, tonic);
                Call(r.UI, "SetInventoryQuery", ""); AssertSelectedItemIsPainted(r, tonic);
                CollectionAssert.AreEqual(before, r.Pack.Objects);
                Assert.IsNull(Get(r.UI, "_itemActionPopup")); Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        static void AssertSelectedItemIsPainted(Rig r, Entity expected)
        {
            Assert.AreEqual(1, Get(r.UI, "_panel"));
            int row = (int)Get(r.UI, "_cursorIndex"); var rows = r.Rows("_rows");
            Assert.That(row, Is.InRange(0, rows.Count - 1));
            Assert.False((bool)Get(rows[row], "IsHeader"), "Inventory focus must select an actual carried item, not a category header.");
            var display = Get(rows[row], "Item") as InventoryScreenData.ItemDisplay;
            Assert.NotNull(display); Assert.AreSame(expected, display.Item);
            Assert.AreSame(expected, Get(r.UI, "_ledgerSelectionOwner"));
            var document = Get(r.UI, "_ledgerSelectionDocument") as AnnouncementDocument;
            Assert.NotNull(document, "Inspect the already-painted snapshot; do not build another description in the test.");
            Assert.AreSame(expected, document.GetType().GetProperty("Subject", Members).GetValue(document));
            Assert.True(ExamineDocumentBuilder.IsCurrentSubject(document));
            Assert.That(r.Labels().Any(label => r.BoundsOf(label).xMin >= ((Rect)Get(Get(r.UI, "_denseLayout"), "DetailBounds")).xMin
                && label.Content == expected.GetDisplayName()), Is.True, "The selected-item pane must identify the exact owner.");
            Rect hit = Bounds(r.FindHit("Item", row));
            Color gold = new Color(.97f, .77f, .33f);
            Assert.That(r.UI.GetComponentsInChildren<UnityEngine.UI.Image>(true).Any(image => image.isActiveAndEnabled
                && image.color == gold && image.rectTransform.anchoredPosition == new Vector2(hit.x, -hit.y)
                && image.rectTransform.sizeDelta == new Vector2(3, hit.height)), Is.True,
                "The actual selected row must have its painted gold stripe, inside the visible list window.");
        }

        [TestCase(1280, 800)] [TestCase(1920, 1080)]
        public void ScreenPointUsesThePaintedTabAndExactOwnedItemAtBothViewportShapes(int width, int height)
        {
            using (var r = new Rig(width, height))
            {
                var tonic = r.Carry("HealingTonic"); r.Carry("DriedMeat");
                r.Open();
                int originalCursor = (int)Get(r.UI, "_cursorIndex");
                Assert.AreEqual(-1, r.HitAtScreen(r.ToScreen(new Vector2(8, 8))), "Blank canvas has no semantic action.");
                Assert.AreEqual(0, Get(r.UI, "_panel")); Assert.AreEqual(originalCursor, Get(r.UI, "_cursorIndex"));
                Assert.IsNull(Get(r.UI, "_itemActionPopup"));
                r.ActivatePainted(r.FindHit("Tab", 1));
                Assert.AreEqual(1, Get(r.UI, "_panel"));
                int row = r.InventoryRow(tonic);
                object hit = r.FindHit("Item", row);
                var display = (InventoryScreenData.ItemDisplay)Get(r.Rows("_rows")[row], "Item");
                Assert.That(r.Labels().Any(t => t.Content == display.Name && r.BoundsOf(t).Overlaps(Bounds(hit))),
                    Is.True, "The hit must belong to an actual painted list owner, not only its detail title.");
                r.ActivatePainted(hit);
                var popup = Get(r.UI, "_itemActionPopup");
                Assert.NotNull(popup); Assert.AreSame(tonic, Get(popup, "Item"));
                Assert.True(r.Pack.Contains(tonic)); Assert.AreEqual(1, tonic.GetPart<StackerPart>().StackCount);
                Assert.False(r.UI.ConsumePendingEverydayTurn()); Assert.IsNull(r.UI.ConsumePendingThrowRequest());
                Call(r.UI, "CancelLedgerPopup");
                Assert.IsNull(Get(r.UI, "_itemActionPopup")); Assert.AreEqual(row, Get(r.UI, "_cursorIndex"));
                Assert.AreEqual(-1, r.HitAtScreen(r.ToScreen(new Vector2(8, 8))));
                Assert.True(r.UI.IsOpen); Assert.True(r.Pack.Contains(tonic));
                object[] outside = { new Vector2(-width, -height), Vector2.zero };
                Assert.False((bool)CallArgs(r.UI, "LedgerPoint", outside), "Offscreen input must not map into the ledger.");
            }
        }

        [TestCase(1280, 800)] [TestCase(1920, 1080)]
        public void NativeMousePressUsesTheActualPaintedTinkeringTab(int width, int height)
        {
            using (var input = new NativeMouseScope())
            using (var r = new Rig(width, height))
            {
                r.Open();
                Vector2 screen = r.ToScreen(Bounds(r.FindHit("Tab", 2)).center);
                Assert.GreaterOrEqual(r.HitAtScreen(screen), 0, "The native screen point comes from the actually painted tab.");
                input.State(screen);
                Assert.False((bool)Call(r.UI, "HandleLedgerPointer"));
                Assert.AreEqual(0, Get(r.UI, "_panel"), "Hover alone must not activate a tab.");
                input.State(screen, pressed: true);
                Assert.AreSame(input.Mouse, Mouse.current);
                Assert.AreEqual(screen, Mouse.current.position.ReadValue());
                Assert.True(Mouse.current.leftButton.wasPressedThisFrame);
                Assert.True((bool)Call(r.UI, "HandleLedgerPointer"), "Consume the actual Input System mouse press.");
                Assert.AreEqual(2, Get(r.UI, "_panel"), "The native mouse must reach Tinkering even when legacy Input reports another position.");
                Assert.True(r.UI.IsOpen); Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.IsNull(r.UI.ConsumePendingThrowRequest());
            }
        }

        [TestCase(1280, 800)] [TestCase(1920, 1080)]
        public void ClickingOneVesselShowsOnlyItsExactContentsIndentedBeneathIt(int width, int height)
        {
            using (var input = new NativeMouseScope())
            using (var r = new Rig(width, height))
            {
                var first = r.Factory.CreateEntity("FieldSatchel");
                var second = r.Factory.CreateEntity("FieldSatchel");
                var ration = r.Factory.CreateEntity("DriedMeat");
                var otherRation = r.Factory.CreateEntity("DriedMeat");
                Assert.True(first.GetPart<ContainerPart>().AddItem(ration));
                Assert.True(second.GetPart<ContainerPart>().AddItem(otherRation));
                Assert.True(r.Pack.AddObject(first));
                Assert.True(r.Pack.AddObject(second));
                int total = r.Pack.GetCarriedWeight();
                r.Open();
                r.Tab(1);
                Click(first);
                int firstRow = r.InventoryRow(first);
                int childRow = r.InventoryRow(ration);
                Assert.AreEqual(firstRow + 1, childRow);
                Assert.False(r.Rows("_rows").Cast<object>().Any(row =>
                    Get(row, "Item") is InventoryScreenData.ItemDisplay display && display.Item == otherRation));
                Assert.IsNull(Get(r.UI, "_itemActionPopup"));

                Rect parentHit = Bounds(r.FindHit("Item", firstRow));
                Rect childHit = Bounds(r.FindHit("Item", childRow));
                var parentName = r.Labels().First(label => label.Content.Contains(first.GetDisplayName())
                    && r.BoundsOf(label).Overlaps(parentHit));
                var childName = r.Labels().First(label => label.Content.Contains(ration.GetDisplayName())
                    && r.BoundsOf(label).Overlaps(childHit));
                Assert.Greater(r.BoundsOf(childName).xMin, r.BoundsOf(parentName).xMin + 5f);

                Click(second);
                Assert.AreEqual(r.InventoryRow(second) + 1, r.InventoryRow(otherRation));
                Click(first);
                Assert.False(r.Rows("_rows").Cast<object>().Any(row =>
                    Get(row, "Item") is InventoryScreenData.ItemDisplay display && display.Item == ration));
                Assert.AreEqual(r.InventoryRow(second) + 1, r.InventoryRow(otherRation));
                Assert.AreSame(first, ration.GetPart<PhysicsPart>().InInventory);
                Assert.AreSame(second, otherRation.GetPart<PhysicsPart>().InInventory);
                Assert.AreEqual(total, r.Pack.GetCarriedWeight());
                Assert.False(r.UI.ConsumePendingEverydayTurn());

                void Click(Entity vessel)
                {
                    var screen = r.ToScreen(Bounds(r.FindHit("Item", r.InventoryRow(vessel))).center);
                    input.State(screen);
                    input.State(screen, pressed: true);
                    Assert.True((bool)Call(r.UI, "HandleLedgerPointer"));
                    input.State(screen);
                    Canvas.ForceUpdateCanvases();
                }
            }
        }

        [Test]
        public void NativeMouseParkedBeforeOpeningCannotOverrideEquipmentUntilItActuallyMoves()
        {
            using (var input = new NativeMouseScope())
            using (var r = new Rig())
            {
                var blade = r.Carry("Dagger"); r.Open();
                var rows = (List<(string heading, Entity item, bool fits)>)Get(r.UI, "_equipmentGear");
                int row = rows.FindIndex(entry => entry.item == blade);
                Assert.GreaterOrEqual(row, 0);
                Vector2 parked = r.ToScreen(Bounds(r.FindHit("EquipmentGear", row)).center);
                if (parked == (Vector2)Input.mousePosition) parked += Vector2.right * 4;
                Assert.AreNotEqual((Vector2)Input.mousePosition, parked);
                Assert.AreEqual("EquipmentGear", Kind(r.Hits()[r.HitAtScreen(parked)]));
                r.UI.Close();
                input.State(parked);
                r.Open();
                Assert.AreEqual(0, Get(r.UI, "_panel"));
                int initialEquipment = (int)Get(r.UI, "_equipCursorIndex");
                input.State(parked);
                Assert.False(Mouse.current.leftButton.wasPressedThisFrame);
                Assert.False((bool)Call(r.UI, "HandleLedgerPointer"));
                Assert.False((bool)Get(r.UI, "_equipmentGearFocus"));
                Assert.AreEqual(initialEquipment, Get(r.UI, "_equipCursorIndex"));

                // Moving over the narrower gear pane compares the exact item.
                Vector2 moved = parked + Vector2.right * 4;
                Assert.AreEqual(row, Index(r.Hits()[r.HitAtScreen(moved)]));
                input.State(moved);
                Assert.False((bool)Call(r.UI, "HandleLedgerPointer"));
                Assert.AreEqual(0, Get(r.UI, "_panel"));
                Assert.True((bool)Get(r.UI, "_equipmentGearFocus"));
                Assert.AreSame(blade, Get(r.UI, "_equipmentGearItem"));
                Assert.IsNull(Get(r.UI, "_equipPopup")); Assert.True(r.Pack.Contains(blade));
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                r.UI.Close(); r.Open();
                Assert.False((bool)Get(r.UI, "_equipmentGearFocus"));
                Assert.IsNull(Get(r.UI, "_equipPopup"));
            }
        }

        [Test]
        public void EquipmentGearPaneGroupsOnlyWearableInventoryAndFiltersForTheSelectedSlot()
        {
            using (var r = new Rig())
            {
                var sword = r.Carry("LongSword");
                var cloak = r.Carry("Cloak");
                var tonic = r.Carry("HealingTonic");
                r.Open();
                var slots = InventoryScreenData.Build(r.Player).Equipment;
                typeof(InventoryUI).GetField("_equipCursorIndex", Members).SetValue(r.UI, slots.FindIndex(slot => slot.SlotName == "Back"));
                Call(r.UI, "Render");
                var rows = (List<(string heading, Entity item, bool fits)>)Get(r.UI, "_equipmentGear");
                Assert.That(rows.Any(row => row.heading == "Weapons"));
                Assert.That(rows.Any(row => row.heading == "Armor"));
                Assert.That(rows.Any(row => row.item == sword && !row.fits));
                Assert.That(rows.Any(row => row.item == cloak && row.fits));
                Assert.False(rows.Any(row => row.item == tonic));
                Call(r.UI, "ToggleEquipmentGearFilter");
                Assert.That(rows.Where(row => row.item != null).Select(row => row.item), Is.EqualTo(new[] { cloak }));
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [Test]
        public void SelectingAvailableGearShowsBothPlacementChoicesAndExactAutomaticReplacements()
        {
            using (var r = new Rig())
            {
                var hands = r.Player.GetPart<Body>().GetEquippableSlots("Hand");
                var dagger = r.Carry("Dagger", "left blade");
                var buckler = r.Carry("Buckler", "right shield");
                Assert.True(r.Pack.EquipToBodyPart(dagger, hands[0]));
                Assert.True(r.Pack.EquipToBodyPart(buckler, hands[1]));
                var sword = r.Carry("Greatsword");
                r.Open();
                var rows = (List<(string heading, Entity item, bool fits)>)Get(r.UI, "_equipmentGear");
                int row = rows.FindIndex(entry => entry.item == sword);
                r.ActivatePainted(r.FindHit("EquipmentGear", row));
                Assert.AreEqual(0, Get(r.UI, "_panel"));
                Assert.NotNull(Get(r.UI, "_itemActionPopup"));
                var modal = (Rect)Get(r.UI, "_ledgerModalBounds");
                Assert.That(modal.center, Is.EqualTo(new Vector2(640, 400)));
                string text = r.UI.SelectedDecisionDetails();
                StringAssert.Contains(hands[0].GetDisplayName() + ": left blade", text);
                StringAssert.Contains(hands[1].GetDisplayName() + ": right shield", text);
                Assert.That(ActionIndex(r, "equip_manual"), Is.GreaterThanOrEqualTo(0));
                Assert.AreSame(dagger, hands[0]._Equipped);
                Assert.AreSame(buckler, hands[1]._Equipped);
                Assert.True(r.Pack.Contains(sword));

                r.ActivatePainted(r.FindHit("Cancel", 0));
                Assert.IsNull(Get(r.UI, "_itemActionPopup"));
                Assert.AreSame(dagger, hands[0]._Equipped);
                Assert.AreSame(buckler, hands[1]._Equipped);
                r.ActivatePainted(r.FindHit("EquipmentGear", row));
                r.ActivatePainted(r.FindHit("PopupRow", ActionIndex(r, "equip_auto")));
                Assert.IsNull(Get(r.UI, "_itemActionPopup"));
                Assert.IsNull(Get(r.UI, "_displaceConfirm"));
                Assert.That(hands.All(hand => hand._Equipped == sword));
                CollectionAssert.Contains(r.Pack.Objects, dagger);
                CollectionAssert.Contains(r.Pack.Objects, buckler);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [Test]
        public void ManualPlacementFromAvailableGearUsesTheExactSelectedHand()
        {
            using (var r = new Rig())
            {
                var hands = r.Player.GetPart<Body>().GetEquippableSlots("Hand");
                var first = r.Carry("Dagger", "first hand blade");
                var second = r.Carry("Dagger", "second hand blade");
                Assert.True(r.Pack.EquipToBodyPart(first, hands[0]));
                Assert.True(r.Pack.EquipToBodyPart(second, hands[1]));
                var sword = r.Carry("LongSword");
                r.Open();
                var rows = (List<(string heading, Entity item, bool fits)>)Get(r.UI, "_equipmentGear");
                r.ActivatePainted(r.FindHit("EquipmentGear", rows.FindIndex(entry => entry.item == sword)));
                r.ActivatePainted(r.FindHit("PopupRow", ActionIndex(r, "equip_manual")));
                var picker = Get(r.UI, "_itemActionPopup");
                Assert.True((bool)Get(picker, "InBodyPartPicker"));
                var choices = (List<BodyPart>)Get(picker, "BodyParts");
                r.ActivatePainted(r.FindHit("PopupRow", choices.IndexOf(hands[1])));
                Assert.True(HasPaintedDisplacement(r, new InventorySystem.Displacement { BodyPart = hands[1], Item = second }));
                Assert.AreSame(first, hands[0]._Equipped);
                Assert.AreSame(second, hands[1]._Equipped);
                var changed = r.Carry("Buckler", "new right-hand shield");
                Assert.True(r.Pack.UnequipFromBodyPart(hands[1]));
                Assert.True(r.Pack.EquipToBodyPart(changed, hands[1]));
                r.ActivatePainted(r.FindHit("DisplaceYes", 0));
                Assert.AreSame(changed, hands[1]._Equipped);
                Assert.True(HasPaintedDisplacement(r, new InventorySystem.Displacement { BodyPart = hands[1], Item = changed }));
                r.ActivatePainted(r.FindHit("DisplaceYes", 0));
                Assert.AreSame(first, hands[0]._Equipped);
                Assert.AreSame(sword, hands[1]._Equipped);
                CollectionAssert.Contains(r.Pack.Objects, second);
                CollectionAssert.Contains(r.Pack.Objects, changed);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [Test]
        public void NativeMouseHeldPressDoesNotRepeatTheActualCraftPick()
        {
            using (var input = new NativeMouseScope())
            using (var r = new Rig())
            {
                var blade = r.Carry("SteelBladeComponent"); r.Open(); r.Tab(4);
                Vector2 screen = r.ToScreen(Bounds(r.FindHit("CraftRow", r.CraftRow(blade))).center);
                input.State(screen);
                Assert.False((bool)Call(r.UI, "HandleLedgerPointer"));
                Assert.False(CraftingMarkPart.IsMarked(blade), "Pointer motion and stationary frames cannot select crafting inputs.");
                input.State(screen, pressed: true);
                Assert.True((bool)Call(r.UI, "HandleLedgerPointer"));
                Assert.True(CraftingMarkPart.IsMarked(blade));
                input.State(screen, pressed: true);
                Assert.False(Mouse.current.leftButton.wasPressedThisFrame);
                Assert.False((bool)Call(r.UI, "HandleLedgerPointer"));
                Assert.True(CraftingMarkPart.IsMarked(blade), "Holding the same press cannot toggle the actual input back off.");
                input.State(screen);
                Assert.False((bool)Call(r.UI, "HandleLedgerPointer"));
                Assert.True(CraftingMarkPart.IsMarked(blade));
                input.State(screen, pressed: true);
                Assert.True((bool)Call(r.UI, "HandleLedgerPointer"));
                Assert.False(CraftingMarkPart.IsMarked(blade), "A separate release and press toggles the same owned input once.");
                Assert.True(r.Pack.Contains(blade)); Assert.AreEqual(1, r.Pack.Objects.Count);
                Assert.False(r.UI.ConsumePendingEverydayTurn()); Assert.IsNull(r.UI.ConsumePendingThrowRequest());
            }
        }

        [Test]
        public void NativeMouseWheelMovesSelectionOnceWithoutPickingOrRepeatingOnAStationaryFrame()
        {
            using (var input = new NativeMouseScope())
            using (var r = new Rig())
            {
                var first = r.Carry("SteelBladeComponent", "blade a");
                var second = r.Carry("SteelBladeComponent", "blade b");
                r.Open(); r.Tab(4);
                int firstRow = r.CraftRow(first), secondRow = r.CraftRow(second);
                Assert.Less(firstRow, secondRow);
                Call(r.UI, "SelectLedgerHit", r.FindHit("CraftRow", firstRow)); Call(r.UI, "Render");
                Vector2 screen = r.ToScreen(new Vector2(8, 8));
                Assert.AreEqual(-1, r.HitAtScreen(screen), "Use blank space inside the real canvas so hover cannot reset the wheel selection.");
                input.State(screen);
                Assert.False((bool)Call(r.UI, "HandleLedgerPointer")); Assert.AreEqual(firstRow, Get(r.UI, "_craftCursorIndex"));
                input.State(screen, wheel: -120);
                Assert.AreEqual(-120f, Mouse.current.scroll.ReadValue().y);
                Assert.True((bool)Call(r.UI, "HandleLedgerPointer"));
                Assert.AreEqual(secondRow, Get(r.UI, "_craftCursorIndex"));
                input.State(screen);
                Assert.False((bool)Call(r.UI, "HandleLedgerPointer"));
                Assert.AreEqual(secondRow, Get(r.UI, "_craftCursorIndex"), "A stationary no-wheel frame must not replay the previous delta.");
                Assert.False(CraftingMarkPart.IsMarked(first)); Assert.False(CraftingMarkPart.IsMarked(second));
                Assert.AreEqual(2, r.Pack.Objects.Count); Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [Test]
        public void NativeMouseOutsideCanvasDoesNotActivateOrScrollTheCurrentCraftSelection()
        {
            using (var input = new NativeMouseScope())
            using (var r = new Rig())
            {
                var first = r.Carry("SteelBladeComponent", "blade a");
                var second = r.Carry("SteelBladeComponent", "blade b");
                r.Open(); r.Tab(4);
                int row = r.CraftRow(first);
                Call(r.UI, "SelectLedgerHit", r.FindHit("CraftRow", row)); Call(r.UI, "Render");
                var outside = new Vector2(-1280, -800);
                Assert.AreEqual(-1, r.HitAtScreen(outside));
                input.State(outside); Call(r.UI, "HandleLedgerPointer");
                input.State(outside, pressed: true, wheel: -120); Call(r.UI, "HandleLedgerPointer");
                Assert.AreEqual(row, Get(r.UI, "_craftCursorIndex")); Assert.AreEqual(4, Get(r.UI, "_panel"));
                Assert.False(CraftingMarkPart.IsMarked(first)); Assert.False(CraftingMarkPart.IsMarked(second));
                Assert.IsNull(Get(r.UI, "_itemActionPopup")); Assert.True(r.UI.IsOpen);
                Assert.AreEqual(2, r.Pack.Objects.Count); Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [Test]
        public void LastRealCraftRowStaysPaintedAndClickableAfterNavigationPastTheVisibleWindow()
        {
            using (var r = new Rig())
            {
                var blades = new List<Entity>();
                for (int i = 0; i < 18; i++) blades.Add(r.Carry("SteelBladeComponent", "blade " + i));
                var oak = r.Carry("OakHaftComponent"); var binding = r.Carry("LeatherBindingComponent");
                r.Open(); r.Tab(4);
                var rows = r.Rows("_craftRows"); Assert.Greater(rows.Count, 12);
                int last = r.CraftRow(binding);
                Assert.That(r.Hits().Any(h => Kind(h) == "CraftRow" && Index(h) == last), Is.False,
                    "Precondition: the last actual component starts below the visible window.");
                for (int i = 0; i < rows.Count; i++) { Call(r.UI, "MoveLedgerSelection", 1); Call(r.UI, "Render"); }
                Assert.AreEqual(last, Get(r.UI, "_craftCursorIndex"));
                Assert.Greater((int)Get(r.UI, "_craftScrollOffset"), 0);
                object finalHit = r.FindHit("CraftRow", last);
                Assert.That(r.Labels().Any(t => t.Content.Contains(binding.GetDisplayName()) && r.BoundsOf(t).Overlaps(Bounds(finalHit))), Is.True);
                r.ActivatePainted(finalHit);
                Assert.True(CraftingMarkPart.IsMarked(binding)); Assert.False(CraftingMarkPart.IsMarked(oak));
                Assert.That(blades.All(item => !CraftingMarkPart.IsMarked(item)), Is.True);
                r.ActivatePainted(r.FindHit("CraftRow", r.CraftRow(binding)));
                Assert.False(CraftingMarkPart.IsMarked(binding), "Same row toggles its own pick back off.");
                Assert.AreEqual(20, r.Pack.Objects.Count); Assert.True(r.Pack.Contains(binding));
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [Test]
        public void PaintedCraftSectionHeadersAndEmptyNotesNeverOwnItemActions()
        {
            using (var r = new Rig())
            {
                var blade = r.Carry("SteelBladeComponent"); r.Open(); r.Tab(4);
                var rows = r.Rows("_craftRows");
                var header = r.Labels().Single(t => t.Content == "Heads / blades");
                var empty = r.Labels().First(t => t.Content.Trim() == "(none carried)");
                Assert.AreEqual(-1, r.HitAtScreen(r.ToScreen(r.BoundsOf(header).center)));
                Assert.AreEqual(-1, r.HitAtScreen(r.ToScreen(r.BoundsOf(empty).center)));
                foreach (object hit in r.Hits().Where(h => Kind(h) == "CraftRow"))
                    Assert.True((bool)Get(rows[Index(hit)], "IsSelectable"), "Every craft hit must resolve to a selectable actual input.");
                Assert.That(r.Hits().Any(h => Kind(h) == "CraftRow" && Index(h) == r.CraftRow(blade)), Is.True,
                    "Positive control: a real selectable row still has its hit.");
                Assert.False(CraftingMarkPart.IsMarked(blade)); Assert.IsNull(Get(r.UI, "_itemActionPopup"));
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void RepaintingCachedCraftingDoesNotNormalizeNewMarksOrRecomputeItsSelection(bool duplicate)
        {
            using (var r = new Rig())
            {
                var steel = r.Carry("SteelBladeComponent"); var iron = r.Carry("IronSpikeComponent");
                var oak = r.Carry("OakHaftComponent"); var binding = r.Carry("LeatherBindingComponent");
                CraftingMarkPart.Toggle(steel); CraftingMarkPart.Toggle(oak); CraftingMarkPart.Toggle(binding);
                r.Open(); r.Tab(4);
                var preview = (ForgePreview)Get(r.UI, "_forgePreview"); Assert.True(preview.IsComplete);
                Assert.AreSame(steel, Get(r.UI, "_pickedBlade"));
                if (duplicate) CraftingMarkPart.Toggle(iron);
                var steelMarker = steel.GetPart<CraftingMarkPart>(); var ironMarker = iron.GetPart<CraftingMarkPart>();
                var originalOrder = r.Pack.Objects.ToArray();
                for (int i = 0; i < 8; i++) Call(r.UI, "Render");
                Assert.AreSame(steelMarker, steel.GetPart<CraftingMarkPart>());
                Assert.AreSame(ironMarker, iron.GetPart<CraftingMarkPart>());
                Assert.AreEqual(duplicate, CraftingMarkPart.IsMarked(iron));
                Assert.AreEqual(preview, Get(r.UI, "_forgePreview")); Assert.AreSame(steel, Get(r.UI, "_pickedBlade"));
                CollectionAssert.AreEqual(originalOrder, r.Pack.Objects);
                Assert.That(originalOrder.All(item => item.GetPart<StackerPart>().StackCount == 1 && item.GetPart<PhysicsPart>().InInventory == r.Player), Is.True);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                // Counter-control: the existing explicit rebuild still performs its
                // documented normalization. A renderer that calls it would fail above.
                Call(r.UI, "Rebuild");
                Assert.AreEqual(!duplicate, CraftingMarkPart.IsMarked(steel));
                Assert.AreEqual(duplicate, CraftingMarkPart.IsMarked(iron));
                Assert.AreSame(duplicate ? iron : steel, Get(r.UI, "_pickedBlade"));
            }
        }

        [Test]
        public void AllTenActualHotbarOwnersArePaintedAndClearingTheLastLeavesTheOtherNineAlone()
        {
            using (var r = new Rig())
            {
                var previous = r.Player.GetPart<ActivatedAbilitiesPart>(); if (previous != null) r.Player.RemovePart(previous);
                var abilities = new ActivatedAbilitiesPart(); r.Player.AddPart(abilities);
                var ids = new Guid[ActivatedAbilitiesPart.SlotCount];
                for (int slot = 0; slot < ids.Length; slot++)
                    ids[slot] = abilities.AddAbility("Mapped power " + (slot + 1), "LedgerMappedPower" + slot, "Audit");
                abilities.GetAbilityBySlot(9).CooldownRemaining = 7;
                r.Open(); r.Tab(3);
                for (int slot = 0; slot < ids.Length; slot++)
                {
                    string name = abilities.GetAbilityBySlot(slot).DisplayName;
                    object row = r.Hits().First(h => Kind(h) == "AbilitySlot" && Index(h) == slot
                        && r.Labels().Any(t => t.Content == name && r.BoundsOf(t).Overlaps(Bounds(h))));
                    Call(r.UI, "SelectLedgerHit", row); Call(r.UI, "Render");
                    Assert.AreEqual(slot, Get(r.UI, "_abilitiesCursorSlot"));
                    CollectionAssert.AreEqual(ids, abilities.SlotAssignments);
                }
                Assert.AreEqual(7, abilities.GetAbilityBySlot(9).CooldownRemaining);
                r.ActivatePainted(r.FindHit("ClearAbility", 9));
                Assert.AreEqual(Guid.Empty, abilities.SlotAssignments[9]);
                for (int slot = 0; slot < 9; slot++) Assert.AreEqual(ids[slot], abilities.SlotAssignments[slot]);
                Assert.AreEqual(7, abilities.GetAbility(ids[9]).CooldownRemaining, "Clearing a binding does not alter the ability itself.");
                Assert.That(r.Hits().Any(h => Kind(h) == "ClearAbility"), Is.False, "An empty selected slot has no clear action.");
                Assert.That(r.Labels().Any(t => t.Content == "Empty" && r.Hits().Any(h => Kind(h) == "AbilitySlot" && Index(h) == 9 && r.BoundsOf(t).Overlaps(Bounds(h)))), Is.True);
                Assert.False(r.UI.ConsumePendingEverydayTurn()); Assert.IsNull(r.UI.ConsumePendingThrowRequest());
            }
        }

        [TestCase(0)] [TestCase(1)]
        public void DisplacementPreviewIdentifiesTheExactHandWhenBothWeaponsHaveTheSameName(int handIndex)
        {
            using (var r = new Rig())
            {
                var hands = r.Player.GetPart<Body>().GetPartsByType("Hand");
                Assert.AreEqual(2, hands.Count);
                Assert.AreNotEqual(hands[0].GetDisplayName(), hands[1].GetDisplayName());
                var blades = new[] { r.Carry("Dagger", "matching dagger"), r.Carry("Dagger", "matching dagger") };
                for (int i = 0; i < 2; i++) Assert.True(r.Pack.EquipToBodyPart(blades[i], hands[i]));
                var candidate = r.Carry("LongSword", "candidate long sword");
                var carriedBefore = r.Pack.Objects.ToArray();
                r.Open(); OpenManualDisplacement(r, candidate, hands[handIndex]);
                var popup = Get(r.UI, "_displaceConfirm"); Assert.NotNull(popup);
                var displaced = (List<InventorySystem.Displacement>)Get(popup, "Displacements");
                Assert.AreEqual(1, displaced.Count); Assert.AreSame(blades[handIndex], displaced[0].Item);
                Assert.AreSame(hands[handIndex], displaced[0].BodyPart);
                Assert.True(HasPaintedDisplacement(r, displaced[0]),
                    "The confirmation must pair the identical weapon name with its actual displaced hand, not just show the name.");
                Assert.False(HasPaintedDisplacement(r, new InventorySystem.Displacement
                    { Item = blades[1 - handIndex], BodyPart = hands[1 - handIndex] }), "Do not name the unaffected hand as displaced.");
                CollectionAssert.AreEqual(carriedBefore, r.Pack.Objects);
                for (int i = 0; i < 2; i++) Assert.AreSame(blades[i], hands[i]._Equipped);
                Assert.AreSame(r.Player, candidate.GetPart<PhysicsPart>().InInventory);
                Assert.IsNull(candidate.GetPart<PhysicsPart>().Equipped);
                Assert.False(r.UI.ConsumePendingEverydayTurn());

                r.ActivatePainted(r.FindHit("DisplaceNo", 0));
                Assert.IsNull(Get(r.UI, "_displaceConfirm"));
                CollectionAssert.AreEqual(carriedBefore, r.Pack.Objects);
                for (int i = 0; i < 2; i++) Assert.AreSame(blades[i], hands[i]._Equipped);
                OpenManualDisplacement(r, candidate, hands[handIndex]);
                r.ActivatePainted(r.FindHit("DisplaceYes", 0));
                Assert.IsNull(Get(r.UI, "_displaceConfirm"));
                Assert.AreSame(candidate, hands[handIndex]._Equipped);
                Assert.AreSame(blades[1 - handIndex], hands[1 - handIndex]._Equipped);
                Assert.AreSame(r.Player, blades[handIndex].GetPart<PhysicsPart>().InInventory);
                Assert.IsNull(blades[handIndex].GetPart<PhysicsPart>().Equipped);
                Assert.AreSame(r.Player, candidate.GetPart<PhysicsPart>().Equipped);
                Assert.False(r.UI.ConsumePendingEverydayTurn()); Assert.IsNull(r.UI.ConsumePendingThrowRequest());
            }
        }

        [TestCase(8)] [TestCase(9)]
        public void ActualDisplacementsExposeEveryItemAndBodyPartBeforeConfirmation(int handCount)
        {
            using (var r = new Rig())
            {
                var body = r.Player.GetPart<Body>();
                for (int i = 0; i < handCount - 2; i++)
                    Assert.NotNull(body.AddPartByManager("ledger-extra-hands", body.GetBody(), "Hand", name: "extra hand " + (i + 1)));
                var hands = body.GetPartsByType("Hand"); Assert.AreEqual(handCount, hands.Count);
                var blades = new List<Entity>();
                for (int i = 0; i < hands.Count; i++)
                {
                    var blade = r.Carry("Dagger", "slot blade " + (i + 1)); blades.Add(blade);
                    Assert.True(r.Pack.EquipToBodyPart(blade, hands[i]));
                }
                var candidate = r.Carry("Dagger", "many-grip candidate");
                candidate.GetPart<EquippablePart>().UsesSlots = string.Join(",", Enumerable.Repeat("Hand", handCount));
                var expected = InventorySystem.PreviewDisplacements(r.Player, candidate);
                Assert.AreEqual(handCount, expected.Count, "Use an actual supported multi-slot equip plan, not invented popup entries.");
                var carriedBefore = r.Pack.Objects.ToArray();
                r.Open(); Assert.True(r.UI.ReopenItemActionPopupFor(candidate));
                r.ActivatePainted(r.FindHit("PopupRow", ActionIndex(r, "equip_auto")));
                var popup = Get(r.UI, "_displaceConfirm"); Assert.NotNull(popup);
                var actual = (List<InventorySystem.Displacement>)Get(popup, "Displacements");
                Assert.AreEqual(handCount, actual.Count);
                foreach (var displacement in actual.Take(8))
                    Assert.True(HasPaintedDisplacement(r, displacement),
                        "The visible summary must identify each shown consequence: " + displacement.Item.GetDisplayName()
                        + " in " + displacement.BodyPart.GetDisplayName());
                if (handCount > 8)
                {
                    Assert.That(r.Labels().Any(label => label.Content.Contains("1")
                        && label.Content.IndexOf("all replacements", StringComparison.OrdinalIgnoreCase) >= 0), Is.True,
                        "The truncated summary must offer the complete consequence reader.");
                    string details = r.UI.SelectedDecisionDetails();
                    Assert.NotNull(details);
                    foreach (var displacement in actual)
                        Assert.True(details.Split('\n').Any(line => line.IndexOf(displacement.Item.GetDisplayName(), StringComparison.OrdinalIgnoreCase) >= 0
                            && line.IndexOf(displacement.BodyPart.GetDisplayName(), StringComparison.OrdinalIgnoreCase) >= 0),
                            "F1 must expose every real item/slot pair, including the ninth: " + displacement.Item.GetDisplayName()
                            + " in " + displacement.BodyPart.GetDisplayName());
                    Assert.IsNull(r.UI.SelectedDecisionPresentation(out string presented), "A multi-owner consequence list has no single item portrait.");
                    Assert.AreEqual(details, presented);
                }
                for (int i = 0; i < hands.Count; i++) Assert.AreSame(blades[i], hands[i]._Equipped);
                CollectionAssert.AreEqual(carriedBefore, r.Pack.Objects);
                r.ActivatePainted(r.FindHit("DisplaceNo", 0));
                Assert.IsNull(Get(r.UI, "_displaceConfirm"));
                for (int i = 0; i < hands.Count; i++) Assert.AreSame(blades[i], hands[i]._Equipped);
                CollectionAssert.AreEqual(carriedBefore, r.Pack.Objects);
                Assert.False(r.UI.ConsumePendingEverydayTurn()); Assert.IsNull(r.UI.ConsumePendingThrowRequest());
            }
        }

        public sealed class BlockedChoiceProbe : Part
        {
            public override string Name => "BlockedChoiceProbe";
            public string Reason, Label, Hint;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "GetInventoryActions")
                {
                    var rows = e.GetParameter<InventoryActionList>("Actions");
                    rows.AddDisabled("TestBlocked", Label, "cannot-gather", Reason, 'g', 101).Hint = Hint;
                    rows.AddActionWithHint("TestAvailable", "inspect the pan", "InspectPan", "Check the remaining scale.", 'i', 100);
                }
                return true;
            }
        }

        [TestCase(1280, 800, false, false)]
        [TestCase(960, 600, true, false)]
        [TestCase(1920, 1080, true, true)]
        public void BlockedItemPreviewExplainsTheRemedyBeforeSelection(int width, int height, bool longReason, bool longLabel)
        {
            using var r = new Rig(width, height);
            var item = r.Carry("DriedMeat");
            string reason = longReason
                ? "The tray holds two measures of vent scale. Leave the tray packed and make room for one measure."
                : "Make room in your pack.";
            item.AddPart(new BlockedChoiceProbe
            {
                Label = longLabel ? "gather the vent scale from the tray beside the upper steam vent near the river bank" : "gather the scale",
                Hint = longReason ? "Move the material now." : "",
                Reason = reason
            });
            r.Open();
            Assert.True(r.UI.ReopenItemActionPopupFor(item));
            var popup = Get(r.UI, "_itemActionPopup");
            var list = (IList)Get(popup, "Actions");
            int blocked = Enumerable.Range(0, list.Count).Single(i => (string)Get(list[i], "DisabledCode") == "cannot-gather");
            void Highlight(int index)
            {
                Call(r.UI, "SelectLedgerHit", r.FindHit("PopupRow", index));
                Call(r.UI, "Render");
            }
            string[] Texts() => r.Labels().Select(l => l.Content.Replace('\n', ' ')).ToArray();
            Highlight(blocked);
            Assert.AreEqual(1, Texts().Count(t => t.Contains(reason)), string.Join(" / ", Texts()));
            Assert.False(Texts().Any(t => t.Contains("Move the material now.")));
            Assert.IsEmpty((string)Get(r.UI, "_actionStatus"));
            r.ActivatePainted(r.FindHit("PopupRow", blocked));
            Assert.AreSame(popup, Get(r.UI, "_itemActionPopup"));
            Assert.AreEqual(1, Texts().Count(t => t.Contains(reason)));
            Highlight(ActionIndex(r, "InspectPan"));
            Assert.True(Texts().Any(t => t.Contains("Check the remaining scale.")));
            Assert.False(Texts().Any(t => t.Contains(reason)));
            // A letter shortcut can target a different row from the one under the cursor.
            Call(r.UI, "ExecuteItemAction", blocked);
            Assert.AreEqual(blocked, Get(popup, "CursorIndex"));
            Assert.AreEqual(1, Texts().Count(t => t.Contains(reason)));
            Assert.False(r.UI.ConsumePendingEverydayTurn());
            Assert.True(r.Pack.Contains(item));
        }

        static bool GearModalHas(Rig r, string text)
        {
            var modal = (Rect)Get(r.UI, "_ledgerModalBounds");
            return r.Labels().Any(label => modal.Contains(r.BoundsOf(label).center)
                && label.Content.Contains(text));
        }

        static void OpenGearReplacement(Rig r, Entity candidate, BodyPart hand, string path)
        {
            if (path == "slot")
            {
                var slots = (List<InventoryScreenData.EquipmentSlot>)Get(r.UI, "_equipSlots");
                var slot = slots.Single(s => s.EquippedItem == hand._Equipped);
                Call(r.UI, "OpenEquipPopup", slot);
                var popup = Get(r.UI, "_equipPopup");
                var items = (List<Entity>)Get(popup, "Items");
                int index = items.IndexOf(candidate);
                Assert.That(index, Is.GreaterThanOrEqualTo(0));
                r.ActivatePainted(r.FindHit("PopupRow", index + 1));
            }
            else if (path == "manual") OpenManualDisplacement(r, candidate, hand);
            else
            {
                Assert.True(r.UI.ReopenItemActionPopupFor(candidate));
                r.ActivatePainted(r.FindHit("PopupRow", ActionIndex(r, "equip_auto")));
            }
            Assert.NotNull(Get(r.UI, "_displaceConfirm"));
        }

        [TestCase("slot")]
        [TestCase("manual")]
        [TestCase("auto")]
        public void GearTiming_ChangedOccupantRequiresFreshConsent(string path)
        {
            using var r = new Rig();
            var hands = r.Player.GetPart<Body>().GetEquippableSlots("Hand");
            var old = r.Carry("Dagger", "old gear");
            var other = r.Carry("Buckler", "other hand");
            var now = r.Carry("Dagger", "new gear");
            var candidate = r.Carry("Greatsword");
            Assert.True(r.Pack.EquipToBodyPart(old, hands[0]));
            Assert.True(r.Pack.EquipToBodyPart(other, hands[1]));
            r.Open();
            OpenGearReplacement(r, candidate, hands[0], path);
            string hand = hands[0].GetDisplayName() + ": ";
            Assert.True(GearModalHas(r, hand + "old gear"));

            Assert.True(r.Pack.UnequipFromBodyPart(hands[0]));
            Assert.True(r.Pack.EquipToBodyPart(now, hands[0]));
            r.ActivatePainted(r.FindHit("DisplaceYes", 0));
            Assert.AreSame(now, hands[0]._Equipped, "The new occupant was never approved.");
            Assert.AreSame(other, hands[1]._Equipped);
            Assert.True(r.Pack.Contains(candidate));
            Assert.False(r.UI.ConsumePendingEverydayTurn());
            Assert.True(GearModalHas(r, "EQUIPMENT CHANGED"));
            Assert.False((bool)Get(Get(r.UI, "_displaceConfirm"), "CursorOnYes"));
            Assert.True(GearModalHas(r, hand + "new gear"));
            Assert.False(GearModalHas(r, hand + "old gear"));
            StringAssert.Contains(hand + "new gear", r.UI.SelectedDecisionDetails());
            Assert.True(GearModalHas(r, "No turn"));
            r.ActivatePainted(r.FindHit("DisplaceYes", 0));
            Assert.True(hands.All(h => h._Equipped == candidate));
            Assert.True(r.Pack.Contains(now) && r.Pack.Contains(other) && r.Pack.Contains(old));
            Assert.IsNull(Get(r.UI, "_displaceConfirm"));
            Assert.IsNull(Get(r.UI, "_itemActionPopup"));
            Assert.IsNull(Get(r.UI, "_equipPopup"));
            Assert.False(r.UI.ConsumePendingEverydayTurn());
        }

        [TestCase(1280, 800)]
        [TestCase(960, 540)]
        public void GearTiming_EquipmentAndPackExplainOrdinaryChanges(int width, int height)
        {
            using var r = new Rig(width, height);
            var hands = r.Player.GetPart<Body>().GetEquippableSlots("Hand");
            var old = r.Carry("Dagger");
            var candidate = r.Carry("Buckler");
            Assert.True(r.Pack.EquipToBodyPart(old, hands[0]));
            r.Open();
            var slots = (List<InventoryScreenData.EquipmentSlot>)Get(r.UI, "_equipSlots");
            int index = slots.FindIndex(s => s.EquippedItem == old);
            typeof(InventoryUI).GetField("_equipCursorIndex", Members).SetValue(r.UI, index);
            Call(r.UI, "Render");
            Assert.True(r.Labels().Any(l => l.Content.Contains("unequip") && l.Content.Contains("No turn")));
            Call(r.UI, "OpenEquipPopup", slots[index]);
            Assert.True(GearModalHas(r, "No turn"));
            r.ActivatePainted(r.FindHit("Cancel", 0));
            var rows = (List<(string heading, Entity item, bool fits)>)Get(r.UI, "_equipmentGear");
            r.ActivatePainted(r.FindHit("EquipmentGear", rows.FindIndex(row => row.item == candidate)));
            Assert.True(GearModalHas(r, "No turn"));
            StringAssert.Contains("No turn", r.UI.SelectedDecisionDetails());
            r.ActivatePainted(r.FindHit("PopupRow", ActionIndex(r, "equip_manual")));
            Assert.True(GearModalHas(r, "No turn"));
            r.UI.Close(); r.Open(); r.Tab(1);
            Assert.True(r.UI.ReopenItemActionPopupFor(candidate));
            Assert.True(GearModalHas(r, "Equip (auto) - No turn"));
            Assert.True(GearModalHas(r, "Equip (manual) - No turn"));
            r.UI.Close(); r.Open(); r.Tab(1);
            Assert.True(r.UI.ReopenItemActionPopupFor(old));
            Assert.True(GearModalHas(r, "Unequip - No turn"));
            Assert.AreSame(old, hands[0]._Equipped);
            Assert.True(r.Pack.Contains(candidate));
            Assert.False(r.UI.ConsumePendingEverydayTurn());
        }

        [Test]
        public void GearTiming_EmptySlotHasNoUnequipCommand()
        {
            using var r = new Rig();
            r.Open();
            Assert.False(r.Labels().Any(l => l.Content.Contains("E: unequip")));
            Call(r.UI, "OpenLedgerCommands");
            Assert.False(GearModalHas(r, "Unequip"));
        }

        sealed class OccupantChange : Part
        {
            public BodyPart Changed;
            public Entity Incoming;
            public string Event;
            public int Changes;
            public override string Name => nameof(OccupantChange);
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != Event || Changes != 0) return true;
                ++Changes;
                var pack = ParentEntity.GetPart<InventoryPart>();
                Assert.True(pack.UnequipFromBodyPart(Changed));
                Assert.True(pack.EquipToBodyPart(Incoming, Changed));
                return true;
            }
        }

        [TestCase("BeforeEquip")]
        [TestCase("BeforeUnequip")]
        [TestCase("AfterUnequip")]
        public void GearTiming_ChangingTheSecondSlotDuringTheSwapDoesNotApproveItsNewOccupant(string when)
        {
            using var r = new Rig();
            var hands = r.Player.GetPart<Body>().GetEquippableSlots("Hand");
            var first = r.Carry("Dagger", "first");
            var second = r.Carry("Dagger", "second");
            var incoming = r.Carry("Dagger", "unexpected");
            var candidate = r.Carry("Greatsword");
            Assert.True(r.Pack.EquipToBodyPart(first, hands[0]));
            Assert.True(r.Pack.EquipToBodyPart(second, hands[1]));
            r.Open();
            OpenGearReplacement(r, candidate, hands[0], "manual");
            var probe = new OccupantChange { Event = when, Changed = hands[1], Incoming = incoming };
            r.Player.AddPart(probe);
            r.ActivatePainted(r.FindHit("DisplaceYes", 0));
            Assert.That(probe.Changes, Is.EqualTo(1));
            Assert.AreSame(incoming, hands[1]._Equipped);
            Assert.AreSame(first, hands[0]._Equipped);
            Assert.True(r.Pack.Contains(candidate) && r.Pack.Contains(second));
            Assert.True(GearModalHas(r, "unexpected"));
            Assert.False(r.UI.ConsumePendingEverydayTurn());
        }

        [Test]
        public void GearTiming_PreparingOneUnitFromAStackKeepsTheApprovedReplacement()
        {
            using var r = new Rig();
            var hand = r.Player.GetPart<Body>().GetEquippableSlots("Hand")[0];
            var old = r.Carry("Buckler");
            var stack = r.Carry("Dagger");
            stack.GetPart<StackerPart>().MaxStack = 3;
            stack.GetPart<StackerPart>().StackCount = 2;
            Assert.True(r.Pack.EquipToBodyPart(old, hand));
            r.Open();
            OpenGearReplacement(r, stack, hand, "manual");
            r.ActivatePainted(r.FindHit("DisplaceYes", 0));
            Assert.AreNotSame(stack, hand._Equipped);
            Assert.AreEqual("Dagger", hand._Equipped?.BlueprintName);
            Assert.AreEqual(1, stack.GetPart<StackerPart>().StackCount);
            Assert.True(r.Pack.Contains(old) && r.Pack.Contains(stack));
            Assert.False(r.UI.ConsumePendingEverydayTurn());
        }

        [Test]
        public void GearTiming_LegacySlotCanStillEquipWithoutAnAnatomy()
        {
            using var r = new Rig();
            r.Player.RemovePart(r.Player.GetPart<Body>());
            var item = r.Carry("Cloak");
            r.Open(); r.Tab(1);
            Assert.True(r.UI.ReopenItemActionPopupFor(item));
            r.ActivatePainted(r.FindHit("PopupRow", ActionIndex(r, "equip_auto")));
            Assert.True(InventorySystem.IsEquipped(r.Player, item));
            Assert.False(r.UI.ConsumePendingEverydayTurn());
        }

        [Test]
        public void GearTiming_AllCarriedEquippablesQuoteTheirOrdinaryPackCommands()
        {
            using var r = new Rig();
            int count = 0;
            foreach (var bp in r.Factory.Blueprints.Values.Where(b => b.Parts.ContainsKey("Equippable")
                && b.Parts.ContainsKey("Physics")).ToArray())
            {
                var item = r.Factory.CreateEntity(bp.Name);
                if (!item.GetPart<PhysicsPart>().Takeable) continue;
                Assert.True(r.Pack.AddObject(item), bp.Name);
                r.Open(); r.Tab(1);
                Assert.True(r.UI.ReopenItemActionPopupFor(item), bp.Name);
                var actions = (IList)Get(Get(r.UI, "_itemActionPopup"), "Actions");
                foreach (string command in new[] { "equip_auto", "equip_manual" })
                    StringAssert.Contains("No turn", (string)Get(actions[ActionIndex(r, command)], "Label"), bp.Name);
                Assert.False(r.UI.ConsumePendingEverydayTurn(), bp.Name);
                r.UI.Close();
                r.Pack.RemoveObject(item);
                count++;
            }
            TestContext.WriteLine("Carried equippable templates checked: " + count);
            Assert.That(count, Is.GreaterThan(20));
        }

        static int ActionIndex(Rig r, string command)
        {
            var actions = (IList)Get(Get(r.UI, "_itemActionPopup"), "Actions");
            for (int i = 0; i < actions.Count; i++) if ((string)Get(actions[i], "Command") == command) return i;
            Assert.Fail("Expected actual inventory action: " + command); return -1;
        }
        static void OpenManualDisplacement(Rig r, Entity candidate, BodyPart hand)
        {
            Assert.True(r.UI.ReopenItemActionPopupFor(candidate));
            r.ActivatePainted(r.FindHit("PopupRow", ActionIndex(r, "equip_manual")));
            var popup = Get(r.UI, "_itemActionPopup"); Assert.True((bool)Get(popup, "InBodyPartPicker"));
            var parts = (List<BodyPart>)Get(popup, "BodyParts"); int index = parts.IndexOf(hand); Assert.GreaterOrEqual(index, 0);
            r.ActivatePainted(r.FindHit("PopupRow", index));
        }
        static bool HasPaintedDisplacement(Rig r, InventorySystem.Displacement displacement)
        {
            // Read only the actual modal region, excluding the background equipment
            // rail. Accept one line or two aligned columns, but reject clipped text.
            var labels = r.Labels().Where(label =>
            {
                Rect rect = r.BoundsOf(label);
                return rect.xMin >= 250 && rect.xMax <= 1030 && rect.yMin >= 142 && rect.yMax <= 698
                    && label.Content.Split('\n').All(line => line.Length * label.GlyphHeight * .5f <= rect.width + .1f);
            }).ToList();
            foreach (var name in labels)
                if (name.Content.IndexOf(displacement.Item.GetDisplayName(), StringComparison.OrdinalIgnoreCase) >= 0)
                    foreach (var slot in labels)
                        if (Mathf.Abs(r.BoundsOf(name).yMin - r.BoundsOf(slot).yMin) < 3f
                            && slot.Content.IndexOf(displacement.BodyPart.GetDisplayName(), StringComparison.OrdinalIgnoreCase) >= 0)
                            return true;
            return false;
        }

        [Test]
        public void PaintedLoadoutSaveUsesModalNameAndOnlyCreatesPreparedSnapshot()
        {
            using (var r = new Rig())
            {
                var blade = r.Carry("Dagger");
                Assert.True(InventorySystem.Equip(r.Player, blade));
                r.Open(); r.Tab(5);
                Assert.True(r.Labels().Any(label => label.Content == "SAVED LOADOUTS"));
                r.ActivatePainted(r.FindHit("LoadoutAction", 0));
                Assert.True((bool)Get(r.UI, "_loadoutNameEditing"));
                Assert.False(r.Hits().Any(hit => Kind(hit) == "Tab" || Kind(hit) == "LoadoutRow"));
                typeof(InventoryUI).GetField("_loadoutName", Members).SetValue(r.UI, "cave kit");
                r.ActivatePainted(r.FindHit("LoadoutAction", 6));
                var saved = PlayerLoadoutService.GetState(r.Player).Saved.Single();
                Assert.AreEqual("cave kit", saved.Name);
                Assert.AreEqual(saved.ID, PlayerLoadoutService.GetPrepared(r.Player, 0).ID);
                Assert.True(InventorySystem.IsEquipped(r.Player, blade));
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.True(r.UI.IsOpen);
            }
        }

        [Test]
        public void ControllerCanReachLoadoutsAndSaveWithSuggestedName()
        {
            using (var input = new NativeNavigationScope())
            using (var r = new Rig())
            {
                r.Open(); r.Tab(4);
                input.Button(GamepadButton.North); r.UI.HandleInput();
                Assert.AreEqual(5, Get(r.UI, "_panel"));
                input.Keys(); r.UI.HandleInput();
                input.Button(GamepadButton.South); r.UI.HandleInput();
                Assert.True((bool)Get(r.UI, "_ledgerCommandsOpen"));
                input.Keys(); r.UI.HandleInput();
                input.Button(GamepadButton.South); r.UI.HandleInput();
                Assert.True((bool)Get(r.UI, "_loadoutNameEditing"));
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                input.Keys(); r.UI.HandleInput();
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.True((bool)Get(r.UI, "_loadoutNameEditing"));
                input.Button(GamepadButton.South); r.UI.HandleInput();
                Assert.AreEqual("Loadout 1", PlayerLoadoutService.GetState(r.Player).Saved.Single().Name);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        static string LoadoutCommandRow(Rig r, int slot)
        {
            var bounds = Bounds(r.FindHit("PopupRow", slot + 1));
            return r.Labels().Single(t => bounds.Contains(r.BoundsOf(t).center)
                && r.BoundsOf(t).x >= bounds.x && r.BoundsOf(t).x < bounds.x + 25).Content;
        }

        [TestCase(0)] [TestCase(1)]
        public void PreparedChoice_ShowsEachNameAndCostEvenWithTheOtherOutfitSelected(int paid)
        {
            using (var r = new Rig())
            {
                var cap = r.Carry("LeatherCap");
                var boots = r.Carry("LeatherBoots");
                Assert.True(InventorySystem.Equip(r.Player, cap));
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Market", out _, out string reason), reason);
                Assert.True(InventorySystem.Equip(r.Player, boots));
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Marsh", out _, out reason), reason);
                if (paid == 1) Assert.True(InventorySystem.UnequipItem(r.Player, boots));
                r.Open(); r.Tab(5);
                r.ActivatePainted(r.FindHit("LoadoutRow", 1 - paid));
                Call(r.UI, "OpenLedgerCommands");
                var change = LoadoutCommandRow(r, paid);
                var worn = LoadoutCommandRow(r, 1 - paid);
                StringAssert.Contains(paid == 0 ? "Market" : "Marsh", change);
                StringAssert.Contains("1 turn", change);
                StringAssert.Contains(paid == 0 ? "Marsh" : "Market", worn);
                StringAssert.Contains("already equipped", worn.ToLowerInvariant());
                StringAssert.DoesNotContain("1 turn", worn);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                r.ActivatePainted(r.FindHit("PopupRow", 2 - paid));
                Assert.True(r.UI.IsOpen);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Call(r.UI, "OpenLedgerCommands");
                r.ActivatePainted(r.FindHit("PopupRow", 1 + paid));
                Assert.False(r.UI.IsOpen);
                Assert.True(r.UI.ConsumePendingEverydayTurn());
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.AreEqual(paid == 1, InventorySystem.IsEquipped(r.Player, boots));
                Assert.True(InventorySystem.IsEquipped(r.Player, cap));
            }
        }

        [Test]
        public void PreparedChoice_EmptySlotsNeverPromiseAnActionOrCreateARecord()
        {
            using (var r = new Rig())
            {
                r.Open(); r.Tab(5);
                Call(r.UI, "OpenLedgerCommands");
                for (int i = 0; i < 2; ++i)
                {
                    var text = LoadoutCommandRow(r, i);
                    StringAssert.Contains(i == 0 ? "A" : "B", text);
                    StringAssert.Contains("not prepared", text.ToLowerInvariant());
                    StringAssert.DoesNotContain("1 turn", text);
                }
                r.ActivatePainted(r.FindHit("PopupRow", 1));
                Assert.True(r.UI.IsOpen);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.IsNull(PlayerLoadoutService.GetPrepared(r.Player, 0));
            }
        }

        [TestCase("LeatherArmor")] [TestCase("LeatherCap")] [TestCase("Cloak")]
        [TestCase("LeatherBoots")] [TestCase("QuarryToothTrinket")] [TestCase("RainwardBeadTrinket")]
        public void PreparedChoice_MissingOriginalExplainedBeforeConfirmEvenWhenACopyIsCarried(string blueprint)
        {
            using (var r = new Rig())
            {
                var original = r.Carry(blueprint, "camp kit");
                Assert.True(InventorySystem.Equip(r.Player, original));
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Camp", out _, out string reason), reason);
                Assert.True(InventorySystem.UnequipItem(r.Player, original));
                Assert.True(InventorySystem.Drop(r.Player, original, r.UI.CurrentZone));
                var copy = r.Carry(blueprint, "camp kit");
                r.Open(); r.Tab(5);
                Call(r.UI, "OpenLedgerCommands");
                Call(r.UI, "MoveLedgerSelection", 1);
                Call(r.UI, "Render");
                var row = LoadoutCommandRow(r, 0);
                StringAssert.Contains("unavailable", row.ToLowerInvariant());
                StringAssert.DoesNotContain("1 turn", row);
                StringAssert.Contains("Missing item: camp kit", (string)Get(r.Rows("_ledgerCommands")[1], "Hint"));
                Assert.True(r.Labels().Any(t => t.Content.Contains("Carry the original item")));
                r.ActivatePainted(r.FindHit("PopupRow", 1));
                Assert.True(r.UI.IsOpen);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.False(InventorySystem.IsEquipped(r.Player, copy));
            }
        }

        [TestCase(true)] [TestCase(false)]
        public void PreparedChoice_AFreeOptionCannotBecomeAPaidSwitchBehindThePopup(bool commands)
        {
            using (var r = new Rig())
            {
                var cap = r.Carry("LeatherCap");
                Assert.True(InventorySystem.Equip(r.Player, cap));
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Town", out _, out string reason), reason);
                r.Open(); r.Tab(5);
                if (commands) Call(r.UI, "OpenLedgerCommands");
                Assert.True(InventorySystem.UnequipItem(r.Player, cap));
                r.ActivatePainted(r.FindHit(commands ? "PopupRow" : "LoadoutAction", 1));
                Assert.True(r.UI.IsOpen);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.False(InventorySystem.IsEquipped(r.Player, cap));
                Assert.IsNotEmpty((string)Get(r.UI, "_actionStatus"));
                r.ActivatePainted(r.FindHit("LoadoutAction", 1));
                Assert.True(InventorySystem.IsEquipped(r.Player, cap));
                Assert.True(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [Test]
        public void PreparedChoice_ChangedSlotCannotSelectADifferentOutfitWithTheSameNameAndCost()
        {
            using (var r = new Rig())
            {
                var cap = r.Carry("LeatherCap");
                var boots = r.Carry("LeatherBoots");
                Assert.True(InventorySystem.Equip(r.Player, cap));
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Work", out var first, out string reason), reason);
                Assert.True(InventorySystem.Equip(r.Player, boots));
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Work", out var second, out reason), reason);
                Assert.True(InventorySystem.UnequipItem(r.Player, cap));
                Assert.True(InventorySystem.UnequipItem(r.Player, boots));
                r.Open(); r.Tab(5);
                Call(r.UI, "OpenLedgerCommands");
                var state = PlayerLoadoutService.GetState(r.Player);
                state.PreparedA = second.ID;
                state.PreparedB = first.ID;
                Call(r.UI, "Render");
                r.ActivatePainted(r.FindHit("PopupRow", 1));
                Assert.True(r.UI.IsOpen);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.IsEmpty(r.Pack.GetAllEquipped());
            }
        }

        [TestCase(true)] [TestCase(false)]
        public void PreparedChoice_AnUnavailableSlotCannotBecomePaidUntilThePlayerSeesIt(bool originallyEmpty)
        {
            using (var r = new Rig())
            {
                var cap = r.Carry("LeatherCap");
                Assert.True(InventorySystem.Equip(r.Player, cap));
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Town", out var town, out string reason), reason);
                Assert.True(InventorySystem.UnequipItem(r.Player, cap));
                var state = PlayerLoadoutService.GetState(r.Player);
                if (originallyEmpty) state.PreparedA = "";
                else cap.GetPart<StackerPart>().StackCount = 2;
                r.Open(); r.Tab(5);
                Call(r.UI, "OpenLedgerCommands");
                state.PreparedA = town.ID;
                cap.GetPart<StackerPart>().StackCount = 1;
                r.ActivatePainted(r.FindHit("PopupRow", 1));
                Assert.True(r.UI.IsOpen);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.False(InventorySystem.IsEquipped(r.Player, cap));
            }
        }

        [TestCase(0, Key.Digit1, KeyCode.Alpha1)]
        [TestCase(1, Key.Digit2, KeyCode.Alpha2)]
        public void PreparedChoice_KeyboardUsesTheDisplayedCostAndConsumesTheClosingKeyOnce(int slot, Key key, KeyCode closing)
        {
            using (var input = new NativeNavigationScope())
            using (var r = new Rig())
            {
                var cap = r.Carry("LeatherCap");
                if (slot == 1) Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Light", out _, out _));
                Assert.True(InventorySystem.Equip(r.Player, cap));
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Town", out _, out _));
                r.Open(); r.Tab(5);
                input.Keys(key); r.UI.HandleInput();
                Assert.True(r.UI.IsOpen);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.AreEqual(KeyCode.None, r.UI.ConsumeClosingActivationKey());
                input.Keys(); r.UI.HandleInput();
                Assert.True(InventorySystem.UnequipItem(r.Player, cap));
                input.Keys(key); r.UI.HandleInput();
                Assert.True(r.UI.IsOpen);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.False(InventorySystem.IsEquipped(r.Player, cap));
                input.Keys(); r.UI.HandleInput();
                input.Keys(key); r.UI.HandleInput();
                Assert.False(r.UI.IsOpen);
                Assert.True(InventorySystem.IsEquipped(r.Player, cap));
                Assert.True(r.UI.ConsumePendingEverydayTurn());
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.AreEqual(closing, r.UI.ConsumeClosingActivationKey());
                Assert.AreEqual(KeyCode.None, r.UI.ConsumeClosingActivationKey());
            }
        }

        [Test]
        public void PreparedChoice_FullLengthNameKeepsTimeVisibleAndEmptyOutfitWarnsAboutRemoval()
        {
            using (var r = new Rig())
            {
                string name = new string('w', 40);
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, name, out _, out string reason), reason);
                Assert.True(InventorySystem.Equip(r.Player, r.Carry("LeatherCap")));
                r.Open(); r.Tab(5);
                Call(r.UI, "OpenLedgerCommands");
                var label = LoadoutCommandRow(r, 0);
                StringAssert.Contains("1 turn", label);
                StringAssert.Contains("wwwww", label);
                StringAssert.Contains("all", (string)Get(r.Rows("_ledgerCommands")[1], "Hint"));
                r.ActivatePainted(r.FindHit("PopupRow", 1));
                Assert.True(r.UI.ConsumePendingEverydayTurn());
                Assert.IsEmpty(r.Pack.GetAllEquipped());
            }
        }

        [Test]
        public void PreparedChoice_EveryAuthoredSkillGrantSurvivesPreviewAndLeavesWithItsOutfit()
        {
            string[] items;
            using (var catalog = new Rig())
                items = catalog.Factory.Blueprints.Where(pair => pair.Value.Parts.TryGetValue("Equippable", out var part)
                    && part.TryGetValue("EquipSkillBonuses", out var value) && !string.IsNullOrEmpty(value))
                    .Select(pair => pair.Key).ToArray();
            CollectionAssert.Contains(items, "RainwardBeadTrinket");
            foreach (string blueprint in items)
            using (var r = new Rig())
            {
                var item = r.Carry(blueprint);
                var skills = r.Player.GetPart<CavesOfOoo.Skills.SkillsPart>();
                var granted = CavesOfOoo.Skills.SkillModifiers.Parse(item.GetPart<EquippablePart>().EquipSkillBonuses);
                Assert.IsNotEmpty(granted, blueprint);
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Light", out _, out string reason), reason);
                Assert.True(InventorySystem.Equip(r.Player, item), blueprint);
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Travel", out _, out reason), reason);
                r.Open(); r.Tab(5);
                Call(r.UI, "OpenLedgerCommands");
                foreach (var rank in granted) Assert.AreEqual(rank.Amount, skills.GetRank(rank.StatName), blueprint);
                r.ActivatePainted(r.FindHit("PopupRow", 1));
                Assert.True(r.UI.ConsumePendingEverydayTurn(), blueprint);
                foreach (var rank in granted) Assert.AreEqual(0, skills.GetRank(rank.StatName), blueprint);
                r.Open(); r.Tab(5);
                Call(r.UI, "OpenLedgerCommands");
                r.ActivatePainted(r.FindHit("PopupRow", 2));
                Assert.True(r.UI.ConsumePendingEverydayTurn(), blueprint);
                Assert.True(InventorySystem.IsEquipped(r.Player, item), blueprint);
                foreach (var rank in granted) Assert.AreEqual(rank.Amount, skills.GetRank(rank.StatName), blueprint);
            }
        }

        [Test]
        public void LoadoutApplyPaysOnePendingTurnOnlyWhenEquipmentChanges()
        {
            using (var r = new Rig())
            {
                var blade = r.Carry("Dagger");
                Assert.True(InventorySystem.Equip(r.Player, blade));
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "armed", out _, out string reason), reason);
                r.Open(); r.Tab(5);
                r.ActivatePainted(r.FindHit("LoadoutAction", 1));
                Assert.True(r.UI.IsOpen);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.True(InventorySystem.UnequipItem(r.Player, blade));
                Call(r.UI, "Rebuild"); Call(r.UI, "Render");
                r.ActivatePainted(r.FindHit("LoadoutAction", 1));
                Assert.True(InventorySystem.IsEquipped(r.Player, blade));
                Assert.False(r.UI.IsOpen);
                Assert.True(r.UI.ConsumePendingEverydayTurn());
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [TestCase("Dagger")]
        [TestCase("Greatsword")]
        [TestCase("Buckler")]
        [TestCase("LeatherCap")]
        [TestCase("LeatherArmor")]
        [TestCase("Cloak")]
        [TestCase("LeatherBoots")]
        [TestCase("QuarryToothTrinket")]
        public void MissingLoadoutItemShowsFailureWithoutTurnOrPartialEquip(string blueprint)
        {
            using (var r = new Rig())
            {
                var equipment = r.Carry(blueprint);
                Assert.True(InventorySystem.Equip(r.Player, equipment));
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "armed", out _, out string reason), reason);
                Assert.True(InventorySystem.UnequipItem(r.Player, equipment));
                Assert.True(r.Pack.RemoveObject(equipment));
                r.Open(); r.Tab(5);
                var description = (string)Call(r.UI, "DescribeSelectedLoadout");
                StringAssert.Contains("MISSING: " + equipment.GetDisplayName(), description);
                StringAssert.Contains("Your current equipment stays in place.", description);
                r.ActivatePainted(r.FindHit("LoadoutAction", 1));
                Assert.True(r.UI.IsOpen);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.IsEmpty(r.Pack.GetAllEquipped());
                Assert.IsNotEmpty((string)Get(r.UI, "_actionStatus"));
            }
        }

        [Test]
        public void PreparedCardNamesItsMissingTwoHandedGearWhileAnotherLoadoutIsSelected()
        {
            using (var r = new Rig())
            {
                var sword = r.Carry("Greatsword", "saved two-handed sword");
                Assert.True(InventorySystem.Equip(r.Player, sword));
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Workshop", out _, out string reason), reason);
                Assert.True(InventorySystem.UnequipItem(r.Player, sword));
                var dagger = r.Carry("Dagger");
                Assert.True(InventorySystem.Equip(r.Player, dagger));
                Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "Travel", out _, out reason), reason);
                Assert.True(InventorySystem.Drop(r.Player, sword, r.UI.CurrentZone));
                var replacement = r.Carry("Greatsword", "spare sword");

                r.Open(); r.Tab(5);
                r.ActivatePainted(r.FindHit("LoadoutRow", 1));
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.AreEqual("Travel", ((SavedEquipmentLoadout)Call(r.UI, "SelectedLoadout")).Name);
                var a = string.Join("\n", r.Labels().Where(label =>
                {
                    var bounds = r.BoundsOf(label);
                    return bounds.x >= 438 && bounds.x < 854 && bounds.y >= 132 && bounds.y < 250;
                }).Select(label => label.Content));
                StringAssert.Contains("Missing item: saved two-handed sword", a);
                StringAssert.DoesNotContain("one turn", a);

                r.ActivatePainted(r.FindHit("LoadoutAction", 1));
                Assert.True(r.UI.IsOpen);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.True(InventorySystem.IsEquipped(r.Player, dagger));
                Assert.True(r.Pack.Contains(replacement));
                Assert.AreSame(r.UI.CurrentZone.GetCell(10, 10), r.UI.CurrentZone.GetEntityCell(sword));
            }
        }

        [Test]
        public void OutfitterWorldActionOpensPanelButMovingAwayRevokesPreparation()
        {
            using (var r = new Rig())
            {
                for (int i = 0; i < 3; i++)
                    Assert.True(PlayerLoadoutService.SaveCurrent(r.Player, "set " + i, out _, out string reason), reason);
                var keeper = r.Factory.CreateEntity("Armorer");
                Assert.NotNull(keeper.GetPart<LoadoutKeeperPart>());
                Assert.True(r.UI.CurrentZone.AddEntity(keeper, 11, 10));
                Assert.True(LoadoutKeeperPart.CanServe(r.Player, keeper, out string refusal), refusal);
                var handler = r.UI.gameObject.AddComponent<InputHandler>();
                handler.PlayerEntity = r.Player; handler.CurrentZone = r.UI.CurrentZone; handler.InventoryUI = r.UI;
                var action = WorldInteractionSystem.GatherActions(keeper, r.Player)
                    .Single(row => row.Command == LoadoutKeeperPart.Command);
                Call(handler, "ExecuteWorldActionSelection", action, keeper, r.UI.CurrentZone.GetEntityCell(keeper), false);
                Assert.True(r.UI.IsOpen); Assert.AreEqual(5, Get(r.UI, "_panel"));
                Assert.AreSame(keeper, Get(r.UI, "_loadoutKeeper"));
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.AreSame(keeper, Get(r.UI, "_loadoutKeeper"));
                Call(r.UI, "SelectLoadout", 2);
                string before = PlayerLoadoutService.GetPrepared(r.Player, 0).ID;
                r.UI.CurrentZone.RemoveEntity(keeper);
                Assert.True(r.UI.CurrentZone.AddEntity(keeper, 15, 10));
                Call(r.UI, "Render");
                r.ActivatePainted(r.FindHit("LoadoutAction", 3));
                Assert.AreEqual(before, PlayerLoadoutService.GetPrepared(r.Player, 0).ID);
                Assert.IsNotEmpty((string)Get(r.UI, "_actionStatus"));
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        static object Get(object owner, string name)
        { var field = owner.GetType().GetField(name, Members); Assert.NotNull(field, name); return field.GetValue(owner); }
        static object Call(object owner, string name, params object[] args) => CallArgs(owner, name, args);
        static object CallArgs(object owner, string name, object[] args)
        { var method = owner.GetType().GetMethod(name, Members); Assert.NotNull(method, name); return method.Invoke(owner, args); }
        static string Kind(object hit) => Get(hit, "Kind").ToString();
        static int Index(object hit) => (int)Get(hit, "Index");
        static Rect Bounds(object hit) => (Rect)Get(hit, "Bounds");

        sealed class NativeNavigationScope : IDisposable
        {
            const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            readonly InputTestFixture input = new InputTestFixture();
            readonly List<(FieldInfo field, object value)> fields = new List<(FieldInfo, object)>();
            readonly List<(Array target, Array copy)> arrays = new List<(Array, Array)>();
            readonly List<(HashSet<KeyCode> target, KeyCode[] copy)> sets = new List<(HashSet<KeyCode>, KeyCode[])>();
            readonly List<MessageLog.Entry> messages = MessageLog.GetAllEntries();
            readonly List<string> announcements = MessageLog.GetPendingAnnouncementsSnapshot();
            readonly int flash = MessageLog.FlashStamp, serial = MessageLog.NextSerialValue;
            readonly long revision = MessageLog.Revision, generation = MessageLog.HistoryGeneration;
            readonly Action<string> onMessage = MessageLog.OnMessage;
            readonly Func<int> tickProvider = MessageLog.TickProvider;
            readonly object origins = typeof(MessageLog).GetField("AnnouncementOrigins", Statics).GetValue(null);
            readonly Array oldOrigins;
            readonly Keyboard keyboard;
            readonly Gamepad pad;
            readonly Mouse mouse;
            bool ready;

            public NativeNavigationScope()
            {
                oldOrigins = (Array)origins.GetType().GetMethod("ToArray").Invoke(origins, null);
                foreach (var field in typeof(NativeGamepadInput).GetFields(Statics))
                {
                    if (field.IsLiteral) continue;
                    object value = field.GetValue(null);
                    if (!field.IsInitOnly) fields.Add((field, value));
                    if (value is Array array) arrays.Add((array, (Array)array.Clone()));
                    if (value is HashSet<KeyCode> set) sets.Add((set, set.ToArray()));
                }
                try
                {
                    // Ambient queued readers deliberately suppress backdrop inspection.
                    // Isolate them here; restore their exact provenance after Rig disposal.
                    MessageLog.OnMessage = null; MessageLog.Clear();
                    input.Setup(); ready = true;
                    keyboard = InputSystem.AddDevice<Keyboard>(); keyboard.MakeCurrent();
                    pad = InputSystem.AddDevice<Gamepad>(); pad.MakeCurrent();
                    mouse = InputSystem.AddDevice<Mouse>(); mouse.MakeCurrent();
                    State(new KeyboardState(), new GamepadState());
                    NativeGamepadInput.SetContext(GamepadInputContext.Menu);
                    State(new KeyboardState(), new GamepadState());
                }
                catch { Dispose(); throw; }
            }
            void State(KeyboardState keys, GamepadState buttons)
            {
                InputSystem.QueueStateEvent(keyboard, keys); InputSystem.QueueStateEvent(pad, buttons);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(-1280, -800) });
                InputSystem.Update(); InputHelper.GetKey(KeyCode.None);
            }
            public void Keys(params Key[] keys) => State(new KeyboardState(keys), new GamepadState());
            public void Button(GamepadButton button) => State(new KeyboardState(), new GamepadState().WithButton(button));
            public void Dispose()
            {
                try { if (ready) { ready = false; input.TearDown(); } }
                finally
                {
                    foreach (var entry in fields) entry.field.SetValue(null, entry.value);
                    foreach (var entry in arrays) Array.Copy(entry.copy, entry.target, entry.copy.Length);
                    foreach (var entry in sets) { entry.target.Clear(); entry.target.UnionWith(entry.copy); }
                    MessageLog.Restore(messages, announcements, flash, serial);
                    origins.GetType().GetMethod("Clear").Invoke(origins, null);
                    foreach (object origin in oldOrigins) origins.GetType().GetMethod("Enqueue").Invoke(origins, new[] { origin });
                    typeof(MessageLog).GetProperty("Revision", Statics).SetValue(null, revision);
                    typeof(MessageLog).GetProperty("HistoryGeneration", Statics).SetValue(null, generation);
                    MessageLog.OnMessage = onMessage; MessageLog.TickProvider = tickProvider;
                }
            }
        }

        sealed class NativeMouseScope : IDisposable
        {
            readonly InputTestFixture input = new InputTestFixture();
            public readonly Mouse Mouse;
            public NativeMouseScope()
            {
                input.Setup();
                try { Mouse = InputSystem.AddDevice<Mouse>(); Mouse.MakeCurrent(); }
                catch { input.TearDown(); throw; }
            }
            public void State(Vector2 position, bool pressed = false, float wheel = 0)
            {
                var state = new MouseState { position = position, scroll = new Vector2(0, wheel) };
                if (pressed) state = state.WithButton(MouseButton.Left);
                InputSystem.QueueStateEvent(Mouse, state); InputSystem.Update();
            }
            public void Dispose() => input.TearDown();
        }

        sealed class Rig : IDisposable
        {
            readonly HotbarSaveFixture saved;
            readonly int oldEquipmentVersion = EquipmentChangeBus.GlobalVersion;
            readonly GameObject root;
            readonly RenderTexture display;
            public readonly Camera Camera;
            public readonly InventoryUI UI;
            public readonly EntityFactory Factory;
            public readonly Entity Player;
            public InventoryPart Pack => Player.GetPart<InventoryPart>();
            RectTransform Content => (RectTransform)Get(UI, "_ledgerContent");
            public Rig(int width = 1280, int height = 800)
            {
                saved = new HotbarSaveFixture(false, false);
                try
                {
                    root = new GameObject("Ledger interaction fixture");
                    var cameraHost = Child("Ledger camera"); cameraHost.tag = "MainCamera";
                    Camera = cameraHost.AddComponent<Camera>(); Camera.orthographic = true; Camera.orthographicSize = 22.5f;
                    Camera.transform.position = new Vector3(40, 22.5f, -10);
                    display = new RenderTexture(width, height, 0); Camera.targetTexture = display; Camera.aspect = (float)width / height;
                    var grid = Child("Ledger grid"); grid.AddComponent<Grid>();
                    var tiles = new GameObject("Ledger tiles", typeof(Tilemap)); tiles.transform.SetParent(grid.transform, false);
                    Factory = new EntityFactory(); Factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
                    Player = Factory.CreateEntity("Player"); Assert.NotNull(Player); Pack.MaxWeight = -1;
                    var zone = new Zone("InventoryLedgerInteraction"); Assert.True(zone.AddEntity(Player, 10, 10));
                    zone.GetCell(10, 10).IsVisible = zone.GetCell(10, 10).Explored = true;
                    UI = root.AddComponent<InventoryUI>(); UI.PlayerEntity = Player; UI.CurrentZone = zone;
                    UI.EntityFactory = Factory; UI.Tilemap = tiles.GetComponent<Tilemap>();
                }
                catch { Dispose(); throw; }
            }
            GameObject Child(string name) { var child = new GameObject(name); child.transform.SetParent(root.transform, false); return child; }
            public Entity Carry(string blueprint, string name = null)
            {
                var item = Factory.CreateEntity(blueprint); Assert.NotNull(item);
                item.GetPart<StackerPart>().MaxStack = 1; item.GetPart<StackerPart>().StackCount = 1;
                if (name != null) item.GetPart<RenderPart>().DisplayName = name;
                Assert.True(Pack.AddObject(item)); Assert.True(Pack.Contains(item)); return item;
            }
            public void Open() { UI.Open(); Canvas.ForceUpdateCanvases(); Assert.True(UI.IsOpen); Assert.AreSame(Camera, UI.GetComponentInChildren<Canvas>().worldCamera); }
            public void Tab(int index) => ActivatePainted(FindHit("Tab", index));
            public IList Rows(string name) => (IList)Get(UI, name);
            public List<object> Hits() => ((IEnumerable)Get(UI, "_ledgerHits")).Cast<object>().ToList();
            public object FindHit(string kind, int index)
            { var matches = Hits().Where(h => Kind(h) == kind && Index(h) == index).ToList(); Assert.AreEqual(1, matches.Count, kind + " index " + index); return matches[0]; }
            public IEnumerable<SkillScreenText> Labels() => UI.GetComponentsInChildren<SkillScreenText>(true).Where(t => t.isActiveAndEnabled && !string.IsNullOrWhiteSpace(t.Content));
            public Rect BoundsOf(SkillScreenText label)
            {
                Canvas.ForceUpdateCanvases();
                var b = RectTransformUtility.CalculateRelativeRectTransformBounds(Content, label.rectTransform);
                return new Rect(b.min.x - Content.rect.xMin, Content.rect.yMax - b.max.y, b.size.x, b.size.y);
            }
            public Vector2 ToScreen(Vector2 logical)
            {
                Canvas.ForceUpdateCanvases();
                var local = new Vector3(Content.rect.xMin + logical.x, Content.rect.yMax - logical.y, 0);
                return RectTransformUtility.WorldToScreenPoint(Camera, Content.TransformPoint(local));
            }
            public int HitAtScreen(Vector2 screen)
            {
                object[] args = { screen, Vector2.zero };
                if (!(bool)CallArgs(UI, "LedgerPoint", args)) return -1;
                return (int)Call(UI, "LedgerHitAt", (Vector2)args[1]);
            }
            public void ActivatePainted(object expected)
            {
                int actualIndex = HitAtScreen(ToScreen(Bounds(expected).center)); Assert.GreaterOrEqual(actualIndex, 0);
                var actual = Hits()[actualIndex]; Assert.AreEqual(Kind(expected), Kind(actual)); Assert.AreEqual(Index(expected), Index(actual));
                Call(UI, "ActivateLedgerHit", actual); Canvas.ForceUpdateCanvases();
            }
            public int InventoryRow(Entity item)
            {
                var rows = Rows("_rows");
                for (int i = 0; i < rows.Count; i++)
                    if (Get(rows[i], "Item") is InventoryScreenData.ItemDisplay displayItem && displayItem.Item == item) return i;
                Assert.Fail("Expected actual carried row"); return -1;
            }
            public int CraftRow(Entity item)
            { var rows = Rows("_craftRows"); for (int i = 0; i < rows.Count; i++) if (ReferenceEquals(Get(rows[i], "Item"), item)) return i; Assert.Fail("Expected actual craft input row"); return -1; }
            public void Dispose()
            {
                UI?.Close(); if (Camera != null) Camera.targetTexture = null;
                if (root != null) Object.DestroyImmediate(root); if (display != null) Object.DestroyImmediate(display);
                saved?.Dispose(); typeof(EquipmentChangeBus).GetProperty("GlobalVersion").SetValue(null, oldEquipmentVersion);
            }
        }
    }
}
