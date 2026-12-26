using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using UnityEngine;
using static CavesOfOoo.Rendering.LedgerPalette;

namespace CavesOfOoo.Rendering
{
    public partial class InventoryUI
    {
        // One recipe row per binding. Only the ingredient changes across the table.
        // The original action (including its exact source) is the only way to make a piece.
        private sealed class MaterialChoice
        {
            public CraftRow Row;
            public string Name, Stock, Damage, Trait, Details, Difference;
            public int Armor, Dodge, Pen;
            public bool Enough;
            public bool Weapon => Damage != null;
            public string Primary => Weapon ? Damage : Signed(Armor);
            public string Secondary => Signed(Weapon ? Pen : Dodge);
        }

        private readonly Dictionary<(string Recipe, string Binding), string> _materialSelections = new();
        private static (string Recipe, string Binding) MaterialKey(CraftRow row)
            => (row.RecipeAction.RecipeId, row.RecipeAction.GearPlan.Binding);

        private void RememberMaterial(CraftRow row)
            => _materialSelections[MaterialKey(row)] = row.RecipeAction.GearPlan.Needs[0].Blueprint;

        private IEnumerable<CraftRow> GroupRecipeMaterials(List<CraftRow> recipes)
        {
            // Compare only recipes already visible through the book or the chosen ingredient.
            // Neither a reference nor a preview grants knowledge or creates a craft command.
            var offers = recipes.Where(r => r.RecipeAction.GearPlan != null
                && RecipeSections.Contains(r.RecipeAction.RecipeCategory)).ToLookup(MaterialKey);
            var seen = new HashSet<(string, string)>();
            foreach (var source in recipes)
            {
                var plan = source.RecipeAction.GearPlan;
                if (plan == null || !RecipeSections.Contains(source.RecipeAction.RecipeCategory))
                { yield return source; continue; }
                var key = MaterialKey(source);
                if (!seen.Add(key)) continue;
                var group = offers[key];
                if (source.Item == null && _craftWithItem != null && GearPlan.TakesBinding(EntityFactory, plan.Recipe)
                    && GearPlan.IsBinding(EntityFactory, _craftWithItem.BlueprintName))
                    plan = GearPlan.Create(EntityFactory, plan.Recipe, "", _craftWithItem.BlueprintName);

                var plans = plan.Materials().ToArray();
                if (plans.Length < 2)
                { foreach (var original in group) yield return original; continue; }

                var choices = new MaterialChoice[plans.Length];
                string usual = plans[1].Swap.Replaces;
                for (int i = 0; i < plans.Length; ++i)
                {
                    var option = plans[i];
                    var row = group.FirstOrDefault(r => r.RecipeAction.GearPlan.Needs[0].Blueprint == option.Needs[0].Blueprint
                        && r.RecipeAction.GearPlan.Binding == option.Binding && UsesSelectedIngredient(option));
                    if (row.RecipeAction == null)
                    {
                        string reason = UsesSelectedIngredient(option)
                            ? "Gather the listed supplies in your pack."
                            : "Choose this material from Recipes instead.";
                        row = new CraftRow { Text = source.Text, IsSelectable = true,
                            RecipeAction = GearMaking.Preview(EntityFactory, option, reason) };
                    }
                    row.RecipeWeight = PackRecipeRequirements.OutputWeight(EntityFactory, row.RecipeAction, row.Item);
                    choices[i] = DescribeMaterial(row, usual);
                    if (i > 0) choices[i].Difference = CompareWith(choices[0], choices[i]);
                }
                int pick = -1;
                if (_materialSelections.TryGetValue(MaterialKey(choices[0].Row), out string preferred))
                    pick = Array.FindIndex(choices, c => c.Row.RecipeAction.GearPlan.Needs[0].Blueprint == preferred);
                if (pick < 0) pick = Array.FindIndex(choices, c => !c.Row.RecipeAction.IsDisabled);
                if (pick < 0) pick = Array.FindIndex(choices, c => c.Row.Item != null);
                if (pick < 0) pick = Array.FindIndex(choices, c => UsesSelectedIngredient(c.Row.RecipeAction.GearPlan) && c.Enough);
                if (pick < 0) pick = Array.FindIndex(choices, c => UsesSelectedIngredient(c.Row.RecipeAction.GearPlan));
                var visible = choices[Math.Max(0, pick)].Row;
                visible.Materials = choices;
                yield return visible;
            }
        }

