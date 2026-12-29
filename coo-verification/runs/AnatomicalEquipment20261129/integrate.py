"""Apply the anatomical equipment slice to its supplied source workspace."""
from pathlib import Path
import shutil
import sys

scratch = Path(__file__).resolve().parent
workspace = Path(sys.argv[1]).resolve()
ui_root = workspace / 'Assets/Scripts/Presentation/UI'


def edit(path, changes):
    text = path.read_text()
    for old, new in changes:
        if new and new in text:
            continue
        assert text.count(old) == 1, (path, old[:150], text.count(old))
        text = text.replace(old, new)
    path.write_text(text)


def copy(name, destination, guid):
    shutil.copyfile(scratch / name, destination / name)
    (destination / (name + '.meta')).write_text(f'fileFormatVersion: 2\nguid: {guid}\n')


edit(workspace / 'Assets/Scripts/Gameplay/Inventory/InventoryScreenData.cs', [
    ('        public class EquipmentSlot\n        {\n            public string SlotName;',
     '        public class EquipmentSlot\n        {\n            public int BodyPartLaterality;\n            public string SlotName;'),
    ('                var parts = body.GetParts();\n                for (int i = 0; i < parts.Count; i++)\n                {\n                    var part = parts[i];',
     '''                var parts = body.GetParts();
                var extraSlots = new HashSet<string>(StringComparer.Ordinal);
                foreach (var item in inventory.Objects)
                    if (item?.GetPart<EquippablePart>() is { } gear)
                        foreach (string type in gear.GetSlotArray()) extraSlots.Add(type);
                for (int i = 0; i < parts.Count; i++)
                {
                    var part = parts[i];'''),
    ('                        slotType == TrinketSlots.SlotType)',
     '                        slotType == TrinketSlots.SlotType || part._Equipped != null || extraSlots.Contains(slotType))'),
    ('                            BodyPartID = part.ID',
     '                            BodyPartID = part.ID,\n                            BodyPartLaterality = part.GetLaterality()'),
])

edit(ui_root / 'InventoryUI.LedgerView.cs', [
    ('            ToolRow, ToolActions, ToolRecipes, ToolWork, ToolDetailsPage',
     '            ToolRow, ToolActions, ToolRecipes, ToolWork, ToolDetailsPage, EquipmentGear, EquipmentGearFilter, EquipmentGearEquip'),
    ('            else if (_panel == PANEL_TOOLS) RenderLedgerTools();\n            else if (DensePack)',
     '            else if (_panel == PANEL_TOOLS) RenderLedgerTools();\n            else if (_panel == PANEL_EQUIPMENT) RenderAnatomicalEquipment();\n            else if (DensePack)'),
    ('            else if (pad) hint = "D-pad: browse  A: select',
     '''            else if (_panel == PANEL_EQUIPMENT) hint = pad
                ? "D-pad: slots and gear   A: choose   Y: next tab   LT+RT: details   B: close"
                : "Arrows: browse   Space: switch pane   F: filter gear   Enter: equip   E: unequip   F1: details   Tab: next";
            else if (pad) hint = "D-pad: browse  A: select'''),
    ('            else if (_panel == PANEL_EQUIPMENT) hint = "Arrows: body slot   Enter: equip   E: unequip   Tab: next   F1: details   Esc: close";\n', ''),
])

