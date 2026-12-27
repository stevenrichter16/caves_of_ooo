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

        // Only what can be paid for with carried goods is listed. Mineral work has its own rows above.
        private static void AddTinkeringRecipe(InventoryActionList rows, EntityFactory factory, TinkerRecipe recipe)
        {
            if (recipe == null || recipe.Needs.Count == 0 || string.IsNullOrWhiteSpace(recipe.Blueprint)) return;
            string id = "tinker:" + recipe.ID;
            string requirements = "Uses " + GearMaking.MaterialText(factory, recipe.Needs) + "." + GearPlan.Alternatives(factory, recipe) + (recipe.Work switch
            {
                GearMaking.Forge => " Work beside a working forge.",
                GearMaking.Cutting => " " + MaterialCuttingWorkReceipt.GearHint(GearMaking.TimberOnly(recipe)),
                GearMaking.Fire => " Work beside a lit fire.",
                _ => ""
            });
            if (GearMaking.IsBuild(recipe))
            {
                string result = recipe.NumberMade > 1
                    ? $"{recipe.NumberMade} × {MaterialProcessActions.Label(factory, recipe.Blueprint)}" : null;
                var reference = AddProduct(rows, factory, id, GearMaking.Section(recipe), recipe.Blueprint, requirements, result);
                if (reference != null && GearPlan.Swaps(factory, recipe).Any())
                    reference.GearPlan = GearPlan.Create(factory, recipe);
                return;
            }
            string target = recipe.TargetPart switch
            {
                "MeleeWeapon" => "an edged or pointed weapon",
                "Armor" => "a piece of armor",
                _ => "suitable equipment"
            };
            AddReference(rows, id, GearMaking.Section(recipe), GearMaking.Title(factory, recipe), recipe.Description,
                "Improves " + target + " in your pack, once. " + requirements);
        }

        private static void AddProcess(InventoryActionList rows, EntityFactory factory, MaterialProcessDefinition process)
        {
            var row = rows.AddDisabled(process.Id, process.ActionText, "recipe-reference", "Gather the listed requirements to make it available.");
            MaterialProcessActions.AsRecipe(row, factory, process);
        }

        private static InventoryAction AddProduct(InventoryActionList rows, EntityFactory factory, string id,
            PackRecipeCategory category, string product, string requirements, string result = null,
            string reason = "Gather the listed requirements to make it available.")
        {
            if (!factory.Blueprints.ContainsKey(product)) return null;
            var preview = PackRecipeEffects.FromBlueprint(factory, product);
            var row = rows.AddDisabled(id, requirements, "recipe-reference", reason);
            return row.AsRecipe(category, MaterialProcessActions.Label(factory, product), result, preview.Details,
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
