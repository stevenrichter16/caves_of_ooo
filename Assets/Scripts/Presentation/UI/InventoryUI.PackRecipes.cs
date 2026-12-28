using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public partial class InventoryUI
    {
        private bool _pendingPackRecipeTurn;
        private readonly HashSet<PackRecipeCategory> _openRecipeSections = new HashSet<PackRecipeCategory>();
        private readonly HashSet<string> _boxRecipes = new(StringComparer.Ordinal);

        internal bool ConsumePendingPackRecipeTurn()
        {
            bool pending = _pendingPackRecipeTurn;
            _pendingPackRecipeTurn = false;
            return pending;
        }

        private Entity _craftWithItem;
        private Entity _craftWithOutput;
        private StoredIngredient _storedCraft;

        private void ClearIngredientFocus()
        {
            _materialSelections.Clear();
            _craftWithItem = _craftWithOutput = null;
            _storedCraft = null;
        }

        private readonly HashSet<PackRecipeCategory> _ingredientSections = new();
        private HashSet<PackRecipeCategory> RecipeSections => _craftWithItem == null ? _openRecipeSections : _ingredientSections;

        private bool CanCraftWith(Entity item) => item != null && PlayerEntity != null
            && WorldResourceActions.Carried(PlayerEntity, item, single: false)
            && PlayerEntity.GetPart<InventoryPart>().CanConsumeOne(item) && AllowedCraftMaterial(item);

        private static bool AllowedCraftMaterial(Entity item) => LooseStock.IsFree(item)
            && !item.HasPart<RentalPart>() && !item.HasTag("Rentable")
            && item.GetPart<ReserveYieldPart>()?.Released != false && !CraftingMarkPart.IsMarked(item);

        private IEnumerable<InventoryAction> IngredientRecipes(Entity item) =>
            PackRecipeRequirements.ForIngredient(EntityFactory, PlayerEntity, item);

        private void BeginCraftWith(Entity item, StoredIngredient stored = null)
        {
            _itemActionPopup = null;
            if (!(stored?.Current(this) ?? CanCraftWith(item)))
            {
                SetActionFailure("Those supplies changed. Choose the item again.");
                Rebuild();
                Render();
                return;
            }
            _materialSelections.Clear();
            _storedCraft = stored;
            _craftWithItem = item;
            _craftWithOutput = null;
            _ingredientSections.UnionWith((PackRecipeCategory[])Enum.GetValues(typeof(PackRecipeCategory)));
            _panel = PANEL_CRAFTING;
            _craftingMode = CraftingMode.Recipes;
            _craftCursorIndex = _craftScrollOffset = 0;
            ClearActionStatus();
            Rebuild();
            _craftCursorIndex = Math.Max(0, _craftRows.FindIndex(row => row.RecipeAction != null));
            ClampCraftCursor();
            Render();
        }

        private void ReturnFromCraftWith()
        {
            var input = _craftWithItem;
            var output = _craftWithOutput;
            ClearIngredientFocus();
            _panel = PANEL_INVENTORY;
            ClearActionStatus();
            if (output != null && PlayerEntity.GetPart<InventoryPart>()?.Contains(output) == true)
            {
                // An ingredient search ("clay") can hide its last unit's
                // product ("steam condenser"). Reveal the actual recipient.
                _inventoryQuery = _inventoryCategory = "";
                _searchReturnItem = _categoryReturnItem = null;
                RebuildSelecting(output);
                SetActionSuccess("In your pack: " + StorageLabels.ChoiceName(output));
            }
            else RebuildSelecting(input);
            Render();
        }

        private bool UsesFocus(Entity owner, InventoryAction action)
        {
            if (!CanCraftWith(owner) || !MaterialProcessActions.CanSpendExtras(owner, action.Command, CanCraftWith)) return false;
            if (action.RecipePartner != null && !CanCraftWith(action.RecipePartner)) return false;
            if (action.Name == "LoadSpringTrap" && !action.IsDisabled
                && SpringTrapKitPart.FindCarried(PlayerEntity.GetPart<InventoryPart>(), PlayerEntity,
                    action.RecipePartner?.BlueprintName) != action.RecipePartner) return false;
            return owner == _craftWithItem || action.RecipePartner == _craftWithItem
                || GearMaking.Spends(action.Command, _craftWithItem)
                || MaterialProcessActions.UsesExtra(owner, action.Command, _craftWithItem);
        }

        // The ordinary Cook action chooses the first fire. Bind an ingredient
        // recipe to a legal neighbor, even if another fire is underfoot.
        private InventoryAction BesideFire(InventoryAction action)
        {
            if (action.IsDisabled || !action.RecipeId.StartsWith("cook:", StringComparison.Ordinal)) return action;
            var fire = CookingService.StationsBeside(PlayerEntity, CurrentZone).FirstOrDefault(station =>
                SpatialQuery.Distance(CurrentZone, PlayerEntity, station) == 1
                && (action.Command == "Cook" ? station.HasPart<CampfirePart>()
                    : action.Command == CookingService.CookAt(CurrentZone, station)));
            return fire == null ? action.ForRecipeView(null, "Stand beside a usable fire or oven, one tile away.")
                : action.ForRecipeView(CookingService.CookAt(CurrentZone, fire));
        }

        private void BuildPackRecipeRows()
        {
            _boxRecipes.Clear();
            var recipes = new List<CraftRow>();
            if (_state == null) return;
            var knowledge = PlayerEntity?.GetPart<RecipeKnowledgePart>();
            bool focused = _craftWithItem != null;
            if (focused && !(_storedCraft?.Current(this) ?? CanCraftWith(_craftWithItem))) return;
            bool Knows(InventoryAction action) => focused || knowledge == null || knowledge.Knows(action.RecipeId);
            var represented = new HashSet<string>(StringComparer.Ordinal);
            // In storage only show references, even when a matching loose
            // stack is already in the pack.
            foreach (var group in _state.Categories)
            foreach (var item in group.Items)
            {
                if (_storedCraft != null || item.Actions == null) continue;
                foreach (var original in item.Actions)
                {
                    var action = original;
                    if (focused && item.Item == _craftWithItem && SaltCuring.IsSaltCommand(original.Command))
                        action = original.ForRecipeView(original.Command).AsRecipe(PackRecipeCategory.Food,
                            MaterialProcessActions.Label(EntityFactory, SaltCuring.Product), instructions: original.Hint,
                            recipeId: SaltCuring.Recipe).WithRecipeVariant(original.Display);
                    if (action.RecipeCategory == PackRecipeCategory.None || string.IsNullOrEmpty(action.RecipeTitle) || !Knows(action)) continue;
                    if (focused)
                    {
                        action = MaterialProcessActions.ForIngredient(PlayerEntity, item.Item, _craftWithItem, action);
                        if (!UsesFocus(item.Item, action)) continue;
                        action = BesideFire(action);
                    }
                    represented.Add(action.RecipeId);
                    recipes.Add(new CraftRow
                    {
                        Text = CapitalizeRecipeText(action.RecipeTitle),
                        Item = item.Item,
                        Count = item.StackCount,
                        Recovery = action.RecipeCategory == PackRecipeCategory.Reclamation
                            ? new ReclamationPreview(this, item.Item, action) : null,
                        IsSelectable = true,
                        RecipeAction = action
                    });
                }
            }
            if (focused || knowledge != null && (knowledge.KnowsAll || knowledge.KnownIds.Length > 0))
            {
                var references = focused ? IngredientRecipes(_craftWithItem) : PackRecipeCatalog.Build(EntityFactory).Actions;
                foreach (var reference in references)
                {
                    if (!Knows(reference) || !represented.Add(reference.RecipeId)) continue;
                    recipes.Add(new CraftRow
                    {
                        Text = CapitalizeRecipeText(reference.RecipeTitle),
                        IsSelectable = true,
                        RecipeAction = reference
                    });
                }
            }
            recipes.Sort((a, b) =>
            {
                int category = a.RecipeAction.RecipeCategory.CompareTo(b.RecipeAction.RecipeCategory);
                if (category != 0) return category;
                int name = string.Compare(a.Text, b.Text, StringComparison.OrdinalIgnoreCase);
                if (name != 0) return name;
                if (a.RecipeAction.RecipeCategory == PackRecipeCategory.Reclamation)
                {
                    int ready = a.RecipeAction.IsDisabled.CompareTo(b.RecipeAction.IsDisabled);
                    if (ready != 0) return ready;
                    int risk = (a.Recovery?.Confirm ?? true).CompareTo(b.Recovery?.Confirm ?? true);
                    if (risk != 0) return risk;
                }
                int binding = string.CompareOrdinal(a.RecipeAction.GearPlan?.Binding, b.RecipeAction.GearPlan?.Binding);
                if (binding != 0) return binding;
                int source = string.CompareOrdinal(a.Item?.ID, b.Item?.ID);
                return source != 0 ? source : string.CompareOrdinal(a.RecipeAction.Display, b.RecipeAction.Display);
            });

            // Only compare methods already in this book / ingredient view, even
            // when the other section is collapsed. A hint never changes the action.
            var methods = recipes.Select(r => r.RecipeAction).ToLookup(a => PackRecipeRequirements.BuildProduct(a.RecipeId));
            var previous = PackRecipeCategory.None;
            foreach (var row in GroupRecipeMaterials(recipes))
            {
                var category = row.RecipeAction.RecipeCategory;
                bool expanded = RecipeSections.Contains(category);
                if (category != previous)
                    _craftRows.Add(new CraftRow
                    {
                        Text = PackRecipeHeading(category), IsHeader = true, IsSelectable = true, RecipeSection = category
                    });
                if (expanded)
                {
                    var visible = row;
                    if (_storedCraft == null && PackRecipeRequirements.BuildProduct(row.RecipeAction.RecipeId) is string product)
                    {
                        var other = methods[product].Where(a => a.RecipeCategory != category)
                            .OrderBy(a => a.IsDisabled).FirstOrDefault();
                        if (other != null) visible.OtherRecipe = "Another recipe in " + PackRecipeHeading(other.RecipeCategory)
                            + (other.IsDisabled ? "." : " (available).");
                    }
                    visible.RecipeWeight ??= PackRecipeRequirements.OutputWeight(EntityFactory, row.RecipeAction, row.Item);
                    if (!focused && row.RecipeAction.IsDisabled && EntityFactory != null
                        && MaterialProcessRegistry.Get(row.RecipeAction.RecipeId) is { } process
                        && MaterialProcessPlan.SingleStoredTool(EntityFactory, process)
                        && PackRecipeRequirements.Read(EntityFactory, PlayerEntity, row.RecipeAction, row.Item).Nearby.Any(h => h.CanWork))
                        _boxRecipes.Add(row.RecipeAction.RecipeId);
                    _craftRows.Add(visible);
                }
                previous = category;
            }
            NumberRecipeStacks();
            // Two separate pieces can have the same name and contents, even
            // when neither stacks. Give collisions in the narrow list a number.
            var recoveries = Enumerable.Range(0, _craftRows.Count).Where(i => _craftRows[i].Recovery != null)
                .GroupBy(i => RecoveryLabel(_craftRows[i], 32));
            foreach (var group in recoveries.Where(group => group.Count() > 1))
            {
                int number = 0;
                foreach (int i in group)
                {
                    var row = _craftRows[i];
                    row.RecipeStack = ++number;
                    _craftRows[i] = row;
                }
            }
        }

        private static string RecoveryLabel(CraftRow row, int columns)
        {
            string number = row.RecipeStack > 0 ? " #" + row.RecipeStack : "";
            const string arrow = " <- ";
            string source = Truncate(row.Recovery.Source, columns - arrow.Length - number.Length - 6);
            return Truncate(row.Text, columns - arrow.Length - source.Length - number.Length) + arrow + source + number;
        }

        // A recipe can spend one particular stack. Preserve the original commands
        // and source order. Label only otherwise identical choices in this view.
        private void NumberRecipeStacks()
        {
            var stacks = Enumerable.Range(0, _craftRows.Count).Where(i =>
            {
                var row = _craftRows[i];
                return row.Recovery == null && row.RecipeAction is { GearPlan: null } action && string.IsNullOrEmpty(action.RecipeVariant)
                    && row.Item?.HasPart<StackerPart>() == true;
            }).GroupBy(i => (_craftRows[i].RecipeAction.RecipeId, _craftRows[i].Item.BlueprintName));
            foreach (var group in stacks)
            {
                if (group.Count() < 2) continue;
                var sources = group.GroupBy(i => _craftRows[i].Item).ToArray();
                if (sources.Length < 2) continue;
                for (int index = 0; index < sources.Length; index++)
                    foreach (int i in sources[index])
                    {
                        var row = _craftRows[i];
                        row.RecipeStack = index + 1;
                        _craftRows[i] = row;
                    }
            }
        }

        private bool ToggleSelectedRecipeSection()
        {
            var category = SelectedPackRecipe.RecipeSection;
            if (category == PackRecipeCategory.None) return false;
            if (!RecipeSections.Add(category)) RecipeSections.Remove(category);
            ClearActionStatus();
            BuildCraftingRows();
            Render();
            return true;
        }

        private string PackRecipeSectionLabel(CraftRow row)
            => (RecipeSections.Contains(row.RecipeSection) ? "[-] " : "[+] ") + row.Text
                + (row.RecipeSection == PackRecipeCategory.ToolsAndGear && GuidedLesson.Tracked(PlayerEntity)?.Id == GuidedLesson.Workbench
                    && GuidedLesson.KnowsHoe(PlayerEntity) ? "   ·   Quest" : "");

        private static string PackRecipeHeading(PackRecipeCategory category) => category switch
        {
            PackRecipeCategory.WeaponParts => "Weapon parts",
            PackRecipeCategory.MedicalSupplies => "Medical supplies",
            PackRecipeCategory.ToolsAndGear => "Tools & gear",
            PackRecipeCategory.Food => "Food",
            PackRecipeCategory.AlchemySupplies => "Alchemy supplies",
            PackRecipeCategory.FieldSupplies => "Field supplies",
            PackRecipeCategory.Materials => "Materials",
            PackRecipeCategory.Reclamation => "Reclamation",
            PackRecipeCategory.EquipmentWork => "Equipment work",
            PackRecipeCategory.Storage => "Storage",
            PackRecipeCategory.Tinkering => "Weapons & armor",
            _ => "Recipes"
        };

        private CraftRow SelectedPackRecipe => _craftCursorIndex >= 0 && _craftCursorIndex < _craftRows.Count
            ? _craftRows[_craftCursorIndex] : default;

        private const int PackRecipeLabelGap = 2;

        private static (string Name, string Highlights) PackRecipeListLabels(CraftRow row, int width,
            int nameGlyph = 1, int highlightGlyph = 1)
        {
            int columns = width / nameGlyph;
            if (row.Recovery != null) return (RecoveryLabel(row, columns), "");
            if (row.Materials != null)
            {
                string product = CapitalizeRecipeText(row.RecipeAction.RecipeResult);
                string options = row.Materials.Length + " materials";
                return (Truncate(product, columns), (product.Length + PackRecipeLabelGap) * nameGlyph
                    + options.Length * highlightGlyph <= width ? options : "");
            }
            if (row.RecipeAction?.RecipeVariant is { Length: > 0 } variant)
            {
                const string separator = " - ";
                int available = columns - separator.Length - variant.Length;
                if (row.RecipeAction.Name != "PressProofing" || available >= row.Text.Length)
                    return (available > 1 ? Truncate(row.Text, available) + separator + variant : Truncate(variant, columns), "");
                // Even the narrow list needs the element in "Heat-proofing" when a long
                // flask label competes with the title. Full instructions stay in Details.
                int split = row.Text.IndexOf('-');
                string title = split > 0 ? row.Text.Substring(0, split) : Truncate(row.Text, Math.Max(6, available));
                return (Truncate(title + separator + variant, columns), "");
            }
            if (row.RecipeStack > 0)
            {
                string suffix = $" - stack {row.RecipeStack} x{row.Count}";
                if (columns - suffix.Length < 5) suffix = $" {row.RecipeStack} x{row.Count}";
                row.Text = Truncate(row.Text, columns - suffix.Length) + suffix;
            }
            var highlights = row.RecipeAction?.RecipeHighlights;
            if (highlights == null || highlights.Count == 0)
                return (Truncate(row.Text, columns), "");

            // Keep individual effects intact. A very long name still leaves room for a short effect,
            // while the details pane always holds the full name and mechanics.
            int reserved = row.RecipeStack > 0 ? 0 : Math.Min(columns / 2,
                (highlights[0].Length * highlightGlyph + nameGlyph - 1) / nameGlyph + PackRecipeLabelGap);
            string name = Truncate(row.Text, columns - reserved);
            int remaining = (width - (name.Length + PackRecipeLabelGap) * nameGlyph) / highlightGlyph;
            string summary = "";
            foreach (string highlight in highlights)
            {
                string separator = summary.Length == 0 ? "" : " / ";
                if (summary.Length + separator.Length + highlight.Length > remaining) continue;
                summary += separator + highlight;
            }
            return summary.Length == 0 ? (Truncate(row.Text, columns), "") : (name, summary);
        }

        private CraftingMode? IngredientPickerFor(CraftRow row)
        {
            if (_storedCraft != null || _craftWithItem == null || row.RecipeAction?.RecipeId is not string id) return null;
            if (id is "forge:assembly" or "forge:quench") return CraftingMode.Forge;
            if (id.StartsWith("brew:", StringComparison.Ordinal)) return CraftingMode.Brew;
            return null;
        }

        private CraftingMode? IngredientPicker => IngredientPickerFor(SelectedPackRecipe);

        // Combinations require the player to choose the other ingredients.
        // Open their existing picker on this ingredient without changing any marks.
        private void OpenIngredientPicker(CraftingMode mode)
        {
            var input = _craftWithItem;
            if (!CanCraftWith(input)) { ReturnFromCraftWith(); return; }
            SwitchCraftingMode(mode);
            int index = _craftRows.FindIndex(row => row.Item == input);
            if (index >= 0) _craftCursorIndex = index;
            ClampCraftCursor();
            Render();
        }

        private bool PackRecipeReady => SelectedPackRecipe.RecipeAction is { IsDisabled: false };

        private string PackRecipeEmptyText => PlayerEntity?.HasPart<RecipeKnowledgePart>() == true
            ? "Read a recipe book to learn recipes." : "Carry materials to see their recipes.";
        private string PackRecipeSelectionText => _craftRows.Count == 0 ? PackRecipeEmptyText
            : "Open a category and select a recipe.";

        private bool PackRecipeAtBox => !PackRecipeReady && _boxRecipes.Contains(SelectedPackRecipe.RecipeAction?.RecipeId);
        private string PackRecipeCommitLabel => DifferentIngredient ? "Preview only"
            : _storedCraft != null ? $"Take {_storedCraft.Count} to pack and review"
            : SelectedPackRecipe.Materials != null && !PackRecipeReady ? "Unavailable"
            : SelectedPackRecipe.Recovery is { } recovery ? recovery.Confirm ? "Review loss" : "Take apart"
            : IngredientPicker == CraftingMode.Forge ? "Choose weapon parts"
            : IngredientPicker == CraftingMode.Brew ? "Choose reagents" : PackRecipeAtBox ? "Show directions"
            : SelectedPackRecipe.RecipeAction?.RecipeId?.StartsWith("cook:", StringComparison.Ordinal) == true
            ? "Cook stack" : "Make";

        private PackRecipeRequirements SelectedPackRecipeRequirements()
        {
            var row = SelectedPackRecipe;
            return PackRecipeRequirements.Read(EntityFactory, PlayerEntity, row.RecipeAction, row.Item);
        }

        private string NearbyStep((string Place, string Contents, string Advice, bool CanWork) hint)
            => _craftWithItem != null && hint.CanWork ? "Box work uses its own supplies. Take what you need to use this item."
                : !hint.CanWork || NativeGamepadInput.ShowHints ? hint.Advice : "Close Recipes. Press C then the direction of this box.";

        private string SelectedPackRecipeDetails()
        {
            if (SelectedPackRecipe.RecipeAction == null) return PackRecipeDetailsBody();
            var requirements = SelectedPackRecipeRequirements();
            string tools = requirements.Tools.Count == 0 ? "" : "Tools and stations\n" + string.Join("\n", requirements.Tools) + "\n\n";
            string ingredients = requirements.Ingredients.Count == 0 ? "" : "Ingredients (pack / need)\n"
                + string.Join("\n", requirements.Ingredients.Select(item => $"{item.Name}   {item.Have} / {item.Need}")) + "\n\n";
            string nearby = requirements.Nearby.Count == 0 ? "" : "Nearby supplies\n"
                + string.Join("\n\n", requirements.Nearby.Select(h => h.Place + "\n" + h.Contents + "\n" + NearbyStep(h))) + "\n\n";
            string stored = _storedCraft == null ? "" : "Stored here\n" + _storedCraft.Description + "\n\n";
            string loss = SelectedPackRecipe.Recovery is { } recovery ? recovery.Details + "\n\n" : "";
            return MaterialDetails(SelectedPackRecipe) + loss + stored + tools + ingredients + nearby
                + PackRecipeDescription(showInput: true, nearby: nearby.Length > 0);
        }

        private string PackRecipeDetailsBody() => PackRecipeDescription(showInput: true);

        private string PackRecipeDescription(bool showInput, bool nearby = false)
        {
            var row = SelectedPackRecipe;
            var action = row.RecipeAction;
            if (action == null) return PackRecipeSelectionText;
            if (row.Recovery != null && action.Name == GearDismantling.Command)
                return action.IsDisabled ? action.DisabledReason : action.Hint;

            string purpose = string.IsNullOrEmpty(action.RecipePurpose) ? "" : action.RecipePurpose + "\n\n";
            string effects = string.IsNullOrEmpty(action.RecipeEffects) ? "" : action.RecipeEffects + "\n\n";
            string result = string.IsNullOrEmpty(action.RecipeResult) || action.RecipeResult == action.RecipeTitle
                ? "" : "Makes " + action.RecipeResult + "\n\n";
            if (SlingGearPart.RecipeFit(PlayerEntity, PackRecipeRequirements.BuildProduct(action.RecipeId)) is string fit)
                purpose += fit + "\n\n";
            if (row.OtherRecipe != null) purpose += row.OtherRecipe + "\n\n";
            if (nearby && !showInput) return (purpose + effects + result).TrimEnd();
            string note = action.IsDisabled ? action.DisabledReason : action.Hint;
            if ((_storedCraft != null || nearby) && action.DisabledCode == "recipe-reference") note = "";
            string instruction = action.RecipeInstructions ?? action.Display;
            if (string.Equals(instruction, note, StringComparison.OrdinalIgnoreCase)
                || string.Equals(action.RecipeEffects, note, StringComparison.OrdinalIgnoreCase)) note = "";
            if (!string.IsNullOrEmpty(instruction)) instruction = CapitalizeRecipeText(instruction) + "\n\n";
            string input = !showInput || row.Item == null || row.Recovery != null ? "" : "Carried input: " + row.Item.GetDisplayName() + "\n\n";
            return (purpose + effects + result + instruction + input + note).TrimEnd();
        }

        private static string CapitalizeRecipeText(string text) => char.ToUpperInvariant(text[0]) + text.Substring(1);

        private void TakeIngredientForReview(string recipeId)
        {
            var source = _storedCraft;
            string reason = "That storage selection changed. Choose the item again.";
            if (!source.Current(this) || !CarriedStorage.TryWithdrawForCraft(PlayerEntity, source.Vessel, source.Item,
                CurrentZone, out var recipient, out reason))
            {
                ReturnFromCraftWith();
                SetActionFailure(reason);
                Render();
                return;
            }

            // The pack search might still name the container. Let Back
            // select the transferred stack even when it merged on arrival.
            _inventoryQuery = _inventoryCategory = "";
            _searchReturnItem = _categoryReturnItem = null;
            ClearIngredientFocus();
            if (!CanCraftWith(recipient))
            {
                _panel = PANEL_INVENTORY;
                RebuildSelecting(recipient);
                SetActionFailure("Moved to your pack. This stack cannot be used right now.");
            }
            else
            {
                var selected = SelectedPackRecipe;
                BeginCraftWith(recipient);
                int index = _craftRows.FindIndex(r => r.RecipeAction?.RecipeId == recipeId
                    && (selected.Materials == null || r.Materials != null && MaterialKey(r) == MaterialKey(selected)));
                if (index >= 0) _craftCursorIndex = index;
                if (index >= 0 && selected.Materials != null)
                {
                    string selectedStock = selected.RecipeAction.GearPlan.Needs[0].Blueprint;
                    ChooseMaterial(Array.FindIndex(SelectedPackRecipe.Materials,
                        c => c.Row.RecipeAction.GearPlan.Needs[0].Blueprint == selectedStock));
                }
                ClampCraftCursor();
                SetActionSuccess("In your pack. Review the recipe before making it.");
            }
            Render();
        }

        private void ExecutePackRecipe(KeyCode activationKey)
        {
            if (ToggleSelectedRecipeSection()) return;
            if (_storedCraft != null && SelectedPackRecipe.RecipeAction?.RecipeId is string id && !DifferentIngredient)
            {
                TakeIngredientForReview(id);
                return;
            }
            if (IngredientPicker is CraftingMode mode) { OpenIngredientPicker(mode); return; }
            var row = SelectedPackRecipe;
            if (row.RecipeAction == null) return;
            if (row.Materials != null) RememberMaterial(row);
            ClearActionStatus();
            var action = ItemAction.FromInventoryAction(row.RecipeAction);
            if (_craftWithItem != null && !action.IsDisabled)
            {
                if (!CanCraftWith(_craftWithItem) || !UsesFocus(row.Item, row.RecipeAction))
                    action.DisabledReason = "Those supplies changed. Choose the item again.";
                else if (BesideFire(row.RecipeAction).IsDisabled)
                    action.DisabledReason = "Stand beside the selected fire or oven, one tile away.";
            }
            if (row.RecipeAction.IsDisabled && SelectedPackRecipeRequirements() is { Nearby: { Count: > 0 } } read)
            {
                var hint = read.Nearby[0];
                action.DisabledReason = hint.Place + " · " + NearbyStep(hint);
            }
            if (ShowDisabledItemAction(action, row.Item)) return;
            if (row.Recovery != null)
            {
                ReviewReclamation(row.Recovery, () => _panel == PANEL_CRAFTING && _craftingMode == CraftingMode.Recipes
                    && SelectedPackRecipe.Recovery == row.Recovery, () => CommitPackRecipe(row, action, activationKey));
                return;
            }
            CommitPackRecipe(row, action, activationKey);
        }

        private void CommitPackRecipe(CraftRow row, ItemAction action, KeyCode activationKey)
        {
            // The row keeps the original pack action and any quoted tool or station.
            var pack = PlayerEntity?.GetPart<InventoryPart>();
            Dictionary<Entity, int> before = null;
            int Quantity(Entity e) => e.GetPart<StackerPart>()?.StackCount ?? 1;
            if (_craftWithItem != null && pack != null)
            {
                before = new Dictionary<Entity, int>();
                foreach (var e in pack.Objects) if (e != null) before[e] = Quantity(e);
            }
            var consumption = SelfConsumptionTurnProof.Capture(PlayerEntity, row.Item, action.Command);
            if (!TryPerformActionViaCommand(row.Item, action.Command))
            {
                // Keep the refused row selected. A refresh could put a different input under the cursor.
                Render();
                return;
            }
            // Capture the recipient before the next world turn can grant unrelated items.
            // A merged output stack is as much a recipient as a newly made object.
            if (before != null && !CanCraftWith(_craftWithItem))
                _craftWithOutput = pack.Objects.FirstOrDefault(e => e != null
                    && (!before.TryGetValue(e, out int old) || Quantity(e) > old));
            if (PackActionSpendsTurn(action, row.Item, consumption))
            {
                _pendingEverydayTurn = _pendingPackRecipeTurn = true;
                _closingActivationKey = activationKey;
                return;
            }
            RefreshAfterPackRecipe();
        }

        internal void RefreshAfterPackRecipe()
        {
            if (_craftWithItem != null && !CanCraftWith(_craftWithItem))
            {
                ReturnFromCraftWith();
                return;
            }
            var previous = SelectedPackRecipe;
            int oldIndex = _craftCursorIndex;
            Rebuild();
            string recipeId = previous.RecipeAction?.RecipeId;
            if (recipeId != null)
            {
                if (previous.Materials != null)
                {
                    // Keep the chosen material selected even if the last piece was used up.
                    // A second Enter must not substitute another material or binding.
                    int same = _craftRows.FindIndex(r => r.Materials != null && MaterialKey(r) == MaterialKey(previous));
                    if (same < 0) same = _craftRows.FindIndex(r => r.RecipeSection == previous.RecipeAction.RecipeCategory);
                    if (same >= 0) _craftCursorIndex = same;
                    ClampCraftCursor();
                    Render();
                    return;
                }
                bool ReadyRecipe(CraftRow row) => row.RecipeAction?.RecipeId == recipeId && !row.RecipeAction.IsDisabled;
                int matching = _craftRows.FindIndex(row => ReadyRecipe(row) && row.Item == previous.Item
                    && row.RecipeAction.Command == previous.RecipeAction.Command);
                if (matching < 0)
                    matching = _craftRows.FindIndex(row => ReadyRecipe(row) && row.Item == previous.Item
                        && row.RecipeAction.Display == previous.RecipeAction.Display);
                if (matching < 0)
                    matching = _craftRows.FindIndex(row => ReadyRecipe(row) && row.Item == previous.Item);
                // A repeated Enter must never take apart a different piece.
                if (matching < 0 && previous.Recovery != null)
                {
                    _craftCursorIndex = Math.Max(0, _craftRows.FindIndex(r => r.RecipeSection == PackRecipeCategory.Reclamation));
                    ClampCraftCursor();
                    Render();
                    return;
                }
                if (matching < 0)
                    matching = _craftRows.FindIndex(ReadyRecipe);
                if (matching < 0)
                    matching = _craftRows.FindIndex(row => row.RecipeAction?.RecipeId == recipeId);
                if (matching >= 0) _craftCursorIndex = matching;
                else if (_craftRows.Count > 0) _craftCursorIndex = Mathf.Clamp(oldIndex, 0, _craftRows.Count - 1);
            }
            Render();
        }
    }
}
