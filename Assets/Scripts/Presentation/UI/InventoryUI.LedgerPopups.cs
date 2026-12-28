using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using UnityEngine;
using static CavesOfOoo.Rendering.LedgerPalette;

namespace CavesOfOoo.Rendering
{
    public partial class InventoryUI
    {
        struct LedgerCommand { public string Label; public string Hint; public Action Run; public Entity Item; }
        readonly List<LedgerCommand> _ledgerCommands = new List<LedgerCommand>(10);
        bool _ledgerCommandsOpen;
        int _ledgerCommandIndex;
        bool _ledgerDetailsRequested;
        bool _ledgerStatusRequested;
        Entity _dropAmountItem, _dropAmountActor;
        Zone _dropAmountZone;
        int _dropAmountLimit, _dropAmount, _dropAmountTyped;

        private bool OpenDropAmount(Entity item)
        {
            if (PlayerEntity?.GetPart<InventoryPart>()?.CanConsumeOne(item) != true
                || item.GetPart<StackerPart>() is not { StackCount: > 1 } stack || !stack.CanSplit()) return false;
            _dropAmountItem = item;
            _dropAmountActor = PlayerEntity;
            _dropAmountZone = CurrentZone;
            _dropAmountLimit = stack.StackCount;
            _dropAmount = 1;
            _dropAmountTyped = -1;
            ShowDropAmount();
            return true;
        }

        private void ShowDropAmount()
        {
            _ledgerCommandTitle = "Drop " + InventoryPart.GetUnitDisplayName(_dropAmountItem);
            _ledgerCommands.Clear();
            _ledgerCommandIndex = 0;
            AddLedgerCommand($"Drop {_dropAmount} of {_dropAmountLimit}", ConfirmDropAmount);
            AddLedgerCommand("Fewer", () => AdjustDropAmount(-1));
            AddLedgerCommand("More", () => AdjustDropAmount(1));
            AddLedgerCommand("All", () => AdjustDropAmount(_dropAmountLimit));
            AddLedgerCommand("Cancel", CancelLedgerCommands);
            _ledgerCommandsOpen = true;
            Render();
        }

        private void AdjustDropAmount(int delta)
        {
            _dropAmount = (int)Math.Clamp((long)_dropAmount + delta, 1, _dropAmountLimit);
            _dropAmountTyped = -1;
            ShowDropAmount();
        }

        private void ConfirmDropAmount()
        {
            var item = _dropAmountItem;
            CancelLedgerCommands();
            if (item == null || PlayerEntity != _dropAmountActor || CurrentZone != _dropAmountZone
                || PlayerEntity.GetPart<InventoryPart>()?.CanConsumeOne(item) != true
                || item.GetPart<StackerPart>() is not { } stack || stack.StackCount != _dropAmountLimit)
            {
                SetActionFailure("The stack changed. Select the amount again.");
                return;
            }
            IInventoryCommand command = _dropAmount == _dropAmountLimit
                ? new DropCommand(item) : new DropPartialCommand(item, _dropAmount);
            var result = InventorySystem.ExecuteCommand(command, PlayerEntity, CurrentZone);
            if (result.Success)
            {
                _itemActionPopup = null;
                RebuildSelecting(item);
            }
            else LogCommandFailure("Drop", result);
        }

        private void CancelLedgerCommands()
        {
            _dropAmountItem = null;
            _ledgerCommandsOpen = false;
        }
        /// <summary>Transfers a pointer request to InputHandler's existing free reader path once.</summary>
        public bool ConsumeDetailsRequest()
        { bool requested = _ledgerDetailsRequested; _ledgerDetailsRequested = false; return requested && _isOpen && !_inventorySearchActive && !StorageLabelEditorOpen; }
        /// <summary>Transfers the controller command to the same free character reader as F2, once.</summary>
        public bool ConsumeStatusRequest()
        { bool requested = _ledgerStatusRequested; _ledgerStatusRequested = false; return requested && _isOpen && !_inventorySearchActive && !StorageLabelEditorOpen; }