        private bool UsesSelectedIngredient(GearPlan plan) => _craftWithItem == null
            || plan.Needs.Any(n => n.Blueprint == _craftWithItem.BlueprintName);

        private bool DifferentIngredient => SelectedPackRecipe.Materials != null
            && !UsesSelectedIngredient(SelectedPackRecipe.RecipeAction.GearPlan);

        private static string CompareWith(MaterialChoice standard, MaterialChoice candidate)
        {
            var changes = new List<string>();
            int weight = (candidate.Row.RecipeWeight - standard.Row.RecipeWeight) ?? 0;
            if (weight != 0) changes.Add(Math.Abs(weight) + " lb " + (weight < 0 ? "lighter" : "heavier"));
            if (candidate.Pen != standard.Pen) changes.Add(Signed(candidate.Pen - standard.Pen) + " penetration");
            if (candidate.Damage != standard.Damage) changes.Add(candidate.Damage + " damage");
            if (candidate.Armor != standard.Armor) changes.Add(Signed(candidate.Armor - standard.Armor) + " armor");
            if (candidate.Dodge != standard.Dodge) changes.Add(Signed(candidate.Dodge - standard.Dodge) + " dodge");
            return changes.Count == 0 ? null : "vs " + standard.Name + "    " + string.Join("    ", changes);
        }

        private MaterialChoice DescribeMaterial(CraftRow row, string usual)
        {
            var plan = row.RecipeAction.GearPlan;
            var main = plan.Needs[0];
            int have = GearMaking.Count(PlayerEntity, main.Blueprint);
            var parts = EntityFactory.Blueprints[plan.Recipe.Blueprint].Parts;
            var result = new MaterialChoice
            {
                Row = row, Name = CapitalizeRecipeText(plan.Swap?.Name ?? usual ?? main.Blueprint),
                Stock = have + "/" + main.Count, Enough = have >= main.Count,
                Details = PackRecipeEffects.FromBlueprint(EntityFactory, plan.Recipe.Blueprint, plan, besideTable: true).Details,
                Trait = plan.Swap?.Trait ?? (usual == "iron" ? "Conductive" : "Standard")
            };
            if (parts.TryGetValue("MeleeWeapon", out var weapon))
            {
                var stats = PackRecipeEffects.WeaponStats(weapon, plan);
                result.Damage = stats.Damage;
                result.Pen = stats.Pen;
            }
            else
            {
                var stats = PackRecipeEffects.ArmorStats(parts["Armor"], plan);
                result.Armor = stats.Armor;
                result.Dodge = stats.Dodge;
                if (!string.IsNullOrEmpty(plan.Swap?.WornTrait)) result.Trait = plan.Swap.WornTrait;
            }
            return result;
        }

        private void NextMaterial()
        {
            var selected = SelectedPackRecipe;
            if (selected.Materials == null) return;
            int current = Array.FindIndex(selected.Materials, m => m.Row.RecipeAction == selected.RecipeAction);
            ChooseMaterial((current + 1) % selected.Materials.Length);
        }

        private void ChooseMaterial(int index)
        {
            var choices = SelectedPackRecipe.Materials;
            if (choices == null || index < 0 || index >= choices.Length) return;
            var chosen = choices[index].Row;
            chosen.Materials = choices;
            _craftRows[_craftCursorIndex] = chosen;
            RememberMaterial(chosen);
            ClearActionStatus();
            Render();
        }

        // Also available through the full reader and the narrow text view.
        private static string MaterialDetails(CraftRow current)
        {
            if (current.Materials == null) return current.Text + "\n\n";
            string columns = current.Materials[0].Weapon ? "Dmg   Pen" : "AV    DV";
            string line = CapitalizeRecipeText(current.RecipeAction.RecipeResult) + "\n\n"
                + "  Material   lb   " + columns + "\n";
            foreach (var choice in current.Materials)
                line += (choice.Row.RecipeAction == current.RecipeAction ? "> " : "  ")
                    + choice.Name.PadRight(11) + choice.Row.RecipeWeight.ToString().PadRight(5)
                    + choice.Primary.PadRight(6) + choice.Secondary + "\n";
            return line + "\n";
        }

