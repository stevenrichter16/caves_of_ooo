using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Core.Inventory.Planning;
using UnityEngine;
using static CavesOfOoo.Rendering.LedgerPalette;

namespace CavesOfOoo.Rendering
{
    public partial class InventoryUI
    {
        private static readonly EquipPlanner EquipmentPlanner = new EquipPlanner();
        private const int VisibleBodyRows = 7;
        private const int VisibleGearRows = 12;
        private const int GearListTop = 182;
        private const int GearRowHeight = 23;
        private const int GearListBottom = GearListTop + VisibleGearRows * GearRowHeight;
        private const int GearDetailsDivider = GearListBottom + 28;
        private static readonly Rect GearBounds = new Rect(796, 132, 460, 572);
        private static readonly Rect BodyBounds = new Rect(24, 132, 756, 572);

        private readonly List<(string heading, Entity item, bool fits)> _equipmentGear = new();
        private IReadOnlyList<Vector2Int> _anatomicalSlots = Array.Empty<Vector2Int>();
        private bool _equipmentGearFocus, _equipmentFitsOnly;
        private int _equipmentGearIndex, _equipmentGearOffset, _equipmentBodyOffset;
        private Entity _equipmentGearItem;

        private InventoryScreenData.EquipmentSlot CurrentEquipmentSlot => _equipSlots != null
            && _equipCursorIndex >= 0 && _equipCursorIndex < _equipSlots.Count ? _equipSlots[_equipCursorIndex] : null;
        private Entity SelectedEquipmentItem => _equipmentGearFocus ? _equipmentGearItem : CurrentEquipmentSlot?.EquippedItem;

        private BodyPart RealEquipmentPart(InventoryScreenData.EquipmentSlot slot)
            => slot?.BodyPartID > 0 ? PlayerEntity?.GetPart<Body>()?.GetParts().FirstOrDefault(part => part.ID == slot.BodyPartID) : null;

        private bool UnequipEquipmentSlot(InventoryScreenData.EquipmentSlot slot)
        {
            if (slot?.EquippedItem == null) return false;
            var worn = RealEquipmentPart(slot)?._Equipped;
            var pack = PlayerEntity?.GetPart<InventoryPart>();
            if (slot.BodyPartID == 0 && pack != null) pack.EquippedItems.TryGetValue(slot.SlotName, out worn);
            if (worn == slot.EquippedItem) return TryUnequipViaCommand(worn);
            _actionStatus = "The selected equipment changed. Choose the slot again.";
            _actionStatusSuccess = false;
            return false;
        }

        private bool GearFits(Entity item, InventoryScreenData.EquipmentSlot slot)
        {
            if (item == null || slot == null) return false;
            var part = RealEquipmentPart(slot);
            if (part != null) return EquipmentPlanner.Build(PlayerEntity, item, part).IsValid;
            return slot.BodyPartID == 0 && item.GetPart<EquippablePart>()?.GetSlotArray().Contains(slot.SlotName) == true;
        }

        private static string GearCategory(Entity item)
        {
            string type = ItemCategory.GetCategory(item);
            if (item.GetPart<MeleeWeaponPart>() != null || type is ItemCategory.MeleeWeapons or ItemCategory.MissileWeapons or ItemCategory.ThrownWeapons)
                return "Weapons";
            if (item.GetPart<ArmorPart>() != null || type is ItemCategory.Armor or ItemCategory.Shields or ItemCategory.Clothes) return "Armor";
            return "Equipment";
        }