        void OpenLedgerCommands()
        {
            _ledgerCommandTitle = "COMMANDS";
            _ledgerCommands.Clear(); _ledgerCommandIndex = 0;
            if (_panel == PANEL_LOADOUTS)
                AddLoadoutCommands();
            else if (_panel == PANEL_TOOLS)
                AddToolsCommands();
            else if (_panel == PANEL_CRAFTING)
            {
                bool recipes = _craftingMode == CraftingMode.Recipes;
                if (recipes)
                {
                    if (SelectedPackRecipe.Materials is { } choices)
                        for (int i = 0; i < choices.Length; ++i)
                        {
                            int index = i;
                            AddLedgerCommand("Preview " + choices[i].Name, () => ChooseMaterial(index));
                        }
                    AddLedgerCommand(_craftWithItem != null || SelectedPackRecipe.Materials != null || SelectedPackRecipe.Recovery != null
                        ? PackRecipeCommitLabel : "Make selected recipe", () => ExecuteCraft(false));
                }
                else
                {
                    AddLedgerCommand("Pick / unpick ingredient", ToggleCraftPickUnderCursor);
                    AddLedgerCommand("Craft one", () => ExecuteCraft(false));
                    if (_atStation && _craftBatchMax > 1) AddLedgerCommand("Craft batch", () => ExecuteCraft(true));
                }
                AddLedgerCommand("Forge", () => SwitchCraftingMode(CraftingMode.Forge));
                AddLedgerCommand("Brew", () => SwitchCraftingMode(CraftingMode.Brew));
                AddLedgerCommand("Recipes", () => SwitchCraftingMode(CraftingMode.Recipes));
                if (!recipes) AddLedgerCommand("Clear picks", ClearCraftPicks);
            }
            else if (_panel == PANEL_TINKERING)
            {
                AddLedgerCommand("Use selected recipe", () => ActivateLedgerHit(new LedgerHit { Kind = LedgerHitKind.CraftCommit }));
                AddLedgerCommand("Build", () => ActivateLedgerHit(new LedgerHit { Kind = LedgerHitKind.TinkerMode, Index = 0 }));
                AddLedgerCommand("Modify", () => ActivateLedgerHit(new LedgerHit { Kind = LedgerHitKind.TinkerMode, Index = 1 }));
            }
            else if (_panel == PANEL_ABILITIES)
            {
                AddLedgerCommand("Assign grimoire", () => OpenGrimoirePicker(_abilitiesCursorSlot));
                AddLedgerCommand("Clear slot", () => { GetAbilitiesPart()?.AssignAbilityToSlot(Guid.Empty, _abilitiesCursorSlot); Render(); });
            }
            else if (_panel == PANEL_EQUIPMENT)
            {
                AddLedgerCommand(_equipmentGearFocus ? "Browse body slots" : "Browse available gear", () =>
                { _equipmentGearFocus = !_equipmentGearFocus; Render(); });
                AddLedgerCommand(_equipmentFitsOnly ? "Show all available gear" : "Show only fits for selected slot", ToggleEquipmentGearFilter);
                if (_equipmentGearFocus && _equipmentGearItem != null)
                    AddLedgerCommand("Place selected gear", ActivateEquipmentGear);
                AddLedgerCommand("Choose equipment", () =>
                { if (_equipSlots != null && _equipCursorIndex >= 0 && _equipCursorIndex < _equipSlots.Count) OpenEquipPopup(_equipSlots[_equipCursorIndex]); });
                var selectedSlot = CurrentEquipmentSlot;
                if (selectedSlot?.EquippedItem != null)
                    AddLedgerCommand($"Unequip {selectedSlot.BodyPartName} - {GearTime}", () =>
                    {
                        UnequipEquipmentSlot(selectedSlot);
                        Rebuild(); Render();
                    });
            }
            else AddLedgerCommand("Item actions", () => ActivatePackRow(_cursorIndex, browseContents: false));
            if (_panel != PANEL_TOOLS && (_panel != PANEL_ABILITIES || GetAbilitiesPart()?.GetAbilityBySlot(_abilitiesCursorSlot) != null))
                AddLedgerCommand("Full details", () => _ledgerDetailsRequested = true);
            AddLedgerCommand("Character status", () => _ledgerStatusRequested = true);
            if (DensePack)
            {
                AddLedgerCommand(NativeGamepadInput.ShowHints ? "Tools" : "Tools (U)", SwitchToTools);
                AddLedgerCommand("Choose category", OpenCategoryChooser);
                AddLedgerCommand("Sort items", OpenSortChooser);
                AddLedgerCommand(_inventoryUngrouped ? "Group matching items" : "Show individual items", ToggleInventoryGrouping);
                AddLedgerCommand("Larger text", () => ChangeDenseTextScale(1));
                AddLedgerCommand("Smaller text", () => ChangeDenseTextScale(-1));
            }
            AddLedgerCommand("Close inventory", Close);
            _ledgerCommandsOpen = true; Render();
        }
        void AddLedgerCommand(string label, Action run, Entity item = null, string hint = null)
            => _ledgerCommands.Add(new LedgerCommand { Label = label, Run = run, Item = item, Hint = hint });
        void ExecuteLedgerCommand(int index)
        {
            if (index < 0 || index >= _ledgerCommands.Count) return;
            var action = _ledgerCommands[index].Run; _ledgerCommandsOpen = false;
            action?.Invoke(); if (_isOpen) Render();
        }
        bool HandleLedgerCommandsInput()
        {
            if (!_ledgerCommandsOpen) return false;
            if (InputHelper.GetKeyDown(KeyCode.Escape)) { CancelLedgerCommands(); Render(); }
            else if (_dropAmountItem != null && InputHelper.TryAdjustQuantity(_dropAmountLimit, ref _dropAmount, ref _dropAmountTyped))
                ShowDropAmount();
            else if (InputHelper.GetKeyDown(KeyCode.UpArrow)) { MoveLedgerSelection(-1); Render(); }
            else if (InputHelper.GetKeyDown(KeyCode.DownArrow)) { MoveLedgerSelection(1); Render(); }
            else if (InputHelper.GetKeyDown(KeyCode.Return)) ExecuteLedgerCommand(_ledgerCommandIndex);
            return true;
        }