edit(ui_root / 'InventoryUI.cs', [
    ('''                    TryUnequipViaCommand(slot.EquippedItem);
                    Rebuild();''','''                    UnequipEquipmentSlot(slot);
                    Rebuild();'''),
    ('''            if (TryUnequipViaCommand(slot.EquippedItem)) _equipPopup = null;''','''            if (UnequipEquipmentSlot(slot)) _equipPopup = null;'''),
    ('''            _panel = PANEL_EQUIPMENT;
            ResetTools();''', '''            _panel = PANEL_EQUIPMENT;
            _equipmentGearFocus = false;
            _equipmentFitsOnly = false;
            _equipmentGearItem = null;
            _equipmentGearOffset = _equipmentBodyOffset = 0;
            ResetTools();'''),
    ('''            // Up/Down: spatial navigation
            if (InputHelper.GetKeyDown(KeyCode.UpArrow)''', '''            if (InputHelper.GetKeyboardKeyDown(KeyCode.F)) { ToggleEquipmentGearFilter(); return; }
            if (InputHelper.GetKeyboardKeyDown(KeyCode.Space))
            {
                _equipmentGearFocus = !_equipmentGearFocus;
                Render();
                return;
            }
            if (_equipmentGearFocus && HandleEquipmentGearInput()) return;
            if (InputHelper.GetKeyDown(KeyCode.PageUp) || InputHelper.GetKeyDown(KeyCode.PageDown))
            {
                int direction = InputHelper.GetKeyDown(KeyCode.PageUp) ? -1 : 1;
                for (int row = 0; row < VisibleBodyRows; row++) MoveEquipCursor(0, direction);
                Render();
                return;
            }

            // Up/Down: spatial navigation
            if (InputHelper.GetKeyDown(KeyCode.UpArrow)'''),
    ('''                if (_equipCursorIndex == prev)
                {
                    // No slot to the right — switch to inventory panel
                    _panel = PANEL_INVENTORY;
                }''', '''                if (_equipCursorIndex == prev) _equipmentGearFocus = true;'''),
    ('''            string slotType = slot.SlotName;
            var compatible = new List<Entity>();''', '''            var compatible = new List<Entity>();'''),
    ('''                var equippable = item.GetPart<EquippablePart>();
                if (equippable == null) continue;

                string[] slots = equippable.GetSlotArray();
                for (int j = 0; j < slots.Length; j++)
                {
                    if (slots[j].Trim() == slotType)
                    {
                        compatible.Add(item);
                        break;
                    }
                }''', '''                if (!InventorySystem.IsEquipped(PlayerEntity, item) && GearFits(item, slot)) compatible.Add(item);'''),
    ('''            BodyPart targetBodyPart = null;
            var body = PlayerEntity.GetPart<Body>();
            if (body != null && slot.BodyPartID > 0)
            {
                var parts = body.GetParts();
                for (int i = 0; i < parts.Count; i++)
                {
                    if (parts[i].ID == slot.BodyPartID)
                    {
                        targetBodyPart = parts[i];
                        break;
                    }
                }
            }''', '''            var targetBodyPart = RealEquipmentPart(slot);
            if (slot.BodyPartID > 0 && targetBodyPart == null)
            {
                _equipPopup = null;
                _actionStatus = "That body slot is no longer available.";
                _actionStatusSuccess = false;
                Rebuild();
                Render();
                return;
            }'''),
    ('''            int oldOrdinal = DenseOrdinal;
            _state = InventoryScreenData.Build(PlayerEntity);''', '''            int oldOrdinal = DenseOrdinal;
            int bodyPartId = CurrentEquipmentSlot?.BodyPartID ?? 0;
            _state = InventoryScreenData.Build(PlayerEntity);'''),
    ('''            _equipSlots = _state.Equipment;
            if (_equipSlots.Count > 0 && _equipCursorIndex >= _equipSlots.Count)
                _equipCursorIndex = _equipSlots.Count - 1;''', '''            _equipSlots = _state.Equipment;
            int existing = bodyPartId > 0 ? _equipSlots.FindIndex(slot => slot.BodyPartID == bodyPartId) : -1;
            _equipCursorIndex = existing >= 0 ? existing : Mathf.Clamp(_equipCursorIndex, 0, Mathf.Max(0, _equipSlots.Count - 1));'''),
    ('''            // The visible equipment ledger is a vertical list of actual body parts.
            // Horizontal movement changes modes; it no longer navigates hidden doll boxes.
            if (_equipSlots == null || _equipSlots.Count == 0 || dy == 0) return;
            _equipCursorIndex = Mathf.Clamp(_equipCursorIndex + dy, 0, _equipSlots.Count - 1);''', '''            if (CurrentEquipmentSlot == null || _anatomicalSlots.Count != _equipSlots.Count) return;
            Vector2Int from = _anatomicalSlots[_equipCursorIndex];
            int best = int.MaxValue;
            int selected = _equipCursorIndex;
            for (int i = 0; i < _anatomicalSlots.Count; i++)
            {
                Vector2Int point = _anatomicalSlots[i];
                if (point.x < 0) continue;
                Vector2Int delta = point - from;
                int ahead = delta.x * dx + delta.y * dy;
                if (ahead <= 0) continue;
                int aside = Mathf.Abs(delta.x * dy - delta.y * dx);
                int score = ahead * 100 + aside;
                if (score < best) { best = score; selected = i; }
            }
            _equipCursorIndex = selected;'''),
])

