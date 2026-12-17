using System;
using System.Linq;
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
                string requirements = $"Uses {recipe.Units} × {Label(recipe.Input)}"
                    + (recipe.Partner == null ? "" : " and 1 × " + Label(recipe.Partner)) + "."
                    + (recipe.Still ? " Work beside a working alchemy still." : recipe.Forge ? " Fire it at a working forge." : "");
                AddProduct(rows, factory, recipe.Id, recipe.Category, recipe.Output, requirements);
            }

            AddProduct(rows, factory, SaltCuring.Recipe, PackRecipeCategory.Food, SaltCuring.Product, SaltCuring.Instructions);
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
            AddReference(rows, "forge:quench", PackRecipeCategory.EquipmentWork, "Quenched weapon",
                "Give a newly assembled weapon the effect of a compatible coating.",
                "At a working forge, choose a brewed weapon coating alongside the components for one weapon.",
                "Use the Forge tab.");
            foreach (var rule in BrewRuleRegistry.GetAllRules())
            {
                string label = rule.ID.StartsWith("brew_", StringComparison.Ordinal) ? rule.ID.Substring(5) : rule.ID;
                string requirements = "Combine reagents with " + rule.RequireAll + ".";
                if (BrewingService.NeedsVessel(rule.Form)) requirements += " Carry one empty flask per dose.";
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

            AddStillRecipes(rows, factory);
            foreach (var recipe in TinkerRecipeRegistry.GetAllRecipes())
                AddTinkeringRecipe(rows, factory, recipe);
            return rows;
        }

        private const string StillMenu = "Use the standing still's interaction menu.";
        private const string TinkeringMenu = "Use the Tinkering tab with the schematic learned.";

        private static void AddStillRecipes(InventoryActionList rows, EntityFactory factory)
        {
            string mire = $"Use {LiquidSettlingPart.Ratio} bog mire per unit of output. The still needs a nearby hot vent or a lit fire with {LiquidSettlingPart.FuelPerBatch} fuel per batch.";
            AddReference(rows, "still:settle-water", PackRecipeCategory.AlchemySupplies, "Water from bog mire",
                "Settle bog mire into clean water.", mire, StillMenu);
            AddReference(rows, "still:settle-oil", PackRecipeCategory.AlchemySupplies, "Oil from bog mire",
                "Settle bog mire into oil for fuel and other uses.", mire, StillMenu);
            if (factory.Blueprints.ContainsKey(LiquidSettlingPart.ClayBlueprint))
                AddProduct(rows, factory, "still:bake-clay", PackRecipeCategory.Materials, LiquidSettlingPart.ClayBlueprint,
                    $"Use {LiquidSettlingPart.ClayRatio} bog mire and {LiquidSettlingPart.ClayFuel} fuel from a nearby lit fire.", reason: StillMenu);

            string brine = $"Use {BrineDistillation.Feed} brine, a separate empty flask, and {BrineDistillation.Fuel} fuel from a nearby lit fire.";
            AddReference(rows, "still:distill-water", PackRecipeCategory.AlchemySupplies, "Water from brine",
                $"Distill {BrineDistillation.Water} units of clean water.", brine, StillMenu);
            if (factory.Blueprints.ContainsKey(BrineDistillation.CrustBlueprint))
                AddReference(rows, "still:distill-crust", PackRecipeCategory.Materials, MaterialProcessActions.Label(factory, BrineDistillation.CrustBlueprint),
                    "Keep a conductive crust and one unit of water.", brine + " Clear the ground underfoot for the crust.", StillMenu);
        }

        private static void AddTinkeringRecipe(InventoryActionList rows, EntityFactory factory, TinkerRecipe recipe)
        {
            if (recipe == null || string.IsNullOrWhiteSpace(recipe.ID) || string.IsNullOrWhiteSpace(recipe.Blueprint)) return;
            string id = "tinker:" + recipe.ID;
            var costs = BitCost.ToCounts(recipe.Cost);
            string requirements = costs.Count == 0 ? "" : "Bits needed " + string.Join(", ",
                costs.OrderBy(pair => pair.Key).Select(pair => $"{pair.Value} × {pair.Key}")) + ".";
            if (!string.IsNullOrWhiteSpace(recipe.Ingredient))
            {
                var ingredients = recipe.Ingredient.Split(',').Select(name => MaterialProcessActions.Label(factory, name.Trim()));
                requirements += (requirements.Length > 0 ? " " : "") + "Use " + string.Join(" or ", ingredients) + ".";
            }

            if (string.Equals(recipe.Type, "Build", StringComparison.OrdinalIgnoreCase))
            {
                string result = recipe.NumberMade > 1
                    ? $"{recipe.NumberMade} × {MaterialProcessActions.Label(factory, recipe.Blueprint)}" : null;
                AddProduct(rows, factory, id, PackRecipeCategory.Tinkering, recipe.Blueprint,
                    requirements, result, TinkeringMenu);
            }
            else if (string.Equals(recipe.Type, "Mod", StringComparison.OrdinalIgnoreCase))
            {
                string title = string.IsNullOrWhiteSpace(recipe.DisplayName) ? recipe.Blueprint : recipe.DisplayName;
                if (title.StartsWith("Apply ", StringComparison.OrdinalIgnoreCase)) title = title.Substring(6);
                string target = !string.IsNullOrWhiteSpace(recipe.TargetBlueprint)
                    ? MaterialProcessActions.Label(factory, recipe.TargetBlueprint) : recipe.TargetPart switch
                    {
                        "MeleeWeapon" => "a melee weapon",
                        "Armor" => "a piece of armor",
                        "Equippable" => "an equippable item",
                        _ => "compatible equipment"
                    };
                requirements = "Target " + target + "." + (requirements.Length > 0 ? " " + requirements : "");
                AddReference(rows, id, PackRecipeCategory.Tinkering, title, recipe.Description, requirements, TinkeringMenu);
            }
        }

        private static void AddProcess(InventoryActionList rows, EntityFactory factory, MaterialProcessDefinition process)
        {
            var row = rows.AddDisabled(process.Id, process.ActionText, "recipe-reference", "Gather the listed requirements to make it available.");
            MaterialProcessActions.AsRecipe(row, factory, process);
        }

        private static void AddProduct(InventoryActionList rows, EntityFactory factory, string id,
            PackRecipeCategory category, string product, string requirements, string result = null,
            string reason = "Gather the listed requirements to make it available.")
        {
            if (!factory.Blueprints.ContainsKey(product)) return;
            var preview = PackRecipeEffects.FromBlueprint(factory, product);
            var row = rows.AddDisabled(id, requirements, "recipe-reference", reason);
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
