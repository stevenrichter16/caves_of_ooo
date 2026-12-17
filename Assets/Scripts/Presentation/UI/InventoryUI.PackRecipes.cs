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

        private void BuildPackRecipeRows()
        {
            _boxRecipes.Clear();
            var recipes = new List<CraftRow>();
            if (_state == null) return;
            var knowledge = PlayerEntity?.GetPart<RecipeKnowledgePart>();
            bool Knows(InventoryAction action) => knowledge == null || knowledge.Knows(action.RecipeId);
            var represented = new HashSet<string>(StringComparer.Ordinal);
            foreach (var group in _state.Categories)
            foreach (var item in group.Items)
            {
                if (item.Actions == null) continue;
                foreach (var action in item.Actions)
                {
                    if (action.RecipeCategory == PackRecipeCategory.None || string.IsNullOrEmpty(action.RecipeTitle) || !Knows(action)) continue;
                    represented.Add(action.RecipeId);
                    recipes.Add(new CraftRow
                    {
                        Text = CapitalizeRecipeText(action.RecipeTitle),
                        Item = item.Item,
                        Count = item.StackCount,
                        IsSelectable = true,
                        RecipeAction = action
                    });
                }
            }
            if (knowledge != null && (knowledge.KnowsAll || knowledge.KnownIds.Length > 0))
            {
                foreach (var reference in PackRecipeCatalog.Build(EntityFactory).Actions)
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
                int source = string.CompareOrdinal(a.Item?.ID, b.Item?.ID);
                return source != 0 ? source : string.CompareOrdinal(a.RecipeAction.Display, b.RecipeAction.Display);
            });

            var previous = PackRecipeCategory.None;
            foreach (var row in recipes)
            {
                var category = row.RecipeAction.RecipeCategory;
                bool expanded = _openRecipeSections.Contains(category);
                if (category != previous)
                    _craftRows.Add(new CraftRow
                    {
                        Text = PackRecipeHeading(category), IsHeader = true, IsSelectable = true, RecipeSection = category
                    });
                if (expanded)
                {
                    var visible = row;
                    visible.RecipeWeight = PackRecipeRequirements.OutputWeight(EntityFactory, row.RecipeAction, row.Item);
                    if (row.RecipeAction.IsDisabled && EntityFactory != null
                        && MaterialProcessRegistry.Get(row.RecipeAction.RecipeId) is { } process
                        && MaterialProcessPlan.SingleStoredTool(EntityFactory, process)
                        && PackRecipeRequirements.Read(EntityFactory, PlayerEntity, row.RecipeAction, row.Item).Nearby.Any(h => h.CanWork))
                        _boxRecipes.Add(row.RecipeAction.RecipeId);
                    _craftRows.Add(visible);
                }
                previous = category;
            }
        }

        private bool ToggleSelectedRecipeSection()
        {
            var category = SelectedPackRecipe.RecipeSection;
            if (category == PackRecipeCategory.None) return false;
            if (!_openRecipeSections.Add(category)) _openRecipeSections.Remove(category);
            ClearActionStatus();
            BuildCraftingRows();
            Render();
            return true;
        }

        private string PackRecipeSectionLabel(CraftRow row)
            => (_openRecipeSections.Contains(row.RecipeSection) ? "[-] " : "[+] ") + row.Text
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
            PackRecipeCategory.Tinkering => "Tinkering",
            _ => "Recipes"
        };

        private CraftRow SelectedPackRecipe => _craftCursorIndex >= 0 && _craftCursorIndex < _craftRows.Count
            ? _craftRows[_craftCursorIndex] : default;

        private const int PackRecipeLabelGap = 2;

        private static (string Name, string Highlights) PackRecipeListLabels(CraftRow row, int width,
            int nameGlyph = 1, int highlightGlyph = 1)
        {
            int columns = width / nameGlyph;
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
            var highlights = row.RecipeAction?.RecipeHighlights;
            if (highlights == null || highlights.Count == 0)
                return (Truncate(row.Text, columns), "");

            // Keep individual effects intact. A very long name still leaves room for a short effect,
            // while the details pane always holds the full name and mechanics.
            int reserved = Math.Min(columns / 2,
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

        private bool PackRecipeReady => SelectedPackRecipe.RecipeAction is { IsDisabled: false };

        private string PackRecipeEmptyText => PlayerEntity?.HasPart<RecipeKnowledgePart>() == true
            ? "Read a recipe book to learn recipes." : "Carry materials to see their recipes.";
        private string PackRecipeSelectionText => _craftRows.Count == 0 ? PackRecipeEmptyText
            : "Open a category and select a recipe.";

        private string PackRecipeCommitLabel => SelectedPackRecipe.RecipeAction?.RecipeId?.StartsWith("cook:", StringComparison.Ordinal) == true
            ? "Cook stack" : "Make";

        private PackRecipeRequirements SelectedPackRecipeRequirements()
        {
            var row = SelectedPackRecipe;
            return PackRecipeRequirements.Read(EntityFactory, PlayerEntity, row.RecipeAction, row.Item);
        }

        private static string NearbyStep((string Place, string Contents, string Advice, bool CanWork) hint)
            => !hint.CanWork || NativeGamepadInput.IsConnected ? hint.Advice : "Close Recipes and press C toward this box.";

        private string SelectedPackRecipeDetails()
        {
            if (SelectedPackRecipe.RecipeAction == null) return PackRecipeDetailsBody();
            var requirements = SelectedPackRecipeRequirements();
            string tools = requirements.Tools.Count == 0 ? "" : "Tools and stations\n" + string.Join("\n", requirements.Tools) + "\n\n";
            string ingredients = requirements.Ingredients.Count == 0 ? "" : "Ingredients (pack / need)\n"
                + string.Join("\n", requirements.Ingredients.Select(item => $"{item.Name}   {item.Have} / {item.Need}")) + "\n\n";
            string nearby = requirements.Nearby.Count == 0 ? "" : "Nearby supplies\n"
                + string.Join("\n\n", requirements.Nearby.Select(h => h.Place + "\n" + h.Contents + "\n" + NearbyStep(h))) + "\n\n";
            return SelectedPackRecipe.Text + "\n\n" + tools + ingredients + nearby
                + PackRecipeDescription(showInput: true, nearby: nearby.Length > 0);
        }

        private string PackRecipeDetailsBody() => PackRecipeDescription(showInput: true);

        private string PackRecipeDescription(bool showInput, bool nearby = false)
        {
            var row = SelectedPackRecipe;
            var action = row.RecipeAction;
            if (action == null) return PackRecipeSelectionText;

            string purpose = string.IsNullOrEmpty(action.RecipePurpose) ? "" : action.RecipePurpose + "\n\n";
            string effects = string.IsNullOrEmpty(action.RecipeEffects) ? "" : action.RecipeEffects + "\n\n";
            string result = string.IsNullOrEmpty(action.RecipeResult) || action.RecipeResult == action.RecipeTitle
                ? "" : "Makes " + action.RecipeResult + "\n\n";
            if (nearby && !showInput) return (purpose + effects + result).TrimEnd();
            string note = action.IsDisabled ? action.DisabledReason : action.Hint;
            if (nearby && action.DisabledCode == "recipe-reference") note = "";
            string instruction = action.RecipeInstructions ?? action.Display;
            if (string.Equals(instruction, note, StringComparison.OrdinalIgnoreCase)
                || string.Equals(action.RecipeEffects, note, StringComparison.OrdinalIgnoreCase)) note = "";
            if (!string.IsNullOrEmpty(instruction)) instruction = CapitalizeRecipeText(instruction) + "\n\n";
            string input = !showInput || row.Item == null ? "" : "Carried input: " + row.Item.GetDisplayName() + "\n\n";
            return (purpose + effects + result + instruction + input + note).TrimEnd();
        }

        private static string CapitalizeRecipeText(string text) => char.ToUpperInvariant(text[0]) + text.Substring(1);

        private void ExecutePackRecipe(KeyCode activationKey)
        {
            if (ToggleSelectedRecipeSection()) return;
            var row = SelectedPackRecipe;
            if (row.RecipeAction == null) return;
            ClearActionStatus();
            var action = ItemAction.FromInventoryAction(row.RecipeAction);
            if (action.IsDisabled && SelectedPackRecipeRequirements() is { Nearby: { Count: > 0 } } read)
            {
                var hint = read.Nearby[0];
                action.DisabledReason = hint.Place + " · " + NearbyStep(hint);
            }
            if (ShowDisabledItemAction(action, row.Item)) return;

            // The row keeps the original pack action and any quoted tool or station.
            var consumption = SelfConsumptionTurnProof.Capture(PlayerEntity, row.Item, action.Command);
            if (!TryPerformActionViaCommand(row.Item, action.Command))
            {
                // Keep the refused row selected. A refresh could put a different input under the cursor.
                Render();
                return;
            }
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
            var previous = SelectedPackRecipe;
            int oldIndex = _craftCursorIndex;
            Rebuild();
            string recipeId = previous.RecipeAction?.RecipeId;
            if (recipeId != null)
            {
                bool ReadyRecipe(CraftRow row) => row.RecipeAction?.RecipeId == recipeId && !row.RecipeAction.IsDisabled;
                int matching = _craftRows.FindIndex(row => ReadyRecipe(row) && row.Item == previous.Item
                    && row.RecipeAction.Command == previous.RecipeAction.Command);
                if (matching < 0)
                    matching = _craftRows.FindIndex(row => ReadyRecipe(row) && row.Item == previous.Item
                        && row.RecipeAction.Display == previous.RecipeAction.Display);
                if (matching < 0)
                    matching = _craftRows.FindIndex(row => ReadyRecipe(row) && row.Item == previous.Item);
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