        void RenderLedgerPopup()
        {
            if (!LedgerHasPopup || _loadoutNameEditing) return;
            // Opaque modal wins every hit; the underlying pack cannot be activated.
            _ledgerHits.Clear();
            LBox(new Rect(0, 0, DensePack ? _denseLayout.Width : 1280, DensePack ? _denseLayout.Height : 800), new Color(0, 0, 0, .8f));
            if (DensePack)
            {
                _ledgerPaintScale = Mathf.Min(1, _denseLayout.Width / 1280, _denseLayout.Height / 800);
                _ledgerPaintOffset = new Vector2((_denseLayout.Width - 1280 * _ledgerPaintScale) / 2, (_denseLayout.Height - 800 * _ledgerPaintScale) / 2);
            }
            if (_site != null) { RenderSite(); return; }
            bool equipmentPlacement = !_ledgerCommandsOpen && _itemActionPopup?.AutomaticPlacement != null;
            const float x = 250, width = 780, height = 556;
            float y = equipmentPlacement ? (800 - height) / 2 : 142;
            _ledgerModalBounds = LedgerPaintRect(new Rect(x, y, width, height));
            LFrame(new Rect(x, y, width, height), LGold, LPanel);
            if (StorageLabelEditorOpen)
            {
                RenderStorageLabelEditor();
                return;
            }
            string title = "ITEM ACTIONS", owner = "", groupScope = "";
            int count = 0, cursor = 0;
            Func<int, string> label = null;
            Func<int, string> hint = null;
            Func<int, Entity> item = null;
            if (_ledgerCommandsOpen)
            {
                title = _ledgerCommandTitle; count = _ledgerCommands.Count; cursor = _ledgerCommandIndex;
                if (_dropAmountItem != null) owner = "Type an amount or use left and right. A selects all.";
                label = i => _ledgerCommands[i].Label;
                hint = i => _ledgerCommands[i].Hint;
                item = i => _ledgerCommands[i].Item;
            }
            else if (_displaceConfirm != null)
            {
                title = _displaceConfirm.PlacementChanged ? "EQUIPMENT CHANGED" : "REPLACE EQUIPMENT?";
                owner = _displaceConfirm.ItemToEquip.GetDisplayName();
                var placement = _displaceConfirm.EquipmentPlacement;
                if (placement?.ClaimedParts.Count > 0 && placement.ClaimedParts[0].Type == "Hand")
                    owner += "  /  " + HandDestination(placement, placement.ClaimedParts[0].GetDisplayName());
                LLabel(new Rect(x + 24, y + 134, width - 48, 24), "Will unequip:", LMuted);
                int line = 0;
                foreach (var displacement in _displaceConfirm.Displacements)
                {
                    if (line == 8) break;
                    string consequence = displacement.BodyPart.GetDisplayName() + ": " + displacement.Item.GetDisplayName();
                    LLabel(new Rect(x + 24, y + 170 + line++ * 26, width - 48, 24), SkillScreenText.Fit(consequence, 72, 1), LInk);
                }
                if (_displaceConfirm.Displacements.Count > 8) LLabel(new Rect(x + 24, y + 386, width - 48, 24), "+ " + (_displaceConfirm.Displacements.Count - 8) + " slots - " + (NativeGamepadInput.ShowHints ? "LT+RT" : "F1") + " for all replacements", LMuted, 18);
                LedgerChoiceButton(new Rect(x + 24, y + 424, 350, 40), "Replace", LedgerHitKind.DisplaceYes, _displaceConfirm.CursorOnYes);
                LedgerChoiceButton(new Rect(x + 406, y + 424, 350, 40), "Keep current", LedgerHitKind.DisplaceNo, !_displaceConfirm.CursorOnYes);
            }
            else if (_equipPopup != null)
            {
                title = "CHOOSE EQUIPMENT"; owner = _equipPopup.TargetSlot.BodyPartName;
                count = _equipPopup.TotalRows; cursor = _equipPopup.CursorIndex;
                item = i => _equipPopup.HasRemoveOption && i == 0 ? null
                    : _equipPopup.Items[i - (_equipPopup.HasRemoveOption ? 1 : 0)];
                label = i => _equipPopup.HasRemoveOption && i == 0 ? "Remove current equipment"
                    : _equipPopup.Items[i - (_equipPopup.HasRemoveOption ? 1 : 0)].GetDisplayName();
            }
            else if (_itemActionPopup != null)
            {
                owner = _itemActionPopup.Item.GetDisplayName();
                groupScope = GroupActionScope(_itemActionPopup.Item);
                if (_itemActionPopup.InBodyPartPicker)
                {
                    title = "EQUIP TO BODY PART"; count = _itemActionPopup.BodyParts?.Count ?? 0; cursor = _itemActionPopup.BodyPartCursor;
                    var destinations = _itemActionPopup.BodyParts?.Select(part =>
                        ManualDestination(part, _itemActionPopup.Item)).ToArray();
                    label = i => destinations[i];
                }
                else
                {
                    if (equipmentPlacement) title = "PLACE EQUIPMENT";
                    count = _itemActionPopup.Actions.Count;
                    cursor = _itemActionPopup.CursorIndex;
                    label = i => _itemActionPopup.Actions[i].Label;
                    if (!equipmentPlacement)
                        hint = i => _itemActionPopup.Actions[i].Preview;
                    item = i => _itemActionPopup.Actions[i].Container;
                }
            }
            else if (_modTargetPopup != null)
            {
                title = "MODIFICATION TARGET"; owner = _modTargetPopup.Recipe.DisplayName;
                count = _modTargetPopup.TotalRows; cursor = _modTargetPopup.CursorIndex;
                item = i => _modTargetPopup.Targets[i];
                label = i => _modTargetPopup.Targets[i].GetDisplayName();
            }
            else if (_grimoirePicker != null)
            {
                title = "ASSIGN GRIMOIRE"; owner = "Hotbar slot " + ((_grimoirePicker.TargetSlot + 1) % 10);
                count = _grimoirePicker.Grimoires.Count; cursor = _grimoirePicker.CursorIndex;
                label = i => _grimoirePicker.Grimoires[i].DisplayName;
            }
            bool gearChoice = !_ledgerCommandsOpen && (_displaceConfirm != null
                || _equipPopup?.TotalRows > 0 || _itemActionPopup?.InBodyPartPicker == true && count > 0
                || equipmentPlacement && _itemActionPopup.AutomaticPlacement.IsValid);
            LLabel(new Rect(x + 24, y + 22, width - (gearChoice ? 160 : 48), 30), title, LGold, 26);
            if (gearChoice) LLabel(new Rect(x + width - 120, y + 24, 96, 24), GearTime, LInk, 20);
            if (groupScope.Length > 0)
            {
                LLabel(new Rect(x + 24, y + 64, width - 48, 24), SkillScreenText.Fit(groupScope, 81, 1), LGold, 18);
                LLabel(new Rect(x + 24, y + 90, width - 48, 26), SkillScreenText.Fit(owner, 73, 1), LInk);
            }
            else LLabel(new Rect(x + 24, y + 64, width - 48, 52), SkillScreenText.Fit(owner, 73, 2), LInk);
            LBox(new Rect(x + 24, y + 122, width - 48, 1), LBorder);
            if (_displaceConfirm == null)
            {
                Func<int, string> rowLabel = i =>
                {
                    int shortcut = _equipPopup != null ? i - (_equipPopup.HasRemoveOption ? 1 : 0) : i;
                    char letter = MenuShortcutMap.InventoryPopup(shortcut, _grimoirePicker != null);
                    string prefix = NativeGamepadInput.ShowHints || _ledgerCommandsOpen || letter == '\0' ? "" : letter + ") ";
                    return prefix + label(i);
                };
                // Reserve the same space as the cursor moves between choices.
                bool hasPreview = false;
                for (int i = 0; i < count; i++)
                    if (SkillScreenText.Wrap(hint?.Invoke(i), 73).Count > 1
                        || SkillScreenText.Wrap(rowLabel(i), InventoryIconSettings.Enabled && item?.Invoke(i) != null ? 69 : 72).Count > 1)
                    { hasPreview = true; break; }
                int capacity = hasPreview ? 6 : 9;
                int start = Mathf.Clamp(cursor - capacity + 1, 0, Mathf.Max(0, count - capacity));
                for (int i = start; i < Mathf.Min(count, start + capacity); i++)
                {
                    var rect = new Rect(x + 16, y + 134 + (i - start) * 34, width - 32, 32);
                    bool selected = i == cursor;
                    if (selected) { LBox(rect, LSelected); LBox(new Rect(rect.x, rect.y, 3, rect.height), LGold); }
                    var nameBounds = new Rect(rect.x + 10, rect.y + 6, rect.width - 20, 22);
                    var name = DrawItemRowIcon(nameBounds, item?.Invoke(i));
                    LLabel(name, SkillScreenText.Fit(rowLabel(i), name.width < nameBounds.width ? 69 : 72, 1), selected ? LGold : LInk);
                    LHit(rect, LedgerHitKind.PopupRow, i);
                }
                if (count == 0) LLabel(new Rect(x + 24, y + 148, width - 48, 72), SkillScreenText.Fit(_modTargetPopup?.EmptyReason ?? "No available choices.", 73, 3), LMuted);
                if (count > capacity) LLabel(new Rect(x + 24, y + (hasPreview ? 340 : 444), width - 48, 22), (start + 1) + "-" + Mathf.Min(count, start + capacity) + " / " + count + " choices - scroll to continue", LMuted, 18);
                string selectedHint = cursor >= 0 && cursor < count ? hint?.Invoke(cursor) : null;
                if (!hasPreview && !string.IsNullOrWhiteSpace(selectedHint))
                    LLabel(new Rect(x + 24, y + 467, width - 48, 22), SkillScreenText.Fit(selectedHint, 73, 1), LInk);
                if (hasPreview && cursor >= 0 && cursor < count)
                {
                    LBox(new Rect(x + 24, y + 368, width - 48, 1), LBorder);
                    string detail = selectedHint;
                    string preview = label(cursor);
                    if (!string.IsNullOrWhiteSpace(detail))
                    {
                        bool clipped = SkillScreenText.Wrap(rowLabel(cursor),
                            InventoryIconSettings.Enabled && item?.Invoke(cursor) != null ? 69 : 72).Count > 1;
                        if (clipped)
                        {
                            // Keep the remedy readable even if a lengthy item name also wraps.
                            bool blocked = !_ledgerCommandsOpen && _itemActionPopup != null
                                && !_itemActionPopup.InBodyPartPicker && _itemActionPopup.Actions[cursor].IsDisabled;
                            int titleLimit = blocked ? Mathf.Max(1, 5 - SkillScreenText.Wrap(detail, 73).Count) : 4;
                            int labelLines = Mathf.Min(titleLimit, SkillScreenText.Wrap(preview, 73).Count);
                            preview = SkillScreenText.Fit(preview, 73, labelLines) + "\n"
                                + SkillScreenText.Fit(detail, 73, 5 - labelLines);
                        }
                        else preview = detail;
                    }
                    int maxLines = string.IsNullOrWhiteSpace(detail) ? 4 : 5;
                    LLabel(new Rect(x + 24, y + 372, width - 48, 116), SkillScreenText.Fit(preview, 73, maxLines), LInk);
                }
            }
            if (equipmentPlacement && _displaceConfirm == null && !_itemActionPopup.InBodyPartPicker)
                RenderAutomaticEquipmentPreview(x, y, width);
            LedgerChoiceButton(new Rect(x + 24, y + 492, 162, 40), NativeGamepadInput.ShowHints ? "B  Back" : "Esc  Back", LedgerHitKind.Cancel, false);
            bool candidateDetails = _grimoirePicker != null && count > 0;
            string controls = NativeGamepadInput.ShowHints
                ? (candidateDetails ? "D-pad: browse  A: select  LT+RT: candidate details" : "D-pad: browse   A: select")
                : (candidateDetails ? "Arrows: browse  Enter: select  F1: candidate details" : "Arrows: browse   Enter: select");
            if (!_ledgerCommandsOpen && _itemActionPopup is { InBodyPartPicker: false } popup
                && cursor >= 0 && cursor < popup.Actions.Count)
            {
                var command = popup.Actions[cursor].Command;
                string detail = FieldBindingActions.IsCommand(command) ? "binding details"
                    : ProofingCoatActions.IsCommand(command) ? "coat details" : null;
                if (detail != null)
                    controls = NativeGamepadInput.ShowHints
                        ? "D-pad: browse  A: select  LT+RT: " + detail
                        : "Arrows: browse  Enter: select  F1: " + detail;
            }
            LLabel(new Rect(x + 210, y + 502, width - 234, 24), controls, LMuted, 18);
        }

