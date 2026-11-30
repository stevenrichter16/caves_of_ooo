using System;
using CavesOfOoo.Core.Inventory;
namespace CavesOfOoo.Core
{
    /// <summary>Only the explicitly authored material/recipe pairs are admitted.</summary>
    public sealed class PreparationRecipePart : Part
    {
        public override string Name => "PreparationRecipe";
        public string RecipeIds = "";
        public override bool HandleEvent(GameEvent e)
        {
            if(!ParentEntity.HasPart<MaterialProcessInputPart>() && !MaterialProcessActions.Handle(ParentEntity,e,MaterialProcessRegistry.ForPreparation(ParentEntity)))return false;
            var actor = e.GetParameter<Entity>("Actor"); var zone = PreparationActions.ZoneFor(e, actor);
            if (e.ID == "GetInventoryActions")
            {
                if (PreparationActions.Carried(actor, ParentEntity))
                    foreach (var recipe in PreparationRecipeService.Recipes)
                        if (Allows(recipe)) AddRecipeAction(e.GetParameter<InventoryActionList>("Actions"), recipe, actor, zone);
                return true;
            }
            string command = e.GetStringParameter("Command");
            if (e.ID != "InventoryAction" || command == null || !command.StartsWith("PrepareRecipe|", StringComparison.Ordinal)) return true;
            if (e.GetParameter<bool>("PreparationAttempted")) return true; e.SetParameter("PreparationAttempted", true);
            if (!PreparationRecipeService.TryPrepare(actor, this, command.Substring(14), zone, e.GetParameter<InventoryTransaction>("InventoryTransaction"))) return true;
            e.Handled = true; return false;
        }
        internal bool Allows(PreparationRecipeService.Recipe recipe)
        {
            if (recipe == null || ParentEntity?.GetPart<PreparationRecipePart>() != this
                || ParentEntity.BlueprintName != recipe.Input) return false;
            var authored = (RecipeIds ?? "").Split(',');
            // Existing stacks carry these permissions even when they predate the storage recipes.
            return Array.IndexOf(authored, recipe.Id) >= 0
                || PreparationRecipeService.UsesSoundTimber(recipe.Id) && Array.IndexOf(authored, "shape_haft") >= 0
                || recipe.Id == PreparationRecipeService.FieldSatchelRecipe && Array.IndexOf(authored, "braid_binding") >= 0;
        }

        private void AddRecipeAction(InventoryActionList actions, PreparationRecipeService.Recipe recipe, Entity actor, Zone zone)
        {
            if (actions == null) return;
            InventoryAction row;
            if ((ParentEntity.GetPart<StackerPart>()?.StackCount ?? 1) < recipe.Units)
                row = actions.AddDisabled(recipe.Id, recipe.Text, "short-on-material",
                    "This recipe needs " + recipe.Units + " units in the selected stack.", '\0', 18);
            else if (recipe.Still && !AlchemyStillPart.IsNearStill(actor, zone))
                row = actions.AddDisabled(recipe.Id, recipe.Text, "still-required", "Stand beside a working alchemy still.", '\0', 18);
            else if (PreparationRecipeService.UsesSoundTimber(recipe.Id) && !PreparationRecipeService.SoundTimberReady(ParentEntity))
                row = actions.AddDisabled(recipe.Id, recipe.Text, "damaged-material", "Use sound, unburned salvaged timber.", '\0', 18);
            else if (recipe.Category == PackRecipeCategory.Storage
                && !PreparationRecipeService.StorageFits(actor, ParentEntity, recipe))
                row = actions.AddDisabled(recipe.Id, recipe.Text, "over-capacity",
                    "Make room for the finished container.", '\0', 18);
            else
                row = actions.AddAction(recipe.Id, recipe.Text, "PrepareRecipe|" + recipe.Id, '\0', 18);
            string instructions = "Uses " + recipe.Units + " " + InventoryPart.GetUnitDisplayName(ParentEntity) + "."
                + (recipe.Still && !row.IsDisabled ? " Work beside an alchemy still." : "");
            var preview = PackRecipeEffects.FromBlueprint(SeedPart.Factory, recipe.Output);
            row.AsRecipe(recipe.Category, MaterialProcessActions.Label(SeedPart.Factory, recipe.Output),
                effects: preview.Details, instructions: instructions, highlights: preview.Highlights, purpose: preview.Purpose);
        }
    }
    internal static class PreparationRecipeService
    {
        internal const string GuardRecipe = "make_camp_guard";
        internal const string PumpIntakeRecipe = "make_camp_pump_intake";
        internal const string CampBoxRecipe = "make_camp_box";
        internal const string FieldSatchelRecipe = "make_field_satchel";
        internal const string WoodenChestRecipe = "make_wooden_chest";
        private const string CampBoxBlueprint = "CampBox";