edit(ui_root / 'InventoryUI.LedgerInput.cs', [
    ('''                : !DensePack || _denseLayout != null && _denseLayout.ListBounds.Contains(point);''', '''                : _panel == PANEL_EQUIPMENT ? BodyBounds.Contains(point) || GearBounds.Contains(point)
                : !DensePack || _denseLayout != null && _denseLayout.ListBounds.Contains(point);'''),
    ('''                MoveLedgerSelection(wheel > 0 ? -1 : 1); Render(); return true;''', '''                if (_panel == PANEL_EQUIPMENT && !LedgerHasPopup) _equipmentGearFocus = GearBounds.Contains(point);
                MoveLedgerSelection(wheel > 0 ? -1 : 1); Render(); return true;'''),
    ('''                    if (_panel == PANEL_EQUIPMENT && _equipCursorIndex == hit.Index) return false;
                    _panel = PANEL_EQUIPMENT; _equipCursorIndex = hit.Index; return true;''', '''                    if (_panel == PANEL_EQUIPMENT && _equipCursorIndex == hit.Index && !_equipmentGearFocus) return false;
                    _panel = PANEL_EQUIPMENT; _equipmentGearFocus = false; _equipCursorIndex = hit.Index; return true;
                case LedgerHitKind.EquipmentGear:
                    return SelectEquipmentGear(hit.Index);'''),
    ('''                case LedgerHitKind.ToolDetailsPage: MoveToolDetailsPage(hit.Index); return;''', '''                case LedgerHitKind.ToolDetailsPage: MoveToolDetailsPage(hit.Index); return;
                case LedgerHitKind.EquipmentGear: Render(); return;
                case LedgerHitKind.EquipmentGearEquip: ActivateEquipmentGear(); return;
                case LedgerHitKind.EquipmentGearFilter: ToggleEquipmentGearFilter(); return;'''),
    ('''            else if (_panel == PANEL_EQUIPMENT) MoveEquipCursor(0, delta);''', '''            else if (_panel == PANEL_EQUIPMENT)
            {
                if (_equipmentGearFocus) MoveEquipmentGear(delta);
                else MoveEquipCursor(0, delta);
            }'''),
])

edit(ui_root / 'InventoryUI.Clarity.cs', [
    ('''                subject = _equipSlots[_equipCursorIndex].EquippedItem;
                return DetailsForItemSnapshot(subject, out sections);''', '''                subject = _equipmentGearFocus ? _equipmentGearItem : _equipSlots[_equipCursorIndex].EquippedItem;
                return DetailsForItemSnapshot(subject, out sections);'''),
])

edit(ui_root / 'InventoryUI.LedgerPopups.cs', [
    ('''                    if (_equipSlots != null && _equipCursorIndex >= 0 && _equipCursorIndex < _equipSlots.Count)
                    { var item = _equipSlots[_equipCursorIndex].EquippedItem; if (item != null) TryUnequipViaCommand(item); }''',
     '''                    UnequipEquipmentSlot(CurrentEquipmentSlot);'''),
    ('''                AddLedgerCommand("Choose equipment", () =>''', '''                AddLedgerCommand(_equipmentGearFocus ? "Browse body slots" : "Browse available gear", () =>
                { _equipmentGearFocus = !_equipmentGearFocus; Render(); });
                AddLedgerCommand(_equipmentFitsOnly ? "Show all available gear" : "Show only fits for selected slot", ToggleEquipmentGearFilter);
                if (_equipmentGearFocus && _equipmentGearItem != null && GearFits(_equipmentGearItem, CurrentEquipmentSlot))
                    AddLedgerCommand("Equip the selected gear", ActivateEquipmentGear);
                AddLedgerCommand("Choose equipment", () =>'''),
])

copy('EquipmentBodyLayout.cs', ui_root, '0d7767d6165148b093ca5f19c7146523')
copy('InventoryUI.EquipmentLedger.cs', ui_root, '322fa83177674be8aeed3b9da2b925e7')
copy('EquipmentBodyLayoutTests.cs', workspace / 'Assets/Tests/EditMode/Presentation/UI', '1f3a620033d24bdbb782273b5625ac78')

interaction_path = workspace / 'Assets/Tests/EditMode/Presentation/UI/InventoryLedgerInteractionTests.cs'
source = interaction_path.read_text()
start = source.index('        [Test]\n        public void NativeMouseParkedBeforeOpeningCannotOverrideEquipmentUntilItActuallyMoves()')
end = source.index('        [Test]\n        public void NativeMouseHeldPress', start)
replacement = '''        [Test]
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

'''
interaction_path.write_text(source[:start] + replacement + source[end:])
