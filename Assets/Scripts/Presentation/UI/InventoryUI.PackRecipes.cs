using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public partial class InventoryUI
    {
        private void BuildPackRecipeRows()
        {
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
                if (category != previous)
                    _craftRows.Add(new CraftRow { Text = PackRecipeHeading(category), IsHeader = true });
                _craftRows.Add(row);
                previous = category;
            }
        }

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

        private string PackRecipeCommitLabel => SelectedPackRecipe.RecipeAction?.RecipeCategory == PackRecipeCategory.Food
            ? "Cook stack" : "Make";

        private string SelectedPackRecipeDetails()
            => SelectedPackRecipe.RecipeAction == null ? PackRecipeDetailsBody()
                : SelectedPackRecipe.Text + "\n\n" + PackRecipeDetailsBody();

        private string PackRecipeDetailsBody()
        {
            var row = SelectedPackRecipe;
            var action = row.RecipeAction;
            if (action == null) return PackRecipeEmptyText;

            string purpose = string.IsNullOrEmpty(action.RecipePurpose) ? "" : action.RecipePurpose + "\n\n";
            string effects = string.IsNullOrEmpty(action.RecipeEffects) ? "" : action.RecipeEffects + "\n\n";
            string result = string.IsNullOrEmpty(action.RecipeResult) || action.RecipeResult == action.RecipeTitle
                ? "" : "Makes " + action.RecipeResult + "\n\n";
            string note = action.IsDisabled ? action.DisabledReason : action.Hint;
            string instruction = action.RecipeInstructions ?? action.Display;
            if (!string.IsNullOrEmpty(instruction)) instruction = CapitalizeRecipeText(instruction) + "\n\n";
            string input = row.Item == null ? "" : "Carried input: " + row.Item.GetDisplayName() + "\n\n";
            return (purpose + effects + result + instruction + input + note).TrimEnd();
        }

        private static string CapitalizeRecipeText(string text) => char.ToUpperInvariant(text[0]) + text.Substring(1);

        private void ExecutePackRecipe(KeyCode activationKey)
        {
            var row = SelectedPackRecipe;
            if (row.RecipeAction == null) return;
            ClearActionStatus();
            var action = ItemAction.FromInventoryAction(row.RecipeAction);
            if (ShowDisabledItemAction(action, row.Item)) return;

            // The row keeps the original pack action and any quoted tool or station.
            var consumption = SelfConsumptionTurnProof.Capture(PlayerEntity, row.Item, action.Command);
            if (!TryPerformActionViaCommand(row.Item, action.Command))
            {
                // Keep the refused row selected. A refresh could put a different input under the cursor.
                Render();
                return;
            }
            FinishItemAction(action, row.Item, consumption, true, activationKey);
        }
    }
}