        internal sealed class Recipe
        {
            internal readonly string Id, Input, Output, Text; internal readonly int Units; internal readonly bool Still;
            internal readonly PackRecipeCategory Category;
            internal Recipe(string id, string input, string output, int units, bool still, string text, PackRecipeCategory category)
            { Id = id; Input = input; Output = output; Units = units; Still = still; Text = text; Category = category; }
        }
        internal static readonly Recipe[] Recipes = {
            new Recipe("shape_haft", "SalvagedTimber", "FieldHaftComponent", 1, false, "shape haft: 1 timber, STR cap 1", PackRecipeCategory.WeaponParts),
            new Recipe(GuardRecipe, "SalvagedTimber", FieldSiteAssignments.GuardBlueprint, 3, false, "make camp guard frame: 3 timber", PackRecipeCategory.FieldSupplies),
            new Recipe(PumpIntakeRecipe, "SalvagedTimber", "CampPumpIntake", 1, false, "make braced pump intake · 1 timber", PackRecipeCategory.FieldSupplies),
            new Recipe(CampBoxRecipe, "SalvagedTimber", CampBoxBlueprint, 4, false, "make camp box · 4 timber", PackRecipeCategory.Storage),
            new Recipe(FieldSatchelRecipe, "KnotflaxCord", "FieldSatchel", 2, false, "weave field satchel · 2 knotflax cord", PackRecipeCategory.Storage),
            new Recipe(WoodenChestRecipe, "SalvagedTimber", "BaseChest", 6, false, "make wooden chest · 6 timber", PackRecipeCategory.Storage),
            new Recipe("braid_binding", "KnotflaxCord", "PlainCordBindingComponent", 1, false, "braid binding: 1 cord, no bonus", PackRecipeCategory.WeaponParts),
            new Recipe("shape_head", "Tepuibone", "TepuiboneHeadComponent", 1, false, "cudgel head: 1 tepuibone, 1d3/-1PV", PackRecipeCategory.WeaponParts),
            new Recipe("bandage", "KnotflaxCord", "KnotflaxBandage", 1, false, "bandage: 1 cord, stops bleeding only", PackRecipeCategory.MedicalSupplies),
            new Recipe("concentrate_mendleaf", "MendleafSprig", "ConcentratedMendleaf", 2, true, "still: 2 mendleaf -> 1 vital:2", PackRecipeCategory.AlchemySupplies),
            new Recipe("detox_grove_red", "GroveRed", "CleansedGrovePulp", 1, true, "still: detox grove-red -> vital:2", PackRecipeCategory.AlchemySupplies),
        };
        internal static bool TryPrepare(Entity actor, PreparationRecipePart part, string id, Zone zone, InventoryTransaction tx)
        {
            Recipe recipe = null; foreach (var row in Recipes) if (row.Id == id) { recipe = row; break; }
            string command = "PrepareRecipe|" + id; var input = part.ParentEntity; var factory = SeedPart.Factory; string authored = part.RecipeIds;
            bool soundTimber = UsesSoundTimber(id);
            if (recipe == null || !part.Allows(recipe) || recipe.Still && !AlchemyStillPart.IsNearStill(actor, zone)
                || soundTimber && !SoundTimberReady(input)
                || recipe.Category == PackRecipeCategory.Storage && !StorageFits(actor, input, recipe))
                return PreparationActions.Reject(actor, input, command, "recipe_or_station");
            return PreparationActions.Transform(actor, input, zone, factory, tx, command, recipe.Units, new[] { recipe.Output },
                () => SeedPart.Factory == factory && part.RecipeIds == authored && part.Allows(recipe) && (!recipe.Still || AlchemyStillPart.IsNearStill(actor, zone))
                    && (!soundTimber || SoundTimberReady(input)),
                (product, _) => recipe.Id switch
                {
                    "bandage" => product.GetPart<CureTonicPart>()?.CureEffect == "BleedingEffect",
                    "concentrate_mendleaf" or "detox_grove_red" => product.GetPart<ReagentPart>()?.PropertiesRaw == "vital:2",
                    GuardRecipe => product.GetPart<FieldSiteDefensePart>() is { Authored: true, Strength: FieldSiteCoverage.RequiredStrength, Site: null }
                        && product.GetPart<PackableFixturePart>()?.Kind == CampKinds.Guard && !product.HasPart<StackerPart>(),
                    PumpIntakeRecipe => product.GetPart<CampPumpIntakePart>()?.ParentEntity == product
                        && product.GetPart<PackableFixturePart>() is { Kind: CampKinds.PumpIntake, SetTick: -1 }
                        && product.GetPart<InstallablePart>() is { Mode: InstallablePart.Portable, IsLoose: true }
                        && product.GetPart<PhysicsPart>() is { Takeable: true, Solid: false }
                        && product.GetPart<DestructiblePart>() is { Gone: false, Indestructible: false, HP: > 0 }
                        && !product.HasPart<InstallationMarkerPart>() && !product.HasPart<StackerPart>(),
                    CampBoxRecipe or WoodenChestRecipe => product.GetPart<PackableFixturePart>() is { SetTick: -1 }
                        && EmptyCarriedStorage(product)
                        && product.GetPart<DestructiblePart>() is { Gone: false, Indestructible: false, HP: > 0 }
                        && product.GetPart<InstallablePart>() is null or { Mode: InstallablePart.Portable, IsLoose: true }
                        && !product.HasPart<InstallationMarkerPart>()
                        && StorageFits(actor, input, recipe, product),
                    FieldSatchelRecipe => EmptyCarriedStorage(product) && !product.HasPart<InstallablePart>()
                        && !product.HasPart<PackableFixturePart>() && !product.HasPart<InstallationMarkerPart>()
                        && StorageFits(actor, input, recipe, product),
                    _ => product.HasPart<WeaponComponentPart>()
                },
                "You prepare " + recipe.Units + " " + InventoryPart.GetUnitDisplayName(input) + ".");
        }

        internal static bool UsesSoundTimber(string id) => id is GuardRecipe or PumpIntakeRecipe or CampBoxRecipe or WoodenChestRecipe;

        private static bool EmptyCarriedStorage(Entity product) => CarriedStorage.IsEligible(product)
            && product.GetPart<ContainerPart>() is { MaxItems: > 0, Contents: { Count: 0 } };

        internal static bool StorageFits(Entity actor, Entity material, Recipe recipe, Entity product = null)
        {
            var factory = SeedPart.Factory;
            if (factory == null) return false;
            int weight = product == null ? SiftableStockPart.Weight(factory, recipe.Output) : InventoryPart.GetItemWeight(product);
            var pack = actor?.GetPart<InventoryPart>();
            long spent = (long)HandlingService.GetWeight(material) * recipe.Units;
            return weight > 0 && CarriedStorage.FitsCombinedLoad(pack, weight, removedWeight: spent);
        }

        internal static bool SoundTimberReady(Entity input) => !input.HasEffect<BrokenEffect>()
            && !input.HasEffect<CharredEffect>() && !input.HasEffect<BurningEffect>()
            && input.GetPart<ThermalPart>()?.IsAflame != true;
    }
}