        private void RefreshEquipmentGear()
        {
            _equipmentGear.Clear();
            var slot = CurrentEquipmentSlot;
            var pack = PlayerEntity?.GetPart<InventoryPart>();
            if (pack == null) return;
            var groups = pack.Objects.Where(item => item?.GetPart<EquippablePart>() != null && !InventorySystem.IsEquipped(PlayerEntity, item))
                .Select(item => (item, fits: GearFits(item, slot)))
                .Where(row => row.fits || !_equipmentFitsOnly && _equipSlots.Any(target => target != slot && GearFits(row.item, target)))
                .GroupBy(row => GearCategory(row.item)).ToDictionary(group => group.Key);
            foreach (string name in new[] { "Weapons", "Armor", "Equipment" })
            {
                if (!groups.TryGetValue(name, out var rows)) continue;
                _equipmentGear.Add((name, null, false));
                foreach (var row in rows.OrderBy(row => row.item.GetDisplayName(), StringComparer.OrdinalIgnoreCase))
                    _equipmentGear.Add((null, row.item, row.fits));
            }
            int selected = _equipmentGear.FindIndex(row => row.item != null && row.item == _equipmentGearItem);
            if (selected < 0) selected = _equipmentGear.FindIndex(row => row.item != null && row.fits);
            if (selected < 0) selected = _equipmentGear.FindIndex(row => row.item != null);
            _equipmentGearIndex = selected;
            _equipmentGearItem = selected < 0 ? null : _equipmentGear[selected].item;
        }

        private void RenderAnatomicalEquipment()
        {
            _anatomicalSlots = EquipmentBodyLayout.Build(_equipSlots);
            RefreshEquipmentGear();
            var active = CurrentEquipmentSlot;
            LFrame(BodyBounds, _equipmentGearFocus ? LBorder : LGold, LPanel);
            LLabel(new Rect(42, 145, 222, 25), "BODY & EQUIPMENT", LGold, 22);
            var stats = _state?.PlayerStats;
            string Value(string name) => stats?.FirstOrDefault(stat => stat.Name == name)?.Value ?? "-";
            LLabel(new Rect(420, 146, 340, 24), $"HP {Value("Hitpoints")}   AV {Value("AV")}   DV {Value("DV")}", LMuted, 18);
            LBox(new Rect(42, 176, 718, 1), LBorder);

            int maxRow = _anatomicalSlots.Count == 0 ? -1 : _anatomicalSlots.Max(cell => cell.y);
            int visibleRows = Mathf.Min(VisibleBodyRows, maxRow + 1);
            float stride = Mathf.Min(86, (BodyBounds.yMax - 190 - 12) / Mathf.Max(1, visibleRows));
            int activeRow = active == null ? 0 : _anatomicalSlots[_equipCursorIndex].y;
            _equipmentBodyOffset = KeepEquipmentVisible(activeRow, _equipmentBodyOffset, VisibleBodyRows, maxRow + 1);
            if (maxRow < 0) LLabel(new Rect(42, 219, 713, 38), "No equipment slots are available.", LMuted, 20);
            else LBox(new Rect(399, 195, 3, visibleRows * stride - 12), LBorder);
            if (maxRow + 1 > VisibleBodyRows)
                LLabel(new Rect(282, 148, 132, 18), $"{_equipmentBodyOffset + 1}-{Mathf.Min(_equipmentBodyOffset + VisibleBodyRows, maxRow + 1)} of {maxRow + 1}", LMuted, 16);

            for (int i = 0; i < _anatomicalSlots.Count; i++)
            {
                var point = _anatomicalSlots[i];
                int line = point.y - _equipmentBodyOffset;
                if (point.x < 0 || line < 0 || line >= VisibleBodyRows) continue;
                var slot = _equipSlots[i];
                var card = new Rect(43 + point.x * 242, 190 + line * stride, 232, stride - 8);
                bool selected = _equipCursorIndex == i;
                bool candidateFits = _equipmentGearFocus && GearFits(_equipmentGearItem, slot);
                if (point.x != 1)
                    LBox(new Rect(point.x == 0 ? card.xMax : card.x - 10, card.center.y, 10, 1), LBorder);
                LFrame(card, selected ? LGold : candidateFits ? LGreen : LBorder, selected ? LSelected : LBackground);
                float contentTop = card.center.y - 22;
                LLabel(new Rect(card.x + 9, contentTop, card.width - 18, 18),
                    SkillScreenText.Fit(slot.BodyPartName ?? slot.SlotName, 23, 1), selected ? LGold : LMuted, 18);
                var text = DrawItemRowIcon(new Rect(card.x + 10, contentTop + 23, card.width - 20, 20), slot.EquippedItem);
                LLabel(text, SkillScreenText.Fit(slot.EquippedItem?.GetDisplayName() ?? "Empty", (int)(text.width / 9), 1),
                    slot.EquippedItem == null ? LMuted : LInk, 18);
                LHit(card, LedgerHitKind.Equipment, i);
            }
            RenderAvailableGear(active);
        }

