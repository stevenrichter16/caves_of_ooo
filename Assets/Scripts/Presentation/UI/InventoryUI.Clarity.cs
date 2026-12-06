using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Planning;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public partial class InventoryUI
    {
        private string _inventoryQuery = "";
        private bool _inventorySearchActive;
        private Entity _searchReturnItem;
        public bool IsSearching => _inventorySearchActive || _loadoutNameEditing || StorageLabelEditorOpen;
        public string SearchQuery => _inventoryQuery;
        public void HideForDecisionReader() { SetLedgerVisible(false); }
        public void RestoreAfterDecisionReader() { if (_isOpen) { SetLedgerVisible(true); Rebuild(); ClampCursor(); Render(); } }
        public string SelectedDecisionDetails() => BuildSelectedDecisionDetails(out _);

        /// <summary>Preserves the selected decision prose while borrowing current examine
        /// metadata for a single owned item. Composite previews remain neutral. An invalidated
        /// item returns neither a document nor stale fallback text.</summary>
        public AnnouncementDocument SelectedDecisionPresentation(out string text, bool includeAllDetails = false, bool equipmentOverviewOnly = false)
        {
            var viewer = PlayerEntity;
            var zone = CurrentZone;
            text = BuildSelectedDecisionSnapshot(out var subject, out var sections, equipmentOverviewOnly);
            if (string.IsNullOrWhiteSpace(text) || subject == null) return null;
            var identity = sections == null ? ExamineDocumentBuilder.BuildInventory(subject, viewer)
                : ExamineDocumentBuilder.BuildInventorySnapshot(subject, viewer, sections);
            if (identity == null || !_isOpen || _inventorySearchActive
                || PlayerEntity != viewer || CurrentZone != zone)
            {
                text = null;
                return null;
            }
            var visibleSections = sections != null ? identity.Sections : identity.Sections
                .Where(section => section.Heading == RepairExamine.Heading)
                .Append(new AnnouncementSection("Decision details", text)).ToArray();
            var repair = visibleSections.FirstOrDefault(section => section.Heading == RepairExamine.Heading);
            if (repair != null && text.IndexOf(repair.Heading.ToUpperInvariant() + "\n", StringComparison.Ordinal) < 0)
                text = repair.Heading.ToUpperInvariant() + "\n" + repair.Text + "\n\n" + text;
            if (includeAllDetails && identity.HasDetails)
                visibleSections = visibleSections.Select(section => section.DetailsOnly
                    ? new AnnouncementSection(section.Heading, section.Text, section.Tone) : section).ToArray();
            var facts = repair == null ? identity.Facts : identity.Facts.Where(fact => fact.Label != "Repair");
            return new AnnouncementDocument(identity.Title, identity.Kind,
                visibleSections, facts,
                identity.BlueprintName, identity.Glyph, identity.GlyphColor,
                identity.Subject, identity.SubjectZone, identity.SubjectCell, identity.SubjectViewer);
        }

        private string BuildSelectedDecisionDetails(out Entity subject)
            => BuildSelectedDecisionSnapshot(out subject, out _);

        private string BuildSelectedDecisionSnapshot(out Entity subject, out IReadOnlyList<AnnouncementSection> sections, bool equipmentOverviewOnly = false)
        {
            sections = null;
            subject = null;
            if (!_isOpen || _inventorySearchActive) return null;
            if (_panel == PANEL_LOADOUTS && !_loadoutNameEditing) return DescribeSelectedLoadout();
            if (_displaceConfirm != null)
            {
                var pending = _displaceConfirm;
                var candidate = pending.ItemToEquip;
                var body = PlayerEntity?.GetPart<Body>();
                var render = candidate?.GetPart<RenderPart>();
                if (!InventoryDecisionDetails.Owned(PlayerEntity, candidate)
                    || body?.ParentEntity != PlayerEntity || render?.ParentEntity != candidate || !render.Visible
                    || candidate.GetPart<EquippablePart>()?.ParentEntity != candidate
                    || pending.Displacements == null || pending.Displacements.Count == 0) return null;
                // This is a multi-owner preview, not the candidate item's portrait.
                // Revalidate the exact captured consequences without executing equip.
                var plan = EquipmentPlanner.Build(PlayerEntity, candidate, pending.TargetPart);
                if (!plan.IsValid || pending.EquipmentPlacement != null && !MatchesPlacement(pending.EquipmentPlacement, plan)) return null;
                var current = plan.Displacements;
                if (current.Count != pending.Displacements.Count) return null;
                foreach (var displacement in current)
                {
                    var part = displacement.BodyPart; var item = displacement.Item;
                    var itemRender = item?.GetPart<RenderPart>();
                    if (part == null || part.ParentBody != body || part._Equipped != item
                        || !InventoryDecisionDetails.Owned(PlayerEntity, item)
                        || itemRender?.ParentEntity != item || !itemRender.Visible
                        || !pending.Displacements.Any(saved => ReferenceEquals(saved.Item, item)
                            && ReferenceEquals(saved.BodyPart, part))) return null;
                }
                string role = EquipmentComparisonService.PlacementMeleeDetails(plan);
                return "Equip " + candidate.GetDisplayName() + "?" + (role == null ? "" : "\n\n" + role) + "\n\nWill unequip:\n"
                    + string.Join("\n", current.Select(displacement => displacement.BodyPart.GetDisplayName()
                        + ": " + displacement.Item.GetDisplayName()))
                    + "\n\nChoose Replace to confirm, or Keep current to cancel.";
            }
            if (_grimoirePicker != null)
            {
                int index = _grimoirePicker.CursorIndex;
                if (index < 0 || index >= _grimoirePicker.Grimoires.Count) return null;
                var candidate = _grimoirePicker.Grimoires[index];
                var abilities = GetAbilitiesPart();
                // Picker entries are snapshots. Only describe the same learned power
                // still owned by this character; ability prose has no item portrait.
                if (candidate == null || abilities == null
                    || !ReferenceEquals(abilities.GetAbility(candidate.ID), candidate)
                    || !abilities.AbilityList.Contains(candidate)
                    || !GrimoireTooltipData.TryGet(candidate.SourcePowerClass, out var tooltip)) return null;
                return tooltip.DisplayName + "\n\n" + tooltip.Flavor + "\n\n" + tooltip.Mechanics
                    + "\n" + tooltip.Signature + "\n\nCooldown remaining: " + candidate.CooldownRemaining;
            }
            if (_itemActionPopup != null)
            {
                var item = _itemActionPopup.Item;
                if (!InventoryDecisionDetails.Owned(PlayerEntity, item)) return null;
                if (_itemActionPopup.AutomaticPlacement is { IsValid: true } placement && !_itemActionPopup.InBodyPartPicker)
                {
                    var current = EquipmentPlanner.Build(PlayerEntity, item);
                    if (placement.Actor != PlayerEntity || placement.Item != item || !MatchesPlacement(placement, current)) return null;
                    return FullPlacementText(current, "Automatic placement");
                }
                if (_itemActionPopup.InBodyPartPicker && item.HasPart<MeleeWeaponPart>())
                {
                    int index = _itemActionPopup.BodyPartCursor;
                    var parts = _itemActionPopup.BodyParts;
                    if (parts == null || index < 0 || index >= parts.Count) return null;
                    var manual = EquipmentPlanner.Build(PlayerEntity, item, parts[index]);
                    return manual.IsValid ? FullPlacementText(manual, "Selected placement") : null;
                }
                if (_itemActionPopup.CursorIndex >= 0 && _itemActionPopup.CursorIndex < _itemActionPopup.Actions.Count)
                {
                    var action = _itemActionPopup.Actions[_itemActionPopup.CursorIndex];
                    if (CompanionCareActions.IsCommand(action.Command))
                    {
                        subject = item;
                        return CompanionCareActions.DescribeSelection(PlayerEntity, item, CurrentZone, action.Command);
                    }
                    if (action.Command == "put_container") return InventoryDecisionDetails.Container(PlayerEntity, CurrentZone, action.Container, item);
                    if (FieldBindingActions.IsCommand(action.Command))
                    {
                        subject = item;
                        return item.GetDisplayName() + "\n\n"
                            + (FieldBindingActions.DescribeSelection(PlayerEntity, item, CurrentZone, action.Command)
                                ?? "This binding choice has changed. Reopen the item menu.");
                    }
                    if (ProofingCoatActions.IsCommand(action.Command))
                    {
                        subject = item;
                        return ProofingCoatActions.DescribeSelection(PlayerEntity, item, CurrentZone, action.Command)
                            ?? "This coat choice has changed. Reopen the item menu.";
                    }
                    if (action.Command == "disassemble")
                    {
                        subject = item;
                        return item.GetDisplayName() + "\n\n" + InventoryDecisionDetails.Disassembly(PlayerEntity, item);
                    }
                }
                subject = item;
                return DetailsForItemSnapshot(item, out sections);
            }
            if (_modTargetPopup != null && _modTargetPopup.CursorIndex >= 0 && _modTargetPopup.CursorIndex < _modTargetPopup.Targets.Count)
            {
                var item = _modTargetPopup.Targets[_modTargetPopup.CursorIndex];
                subject = item;
                return InventoryDecisionDetails.Owned(PlayerEntity, item) ? InventoryDecisionDetails.Modification(item, _modTargetPopup.Recipe) : null;
            }
            if (_equipPopup != null && _equipPopup.CursorItemIndex >= 0 && _equipPopup.CursorItemIndex < _equipPopup.Items.Count)
            {
                subject = _equipPopup.Items[_equipPopup.CursorItemIndex];
                return DetailsForItemSnapshot(subject, out sections);
            }
            if (_panel == PANEL_ABILITIES)
            {
                var ability = GetAbilitiesPart()?.GetAbilityBySlot(_abilitiesCursorSlot);
                return ability == null ? null : AbilityDetailsBuilder.BuildForAbility(PlayerEntity, ability.ID);
            }
            if (_panel == PANEL_CRAFTING)
            {
                // Current selection is re-read through the existing pure previews.
                BuildCraftingRows();
                if (_craftingMode == CraftingMode.Recipes) return SelectedPackRecipeDetails();
                string text = _craftingMode == CraftingMode.Forge ? InventoryDecisionDetails.Forge(_forgePreview) : InventoryDecisionDetails.Brew(_brewPreview);
                if (_craftingMode == CraftingMode.Brew && _brewVesselNote != null) text += "\n" + _brewVesselNote;
                IEnumerable<Entity> picks = _craftingMode == CraftingMode.Forge
                    ? new[] { _pickedBlade, _pickedHaft, _pickedBinding, _pickedQuench } : _pickedReagents;
                text += "\n\nSelected inputs: " + string.Join(", ", picks.Where(p => p != null).Select(p => p.GetDisplayName())) + ".";
                text += "\n" + (_atStation ? "At the required station." : "Away from the required station: one result at a time.");
                if (_craftBatchMax > 1) text += " Batch available at station: " + _craftBatchMax + ".";
                return text;
            }
            if (_panel == PANEL_TINKERING)
            {
                var row = GetSelectedTinkeringRow(); if (!row.HasValue) return null;
                var recipe = row.Value.Recipe;
                return recipe.DisplayName + "\n\n" + recipe.Description + "\nCost: " + recipe.Cost
                    + "\nProduces: " + recipe.NumberMade + "\nIngredient: " + (recipe.Ingredient ?? "none")
                    + (row.Value.Affordable ? "\nCurrent prerequisites met; execution rechecks." : "\nMissing current prerequisites; see the recipe list.");
            }
            if (_panel == PANEL_INVENTORY && _cursorIndex >= 0 && _cursorIndex < _rows.Count)
            {
                if (TryGetSelectedStorageChild(out var child))
                {
                    string summary = DescribeStorageChild(child);
                    return summary == null ? null : child.Item.Item.GetDisplayName() + "\n\n" + summary;
                }
                subject = _rows[_cursorIndex].Item?.Item;
                return DetailsForItemSnapshot(subject, out sections);
            }
            if (_panel == PANEL_EQUIPMENT)
            {
                subject = SelectedEquipmentItem;
                return DetailsForItemSnapshot(subject, out sections, equipmentOverviewOnly);
            }
            return null;
        }
        private static string FullPlacementText(EquipPlan plan, string heading)
        {
            string slots = string.Join(", ", plan.ClaimedParts.Select(part => part.GetDisplayName()));
            string role = EquipmentComparisonService.PlacementMeleeDetails(plan);
            if (role == null && plan.Item.HasPart<MeleeWeaponPart>() && plan.ClaimedParts.Any(part => part.Type == "Hand")) return null;
            return plan.Item.GetDisplayName() + "\n\n" + heading + "\nEquip to " + slots
                + (role == null ? "" : "\n" + role) + "\n\n"
                + (plan.Displacements.Count == 0 ? "No equipment will be removed."
                    : "Will unequip:\n" + string.Join("\n", plan.Displacements.Select(entry =>
                        entry.BodyPart.GetDisplayName() + ": " + entry.Item.GetDisplayName())));
        }

        private string DetailsForItemSnapshot(Entity item, out IReadOnlyList<AnnouncementSection> sections, bool equipmentOverviewOnly = false)
        {
            sections = null;
            if (item == null || !InventoryDecisionDetails.Owned(PlayerEntity, item)) return null;
            if (CellStatusReadout.TryFireLines(item, out _, out _))
            {
                var fire = ExamineDocumentBuilder.BuildInventory(item, PlayerEntity);
                if (fire == null) return null;
                sections = fire.Sections;
                return string.Join("\n\n", sections.Select(section => section.Heading + "\n" + section.Text));
            }
            if (item.GetPart<FoodPart>() is { } food)
                return FoodDetailsSnapshot(item, food, out sections);
            if (!item.HasPart<EquippablePart>())
            {
                var inspection = ExamineDocumentBuilder.BuildInventory(item, PlayerEntity);
                if (inspection == null) return null;
                var itemSections = new List<AnnouncementSection>(inspection.Sections);
                string itemHandling = InventoryDecisionDetails.Handling(PlayerEntity, item);
                if (!string.IsNullOrWhiteSpace(itemHandling))
                    itemSections.Add(new AnnouncementSection("Handling", itemHandling, detailsOnly: true));
                if (item.HasPart<TinkerItemPart>() || item.HasPart<MeleeWeaponPart>())
                    itemSections.Add(new AnnouncementSection("Disassembly", InventoryDecisionDetails.Disassembly(PlayerEntity, item), detailsOnly: true));
                sections = itemSections.AsReadOnly();
                return string.Join("\n\n", itemSections.Select(section => section.Heading + "\n" + section.Text));
            }
            // Equipment captures full prose and compact overviews in one validated pass.
            var description = item.GetPart<ExaminablePart>();
            string flavor = description?.GetDescriptionText();
            if (!EquipmentComparisonService.TryDescribeSections(PlayerEntity, item, out var equipment, out _, () =>
            {
                var context = new List<AnnouncementSection>();
                var state = new List<string>();
                string publicState = _state?.Categories.SelectMany(c => c.Items).FirstOrDefault(d => d.Item == item)?.State;
                if (!string.IsNullOrWhiteSpace(publicState)) state.Add("State: " + publicState);
                var effects = item.GetPart<StatusEffectsPart>()?.GetAllEffects();
                if (effects != null)
                    foreach (var effect in effects)
                        if (effect != null && effect.Owner == item && effect.Duration != 0) state.Add(EffectDescriber.Describe(effect));
                // The torch section owns its validated flame/fuel reading. Keep
                // other attached state providers without publishing fuel twice.
                bool torch = item.HasPart<TorchLightPart>();
                StateReader.Collect(item, true, null, null, PlayerEntity, state,
                    part => (!torch || !(part is FuelPart)) && !(part is RepairablePart && RepairExamine.Section(item) != null));
                if (state.Count > 0)
                    context.Add(new AnnouncementSection("Current condition", string.Join("\n", state),
                        AnnouncementTone.Normal, "Condition: see full details."));
                UseGuides.AppendSections(item, null, null, PlayerEntity, context);
                string tacticalUse = ItemTacticalUseDescription.Describe(item);
                if (!string.IsNullOrWhiteSpace(tacticalUse))
                    context.Add(new AnnouncementSection("Field use", tacticalUse, detailsOnly: torch));
                return context.AsReadOnly();
            }, factsOnly: equipmentOverviewOnly)) return null;
            var captured = new List<AnnouncementSection>(equipment);
            string handling = InventoryDecisionDetails.Handling(PlayerEntity, item);
            if (!string.IsNullOrWhiteSpace(handling))
                captured.Add(new AnnouncementSection("Handling", handling, AnnouncementTone.Normal,
                    "Carrying and throwing: see full details."));
            string disassembly = InventoryDecisionDetails.Disassembly(PlayerEntity, item);
            if (!string.IsNullOrWhiteSpace(disassembly))
                captured.Add(new AnnouncementSection("Disassembly", disassembly, AnnouncementTone.Normal, ""));
            if (!string.IsNullOrWhiteSpace(flavor))
                captured.Add(new AnnouncementSection("About this item", flavor.Trim(), AnnouncementTone.Muted, ""));
            if (!InventoryDecisionDetails.Owned(PlayerEntity, item)
                || !ReferenceEquals(description, item.GetPart<ExaminablePart>())) return null;
            sections = captured.AsReadOnly();
            return string.Join("\n\n", captured.Select(section => section.Heading + "\n" + section.Text));
        }

        private string FoodDetailsSnapshot(Entity item, FoodPart food, out IReadOnlyList<AnnouncementSection> sections)
        {
            sections = null;
            var viewer = PlayerEntity;
            var description = item.GetPart<ExaminablePart>();
            if (food.ParentEntity != item) return null;
            var context = InventoryDecisionDetails.FoodContext(viewer, food);
            var snapshot = new List<AnnouncementSection>
            {
                new AnnouncementSection("Decision details", InventoryDecisionDetails.FoodOverview(food, context.MealChange))
            };
            if (item.GetPart<CookablePart>()?.ParentEntity == item)
                UseGuides.AppendSections(item, null, null, viewer, snapshot, includeReadinessInOverview: true);

            string state = _state?.Categories.SelectMany(c => c.Items).FirstOrDefault(d => d.Item == item)?.State;
            if (!string.IsNullOrWhiteSpace(state))
                snapshot.Add(new AnnouncementSection("Current condition", state));
            if (!string.IsNullOrWhiteSpace(context.Details))
                snapshot.Add(new AnnouncementSection("Health and meals", context.Details, detailsOnly: true));
            string handling = InventoryDecisionDetails.Handling(viewer, item);
            if (!string.IsNullOrWhiteSpace(handling))
                snapshot.Add(new AnnouncementSection("Handling", handling, detailsOnly: true));
            string flavor = description?.GetDescriptionText();
            if (!string.IsNullOrWhiteSpace(flavor))
                snapshot.Add(new AnnouncementSection("Description", flavor.Trim(), detailsOnly: true));
            if (PlayerEntity != viewer || !InventoryDecisionDetails.Owned(viewer, item)
                || !ReferenceEquals(food, item.GetPart<FoodPart>())
                || !ReferenceEquals(description, item.GetPart<ExaminablePart>())) return null;
            sections = snapshot.AsReadOnly();
            return string.Join("\n\n", snapshot.Select(section => section.Heading + "\n" + section.Text));
        }
        private void BeginInventorySearch()
        {
            _panel = PANEL_INVENTORY; _inventorySearchActive = true;
            _searchReturnItem = _cursorIndex >= 0 && _cursorIndex < _rows.Count ? _rows[_cursorIndex].Item?.Item : null;
            Render();
        }
        private void SetInventoryQuery(string query)
        {
            var selected = _cursorIndex >= 0 && _cursorIndex < _rows.Count ? _rows[_cursorIndex].Item?.Item : null;
            if (string.IsNullOrEmpty(query) && !string.IsNullOrEmpty(_inventoryQuery) && _searchReturnItem != null) selected = _searchReturnItem;
            int oldOrdinal = DenseOrdinal;
            _inventoryQuery = query ?? "";
            if (_state == null) Rebuild(); else RebuildInventoryRows(selected, oldOrdinal);
            int row = _rows.FindIndex(r => r.Item?.Item == selected && selected != null);
            _cursorIndex = row >= 0 ? row : _rows.FindIndex(r => r.Item != null);
            if (_cursorIndex < 0) _cursorIndex = 0;
            _scrollOffset = 0; ClampCursor(); Render();
        }
        private void HandleInventorySearchInput()
        {
            if (InputHelper.GetKeyDown(KeyCode.Escape))
            {
                _inventorySearchActive = false; SetInventoryQuery("");
                int row = _rows.FindIndex(r => _searchReturnItem != null && r.Item?.Item == _searchReturnItem);
                if (row >= 0) { _cursorIndex = row; ClampCursor(); } Render(); return;
            }
            if (InputHelper.GetKeyDown(KeyCode.Return)) { _inventorySearchActive = false; Render(); return; }
            if (InputHelper.GetKeyDown(KeyCode.Backspace)) { if (_inventoryQuery.Length > 0) SetInventoryQuery(_inventoryQuery.Substring(0, _inventoryQuery.Length - 1)); return; }
            if (_inventoryQuery.Length >= 48) return;
            for (int i = 0; i < 26; i++) if (InputHelper.GetKeyDown(KeyCode.A + i)) { SetInventoryQuery(_inventoryQuery + (char)('a' + i)); return; }
            for (int i = 0; i < 10; i++) if (InputHelper.GetKeyDown(KeyCode.Alpha0 + i)) { SetInventoryQuery(_inventoryQuery + (char)('0' + i)); return; }
            if (InputHelper.GetKeyDown(KeyCode.Space)) SetInventoryQuery(_inventoryQuery + " ");
            else if (InputHelper.GetKeyDown(KeyCode.Minus)) SetInventoryQuery(_inventoryQuery + "-");
            else if (InputHelper.GetKeyDown(KeyCode.Quote)) SetInventoryQuery(_inventoryQuery + "'");
        }
    }
}