        private void RenderAutomaticEquipmentPreview(float x, float y, float width)
        {
            var plan = _itemActionPopup.AutomaticPlacement;
            var header = new Rect(x + 24, y + 225, width - 48, 24);
            LBox(new Rect(header.x, header.y - 8, header.width, 1), LBorder);
            LLabel(header, "AUTOMATIC PLACEMENT", LGold, 18);
            if (!plan.IsValid)
            {
                LLabel(new Rect(header.x, y + 258, header.width, 66), SkillScreenText.Fit(plan.FailureReason, 72, 3), LMuted);
                return;
            }

            string slots = string.Join(", ", plan.ClaimedParts.Select(part => part.GetDisplayName()));
            LLabel(new Rect(header.x, y + 258, header.width, 24), SkillScreenText.Fit("Equip to " + HandDestination(plan, slots), 72, 1), LInk);
            LLabel(new Rect(header.x, y + 289, header.width, 22), plan.Displacements.Count == 0 ? "No equipment will be removed." : "Will unequip:", LMuted, 18);
            for (int i = 0; i < Math.Min(6, plan.Displacements.Count); i++)
            {
                var entry = plan.Displacements[i];
                string line = entry.BodyPart.GetDisplayName() + ": " + entry.Item.GetDisplayName();
                LLabel(new Rect(header.x, y + 314 + i * 23, header.width, 22), SkillScreenText.Fit(line, 72, 1), LInk, 18);
            }
            if (plan.Displacements.Count > 6 || plan.Displacements.Any(entry =>
                entry.BodyPart.GetDisplayName().Length + entry.Item.GetDisplayName().Length + 2 > 72))
                LLabel(new Rect(header.x, y + 456, header.width, 22),
                    NativeGamepadInput.ShowHints ? "LT+RT for all replacements" : "F1 for all replacements", LMuted, 18);
        }

        void LedgerChoiceButton(Rect rect, string text, LedgerHitKind kind, bool selected)
        {
            LFrame(rect, selected ? LGold : LBorder, selected ? LSelected : LPanel);
            LLabel(new Rect(rect.x + 12, rect.y + 10, rect.width - 24, 22), text, selected ? LGold : LInk);
            LHit(rect, kind);
        }
    }
}