        private void RenderAvailableGear(InventoryScreenData.EquipmentSlot active)
        {
            LFrame(GearBounds, _equipmentGearFocus ? LGold : LBorder, LPanel);
            LLabel(new Rect(812, 144, 240, 24), "AVAILABLE GEAR", LGold, 22);
            var filter = new Rect(1070, 141, 169, 29);
            LFrame(filter, _equipmentFitsOnly ? LGold : LBorder, _equipmentFitsOnly ? LSelected : LBackground);
            LLabel(new Rect(1079, 147, 153, 18), _equipmentFitsOnly ? "Fits selected slot" : "All gear", LInk, 16);
            LHit(filter, LedgerHitKind.EquipmentGearFilter);
            LBox(new Rect(812, 176, 428, 1), LBorder);
            _equipmentGearOffset = KeepEquipmentVisible(_equipmentGearIndex, _equipmentGearOffset, VisibleGearRows, _equipmentGear.Count);
            if (_equipmentGear.Count == 0)
                LLabel(new Rect(812, 196, 428, 36), _equipmentFitsOnly ? "Nothing in the pack fits this slot." : "No spare gear in your pack.", LMuted, 18);
            for (int line = 0; line < VisibleGearRows && _equipmentGearOffset + line < _equipmentGear.Count; line++)
            {
                int index = _equipmentGearOffset + line;
                var row = _equipmentGear[index];
                float y = GearListTop + line * GearRowHeight;
                if (row.item == null)
                {
                    LLabel(new Rect(812, y + 4, 426, 18), row.heading.ToUpperInvariant(), LMuted, 16);
                    continue;
                }
                var bounds = new Rect(806, y, 436, GearRowHeight - 1);
                bool selected = _equipmentGearFocus && _equipmentGearIndex == index;
                if (selected) LFrame(bounds, LGold, LSelected);
                string stats = GearRowStats(row.item);
                var text = DrawItemRowIcon(new Rect(814, y + 2, stats.Length == 0 ? 420 : 222, 20), row.item);
                LLabel(text, SkillScreenText.Fit(row.item.GetDisplayName(), (int)(text.width / 9), 1), selected ? LGold : LInk, 18);
                if (stats.Length > 0)
                    LLabel(new Rect(1040, y + 4, 198, 18), SkillScreenText.Fit(stats, 24, 1), row.fits ? LGreen : LMuted, 16);
                LHit(bounds, LedgerHitKind.EquipmentGear, index);
            }
            if (_equipmentGear.Count > VisibleGearRows)
                LLabel(new Rect(812, GearListBottom + 4, 428, 18), $"{_equipmentGearOffset + 1}-{Mathf.Min(_equipmentGearOffset + VisibleGearRows, _equipmentGear.Count)} / {_equipmentGear.Count} rows", LMuted, 16);
            LBox(new Rect(812, GearDetailsDivider, 428, 1), LBorder);
            RenderSelectedEquipment(active);
        }

