using System;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>Reference rows from authored definitions. These rows have no source item or executable command.</summary>
    internal static class PackRecipeCatalog
    {
        internal static InventoryActionList Build(EntityFactory factory)
        {
            var rows = new InventoryActionList();
            if (factory == null) return rows;

            string Label(string blueprint) => MaterialProcessActions.Label(factory, blueprint);

            foreach (var recipe in PreparationRecipeService.Recipes)
            {
                string requirements = $"Uses {recipe.Units} × {Label(recipe.Input)}."
                    + (recipe.Still ? " Work beside a working alchemy still." : "");
                AddProduct(rows, factory, recipe.Id, recipe.Category, recipe.Output, requirements);
            }

            foreach (var process in MaterialProcessRegistry.All())
                AddProcess(rows, factory, process);

            // Blueprint providers are definitions too. Reading them creates no items
            // and does not dispatch the inventory action event on a fabricated actor.
            foreach (var blueprint in factory.Blueprints.Values)
            {
                if (blueprint.Parts.TryGetValue("Cookable", out var cook) && cook.TryGetValue("Into", out string cooked))
                    AddProduct(rows, factory, "cook:" + blueprint.Name, PackRecipeCategory.Food, cooked,
                        "Cook " + Label(blueprint.Name) + " beside a usable fire.");
                if (blueprint.Parts.TryGetValue("BotanicalProcessing", out var botanical)
                    && botanical.TryGetValue("OutputBlueprint", out string output))
                    AddProduct(rows, factory, "botanical:" + blueprint.Name, PackRecipeCategory.Materials, output,
                        "Process one " + Label(blueprint.Name) + ".",
                        botanical.TryGetValue("OutputCount", out string count) ? count + " " + Label(output) : null);
                if (blueprint.Parts.TryGetValue("SiftableStock", out var stock) && stock.TryGetValue("Contents", out string contents)
                    && SiftableStockPart.DeclaredDefinition(factory, blueprint.Name, contents) is { } screening)
                    AddProcess(rows, factory, screening);
            }

            foreach (var element in ProofingRegistry.All)
            {
                var liquid = LiquidRegistry.IsInitialized ? LiquidRegistry.Get(element.Liquid) : null;
                AddReference(rows, "proofing:" + element.Id, PackRecipeCategory.AlchemySupplies,
                    liquid?.DisplayName ?? element.Liquid.Replace('-', ' '),
                    "Coat clothing to temporarily resist " + element.Label.ToLowerInvariant() + ".",
                    "Carry a reagent with " + element.Property + " and a compatible flask with room.");
            }

            AddReference(rows, "LoadSpringTrap", PackRecipeCategory.ToolsAndGear, "Load a spring trap",
                "Make a trap that releases heat, cold, or charge when stepped on.",
                "Carry an empty spring trap and fire moss, frost lichen, or spark root.");
            foreach (string mineral in new[] { "PaleSalt", "ChoirIron", "GlowQuartz" })
                AddReference(rows, "infuse:" + mineral, PackRecipeCategory.EquipmentWork, "Infuse with " + Label(mineral),
                    "Add a mineral enhancement to compatible equipment.",
                    "Carry one " + Label(mineral) + " and suitable equipment. Work beside a working forge.");

            AddReference(rows, "field-binding", PackRecipeCategory.EquipmentWork, "Replace a weapon binding",
                "Replace the binding on an assembled weapon.",
                "Carry the weapon, a replacement binding, and a usable cutter. The old binding is lost.");
            AddReference(rows, "FieldHeadRecovery", PackRecipeCategory.Reclamation, "Recover a weapon head",
                "Cut an assembled weapon apart to reuse its head.",
                "Carry the weapon and a usable cutter. The haft, binding, and improvements are lost.");
            AddReference(rows, WeaponSalvagePart.SalvageCommand, PackRecipeCategory.Reclamation, "Recover a head and haft",
                "Recover the head and handle for another weapon.",
                "Bring the assembled weapon to a working forge. The binding and improvements are lost.");

            AddReference(rows, "forge:assembly", PackRecipeCategory.WeaponParts, "Assemble a weapon",
                "Combine components to make a weapon.", "Select one head or blade, one haft, and one binding under Forge.",
                "Use the Forge tab.");
            foreach (var rule in BrewRuleRegistry.GetAllRules())
            {
                string label = rule.ID.StartsWith("brew_", StringComparison.Ordinal) ? rule.ID.Substring(5) : rule.ID;
                string requirements = "Combine reagents with " + rule.RequireAll + ".";
                if (!string.IsNullOrWhiteSpace(rule.ForbidAny)) requirements += " Avoid " + rule.ForbidAny + ".";
                AddReference(rows, "brew:" + rule.ID, PackRecipeCategory.AlchemySupplies,
                    label.Replace('_', ' ') + " brew", rule.Description, requirements, "Use the Brew tab to mix reagents.");
            }
            foreach (var repair in RepairRecipeRegistry.All())
            {
                string requirement = $"Use {repair.Quantity} × {repair.MaterialName}.";
                if (!string.IsNullOrEmpty(repair.SubstituteName)) requirement += " Also accepts " + repair.SubstituteName + ".";
                AddReference(rows, "repair:" + repair.Id, PackRecipeCategory.FieldSupplies, repair.ActionText,
                    repair.RepairedText, requirement, "Examine the damaged object and choose Repair.");
            }
            return rows;
        }

        private static void AddProcess(InventoryActionList rows, EntityFactory factory, MaterialProcessDefinition process)
        {
            var row = rows.AddDisabled(process.Id, process.ActionText, "recipe-reference", "Gather the listed requirements to make it available.");
            MaterialProcessActions.AsRecipe(row, factory, process);
        }

        private static void AddProduct(InventoryActionList rows, EntityFactory factory, string id,
            PackRecipeCategory category, string product, string requirements, string result = null)
        {
            if (!factory.Blueprints.ContainsKey(product)) return;
            var preview = PackRecipeEffects.FromBlueprint(factory, product);
            var row = rows.AddDisabled(id, requirements, "recipe-reference", "Gather the listed requirements to make it available.");
            row.AsRecipe(category, MaterialProcessActions.Label(factory, product), result, preview.Details,
                requirements, preview.Highlights, preview.Purpose);
        }

        private static void AddReference(InventoryActionList rows, string id, PackRecipeCategory category,
            string title, string purpose, string requirements, string reason = "Gather the listed requirements to make it available.")
        {
            var row = rows.AddDisabled(id, requirements, "recipe-reference", reason);
            row.AsRecipe(category, title, purpose: purpose);
        }
    }
}