        // The table is always visible. Picking a row changes the preview, never the pack.
        private void DrawMaterialComparison(CraftRow selected)
        {
            var action = selected.RecipeAction;
            bool pad = NativeGamepadInput.ShowHints;
            LLabel(new Rect(748, 151, 224, 22), "MATERIALS", LGold);
            LLabel(new Rect(980, 152, 262, 20), pad ? "X: material menu" : "Space: change material", LMuted, 18);
            LSecondaryText(new Rect(748, 185, 486, 26), CapitalizeRecipeText(action.RecipeResult), LInk, 22);
            bool weapon = selected.Materials[0].Weapon;
            void Column(float x, float width, string name)
                => LLabel(new Rect(x, 222, width, 18), name, LMuted, 16);
            Column(763, 101, "MATERIAL");
            Column(868, 78, "PACK/NEED");
            Column(952, 36, "LB");
            Column(990, 68, weapon ? "DAMAGE" : "ARMOR");
            Column(1060, 48, weapon ? "PEN" : "DODGE");
            Column(1112, 128, "TRAIT");
            for (int i = 0; i < selected.Materials.Length; i++)
            {
                var m = selected.Materials[i];
                bool active = m.Row.RecipeAction == action;
                var bounds = new Rect(742, 244 + 30 * i, 500, 29);
                if (active)
                {
                    LBox(bounds, LSelected);
                    LBox(new Rect(bounds.x, bounds.y, 3, bounds.height), LGold);
                }
                float y = bounds.y + 5;
                LLabel(new Rect(749, y, 114, 20), (active ? "> " : "  ") + m.Name, active ? LGold : LInk, 18);
                LLabel(new Rect(868, y, 80, 20), m.Stock, m.Enough ? LGreen : LMuted, 18);
                LLabel(new Rect(952, y, 36, 20), m.Row.RecipeWeight.ToString(), LInk, 18);
                LLabel(new Rect(990, y, 68, 20), m.Primary, LInk, 18);
                LLabel(new Rect(1060, y, 48, 20), m.Secondary, LInk, 18);
                LLabel(new Rect(1112, y, 130, 20), m.Trait, active ? LGold : LInk, 18);
                LHit(bounds, LedgerHitKind.CraftMaterial, i);
            }
            float top = 255 + selected.Materials.Length * 30;
            LBox(new Rect(748, top, 488, 1), LBorder);
            var chosen = Array.Find(selected.Materials, m => m.Row.RecipeAction == action);
            if (chosen.Difference != null)
            {
                LSecondaryText(new Rect(748, top + 9, 488, 19), chosen.Difference, LGold, 17);
                top += 24;
            }
            LSecondaryText(new Rect(748, top + 10, 488, 482 - top), chosen.Details, LInk, 17);

            var required = SelectedPackRecipeRequirements();
            LBox(new Rect(748, 489, 488, 1), LBorder);
            LLabel(new Rect(748, 499, 188, 19), "INGREDIENTS", LGold, 17);
            LLabel(new Rect(1153, 499, 84, 19), "PACK/NEED", LMuted, 16);
            float at = 524;
            foreach (var item in required.Ingredients)
            {
                LSecondaryText(new Rect(748, at, 382, 19), item.Name, LInk, 17);
                LLabel(new Rect(1153, at, 86, 19), item.Have + "/" + item.Need, item.Have >= item.Need ? LGreen : LGold, 17);
                at += 21;
            }
            bool take = _storedCraft != null && !DifferentIngredient;
            string needed = required.Tools.Count == 0 ? "" : "Requires a " + string.Join(", ", required.Tools).ToLowerInvariant();
            LSecondaryText(new Rect(748, 594, 488, 19), needed, LMuted, 17);
            string status = take ? _storedCraft.Description : action.IsDisabled ? action.DisabledReason : action.Hint;
            if (!take && !DifferentIngredient && action.IsDisabled)
            {
                var missing = required.Ingredients.Where(n => n.Have < n.Need)
                    .Select(n => (n.Need - n.Have) + " x " + n.Name).ToArray();
                if (missing.Length > 0) status = "Missing  " + string.Join(", ", missing);
            }
            LSecondaryText(new Rect(748, 617, 488, 37), status, action.IsDisabled && !take ? LGold : LMuted, 16);
            LSecondaryButton(new Rect(748, 658, 176, 32), pad ? "LT+RT DETAILS" : "F1 DETAILS", LedgerHitKind.Details, 0);
            LSecondaryButton(new Rect(934, 658, 302, 32), PackRecipeCommitLabel.ToUpperInvariant(), LedgerHitKind.CraftCommit, 0,
                false, take || !action.IsDisabled);
        }
    }
}