        private void RenderSelectedEquipment(InventoryScreenData.EquipmentSlot active)
        {
            var document = LedgerSelectionPresentation(out _);
            if (document != null)
            {
                LLabel(new Rect(812, GearDetailsDivider + 9, 328, 24), SkillScreenText.Fit(document.Title, 32, 1), LGold, 20);
                LLabel(new Rect(1146, GearDetailsDivider + 12, 90, 20), $"Wgt {HandlingService.GetWeight(document.Subject)} lb", LMuted, 16);
                int factsTop = GearDetailsDivider + 37;
                RenderEquipmentFacts(document, new Rect(812, factsTop, 424, (_equipmentGearFocus ? 646 : 665) - factsTop));
                RenderEquipmentDetailsButton();
            }
            if (!_equipmentGearFocus || _equipmentGearItem == null) return;
            var item = _equipmentGearItem;
            var bodyPart = RealEquipmentPart(active);
            var plan = bodyPart == null ? null : EquipmentPlanner.Build(PlayerEntity, item, bodyPart);
            bool fits = plan?.IsValid ?? GearFits(item, active);
            string result = plan?.IsValid == true && plan.Displacements.Count > 0
                ? "Replaces " + string.Join(", ", plan.Displacements.Select(move => move.Item.GetDisplayName()).Distinct()) + "."
                : fits ? "" : "Choose a compatible body slot.";
            if (result.Length > 0)
                LLabel(new Rect(812, 648, 424, 20), SkillScreenText.Fit(result, 53, 1), fits ? LGreen : LMuted, 16);
            if (fits)
            {
                var equip = new Rect(812, 674, 128, 23);
                LFrame(equip, LGold, LSelected);
                LLabel(new Rect(823, 678, 106, 17), "Equip", LGold, 16);
                LHit(equip, LedgerHitKind.EquipmentGearEquip);
            }
        }

        private static readonly string[] EquipmentFactHeadings =
        {
            RepairExamine.Heading, "Combat", "Protection", "Flame and fuel", "On-hit effects",
            "Equipped bonuses", "Conditional effects", UseGuides.Heading, "Field use"
        };

        private void RenderEquipmentFacts(AnnouncementDocument document, Rect bounds)
        {
            var sections = EquipmentFactHeadings.Select(heading => document.Sections.FirstOrDefault(row => row.Heading == heading))
                .Where(section => !string.IsNullOrWhiteSpace(section?.OverviewText)).ToList();
            var primary = sections.FirstOrDefault(section => section.Heading is "Combat" or "Protection");
            if (primary == null || sections.Count == 1)
            {
                RenderEquipmentFactColumn(bounds, sections);
                return;
            }

            const float statsWidth = 232, columnGap = 12;
            RenderEquipmentFactColumn(new Rect(bounds.x, bounds.y, statsWidth, bounds.height), new[] { primary });
            sections.Remove(primary);
            RenderEquipmentFactColumn(new Rect(bounds.x + statsWidth + columnGap, bounds.y,
                bounds.width - statsWidth - columnGap, bounds.height), sections);
        }

        private void RenderEquipmentFactColumn(Rect bounds, IEnumerable<AnnouncementSection> sections)
        {
            const int glyph = 16;
            const float step = 20;
            const float sectionGap = 2;
            int columns = (int)(bounds.width / (glyph * .5f));
            float y = bounds.y;
            foreach (var section in sections)
            {
                bool onHit = section.Heading == "On-hit effects";
                string heading = onHit ? "ON DAMAGING HITS\n(TARGET MAY RESIST)" : section.Heading.ToUpperInvariant();
                var headingLines = SkillScreenText.Wrap(heading, columns);
                float headingHeight = headingLines.Count * step;
                var lines = SkillScreenText.Wrap(section.OverviewText, columns);
                int available = (int)((bounds.yMax - y - headingHeight) / step);
                if (available < 1) break;
                // Keep complete facts where possible. The reader retains every
                // qualifier and any sections that do not fit in this pane.
                if (lines.Count > available)
                {
                    if (!onHit) continue;
                    var attempts = section.OverviewText.Split('\n');
                    lines.Clear();
                    foreach (string attempt in attempts)
                    {
                        var wrapped = SkillScreenText.Wrap(attempt, columns);
                        if (wrapped.Count > available - lines.Count) break;
                        lines.AddRange(wrapped);
                    }
                    if (lines.Count == 0) continue;
                }
                LLabel(new Rect(bounds.x, y, bounds.width, headingHeight), string.Join("\n", headingLines), LGold, glyph);
                y += headingHeight;
                LLabel(new Rect(bounds.x, y, bounds.width, lines.Count * step), string.Join("\n", lines),
                    section.Tone == AnnouncementTone.Warning ? LGold : LInk, glyph);
                y += lines.Count * step + sectionGap;
            }
        }

        private void RenderEquipmentDetailsButton()
        {
            var details = new Rect(1030, 674, 207, 23);
            LFrame(details, LBorder, LBackground);
            LLabel(new Rect(1040, 678, 188, 17), NativeGamepadInput.IsConnected ? "LT+RT Full details" : "F1 Full details", LMuted, 16);
            LHit(details, LedgerHitKind.Details);
        }

        private static string GearRowStats(Entity item)
        {
            var weapon = item.GetPart<MeleeWeaponPart>();
            var armor = item.GetPart<ArmorPart>();
            if (weapon != null && armor != null)
                return $"{weapon.BaseDamage} P{Signed(weapon.PenBonus)} AV{Signed(armor.AV)} DV{Signed(armor.DV)}";
            if (weapon != null) return $"DMG {weapon.BaseDamage}  PEN {Signed(weapon.PenBonus)}";
            return armor == null ? "" : $"AV {Signed(armor.AV)}  DV {Signed(armor.DV)}";
        }

        private static string Signed(int value) => value >= 0 ? "+" + value : value.ToString();

        private static int KeepEquipmentVisible(int index, int offset, int available, int count)
        {
            if (index < offset) offset = index;
            if (index >= offset + available) offset = index - available + 1;
            return Mathf.Clamp(offset, 0, Mathf.Max(0, count - available));
        }

        private bool SelectEquipmentGear(int index)
        {
            if (index < 0 || index >= _equipmentGear.Count || _equipmentGear[index].item == null) return false;
            bool changed = !_equipmentGearFocus || _equipmentGearIndex != index;
            _equipmentGearFocus = true;
            _equipmentGearIndex = index;
            _equipmentGearItem = _equipmentGear[index].item;
            return changed;
        }

        private void MoveEquipmentGear(int direction, int count = 1)
        {
            int index = _equipmentGearIndex;
            for (int step = index + direction; step >= 0 && step < _equipmentGear.Count && count > 0; step += direction)
            {
                if (_equipmentGear[step].item == null) continue;
                index = step;
                count--;
            }
            SelectEquipmentGear(index);
        }

        private void ToggleEquipmentGearFilter()
        {
            _equipmentFitsOnly = !_equipmentFitsOnly;
            Render();
        }

        private bool HandleEquipmentGearInput()
        {
            if (InputHelper.GetKeyDown(KeyCode.LeftArrow) || InputHelper.GetKeyDown(KeyCode.H))
                _equipmentGearFocus = false;
            else if (InputHelper.GetKeyDown(KeyCode.UpArrow) || InputHelper.GetKeyDown(KeyCode.K)) MoveEquipmentGear(-1);
            else if (InputHelper.GetKeyDown(KeyCode.DownArrow) || InputHelper.GetKeyDown(KeyCode.J)) MoveEquipmentGear(1);
            else if (InputHelper.GetKeyDown(KeyCode.PageUp)) MoveEquipmentGear(-1, VisibleGearRows);
            else if (InputHelper.GetKeyDown(KeyCode.PageDown)) MoveEquipmentGear(1, VisibleGearRows);
            else if (InputHelper.GetKeyDown(KeyCode.Return)) { ActivateEquipmentGear(); return true; }
            else return false;
            Render();
            return true;
        }

        private void ActivateEquipmentGear()
        {
            var slot = CurrentEquipmentSlot;
            var item = _equipmentGearItem;
            if (!GearFits(item, slot)) return;
            OpenEquipPopup(slot);
            int index = _equipPopup.Items.IndexOf(item);
            if (index >= 0) EquipFromPopup(index);
        }
    }
}
