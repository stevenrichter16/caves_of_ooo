using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;
namespace CavesOfOoo.Core
{
    /// <summary>Only the explicitly authored material/recipe pairs are admitted.</summary>
    public sealed class PreparationRecipePart : Part, IInventoryActionReceiptOwner
    {
        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<PreparationRecipePart>() == this
            && CarriedFireFuel.IsCommand(command);
        public override string Name => "PreparationRecipe";
        public string RecipeIds = "";
        internal static void RestoreFlaskRecipes(Entity item)
        {
            if (item.BlueprintName == "FireClay" && !item.HasPart<PreparationRecipePart>())
                item.AddPart(new PreparationRecipePart { RecipeIds = "make_tonic_flask,make_clay_flask" });
        }
        public override bool HandleEvent(GameEvent e)
        {
            if (ParentEntity?.BlueprintName == "SalvagedTimber" && CarriedFireFuel.Handle(this, e)) return false;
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
        /// <summary>
        /// Every authored preparation recipe, as (id, material, units, product, optional partner), and the
        /// resale note for one of them. Public only so the shipped content can be audited
        /// from a test: a recipe may destroy resale worth, but the row has to say so.
        /// </summary>
        public static System.Collections.Generic.IEnumerable<(string Id, string Material, int Units, string Product, string Partner)> AuthoredRecipes()
        {
            foreach (var recipe in PreparationRecipeService.Recipes)
                yield return (recipe.Id, recipe.Input, recipe.Units, recipe.Output, recipe.Partner);
        }

        /// <summary>The product's base worth as the recipe list reads it: from the blueprint, building nothing.</summary>
        public static int ProductWorthFor(string id, CavesOfOoo.Data.EntityFactory factory)
        {
            foreach (var recipe in PreparationRecipeService.Recipes)
                if (recipe.Id == id) return PreparationRecipeService.BlueprintWorth(factory, recipe.Output);
            return -1;
        }

        public static string ResaleNoteFor(string id, CavesOfOoo.Data.EntityFactory factory, Entity input)
        {
            foreach (var recipe in PreparationRecipeService.Recipes)
                if (recipe.Id == id) return PreparationRecipeService.ResaleNote(recipe, factory, input);
            return "";
        }

        internal bool Allows(PreparationRecipeService.Recipe recipe)
        {
            if (recipe == null || ParentEntity?.GetPart<PreparationRecipePart>() != this
                || ParentEntity.BlueprintName != recipe.Input) return false;
            var authored = (RecipeIds ?? "").Split(',');
            // Existing stacks carry these permissions even when they predate the storage recipes.
            return Array.IndexOf(authored, recipe.Id) >= 0
                || recipe.Id=="sling_ball" && Array.IndexOf(authored,"make_clay_flask")>=0
                || recipe.Id.StartsWith("sling_fork_",StringComparison.Ordinal) && Array.IndexOf(authored,"braid_binding")>=0
                || PreparationRecipeService.UsesSoundTimber(recipe.Id) && Array.IndexOf(authored, "shape_haft") >= 0
                || (recipe.Id == PreparationRecipeService.FieldSatchelRecipe
                        || recipe.Id == PreparationRecipeService.BedrollRecipe
                        || recipe.Id == PreparationRecipeService.WovenTrapRecipe || recipe.Id == PreparationRecipeService.CastNetRecipe)
                    && Array.IndexOf(authored, "braid_binding") >= 0;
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
            else if (recipe.Forge && !ForgePart.IsNearForge(actor, zone))
                row = actions.AddDisabled(recipe.Id, recipe.Text, "forge-required", "Stand beside a working forge to fire the clay.", '\0', 18);
            else if (PreparationRecipeService.UsesSoundTimber(recipe.Id) && !PreparationRecipeService.SoundTimberReady(ParentEntity))
                row = actions.AddDisabled(recipe.Id, recipe.Text, "damaged-material", "Use sound, unburned salvaged timber.", '\0', 18);
            else if (recipe.Category == PackRecipeCategory.Storage
                && !PreparationRecipeService.StorageFits(actor, ParentEntity, recipe))
                row = actions.AddDisabled(recipe.Id, recipe.Text, "over-capacity",
                    "Make room for the finished container.", '\0', 18);
            else if (recipe.Partner != null)
            {
                var partners = actor.GetPart<InventoryPart>().Objects.Where(item => item?.BlueprintName == recipe.Partner
                    && PreparationRecipeService.UsableStock(actor, item)).ToList();
                if (!PreparationRecipeService.UsableStock(actor, ParentEntity))
                    row = actions.AddDisabled(recipe.Id, recipe.Text, "reserved", "Use unclaimed materials from your pack.", '\0', 18);
                else if (partners.Count == 0)
                    row = actions.AddDisabled(recipe.Id, recipe.Text, "missing-partner",
                        "Carry 1 usable " + MaterialProcessActions.Label(SeedPart.Factory, recipe.Partner) + ".", '\0', 18);
                else
                {
                    var output = PackRecipeEffects.FromBlueprint(SeedPart.Factory, recipe.Output);
                    foreach (var partner in partners)
                    {
                        string name = StorageLabels.ChoiceName(partner, includeStackCount: false);
                        var choice = actions.AddAction(recipe.Id, recipe.Text, "PrepareRecipe|" + recipe.Id + "|"
                            + PreparationActions.Escaped(partner), '\0', 18).WithRecipePartner(partner);
                        if (partners.Count > 1) choice.WithRecipeVariant(name);
                        choice.AsRecipe(recipe.Category, MaterialProcessActions.Label(SeedPart.Factory, recipe.Output),
                            effects: output.Details, highlights: output.Highlights, purpose: output.Purpose,
                            instructions: $"Use {recipe.Units} × {StorageLabels.ChoiceName(ParentEntity, false)} and 1 × {name} from your pack. The result goes in your pack. 1 turn."
                                + PreparationRecipeService.ResaleNote(recipe, SeedPart.Factory, ParentEntity, partner));
                    }
                    return;
                }
            }
            else
                row = actions.AddAction(recipe.Id, recipe.Text, "PrepareRecipe|" + recipe.Id, '\0', 18);
            string instructions = "Uses " + recipe.Units + " " + InventoryPart.GetUnitDisplayName(ParentEntity)
                + (recipe.Partner == null ? "" : " and 1 " + MaterialProcessActions.Label(SeedPart.Factory, recipe.Partner)) + "."
                + (recipe.Still ? " Work beside an alchemy still." : recipe.Forge ? " Fire it at a working forge." : "")
                + PreparationRecipeService.ResaleNote(recipe, SeedPart.Factory, ParentEntity);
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
        internal const string DoorRecipe = "make_timber_door";
        internal const string PanelRecipe = "make_timber_wall";
        internal const string WoodenHoeRecipe = "make_wooden_hoe";
        internal const string CastNetRecipe = "weave_cast_net";
        internal const string BedrollRecipe = "weave_bedroll";
        internal const string WovenTrapRecipe = "weave_fish_trap";
        private const string CampBoxBlueprint = "CampBox";

        internal sealed class Recipe
        {
            internal readonly string Id, Input, Output, Text, Partner; internal readonly int Units; internal readonly bool Still, Forge;
            internal readonly PackRecipeCategory Category;
            internal Recipe(string id, string input, string output, int units, bool still, string text, PackRecipeCategory category, bool forge = false, string partner = null)
            { Id = id; Input = input; Output = output; Units = units; Still = still; Text = text; Category = category; Forge = forge; Partner = partner; }
        }
        internal static readonly Recipe[] Recipes = {
            new Recipe("sling_frame", "SalvagedTimber", "Slingshot", 1, false, "make slingshot · 1 timber + 1 knotflax cord", PackRecipeCategory.ToolsAndGear, partner: "KnotflaxCord"),
            new Recipe("sling_ball", "FireClay", "SlingBall", 1, false, "form sling ball · 1 fire clay", PackRecipeCategory.WeaponParts),
            new Recipe("sling_brace", "SalvagedTimber", "SlingBrace", 1, false, "brace for slingshot · 1 timber + 1 choir-iron", PackRecipeCategory.WeaponParts, partner: "ChoirIron"),
            new Recipe("sling_fork_ShortBlades", "KnotflaxCord", "SlingForkShortBlades", 1, false, "short blades launcher · 1 cord + 1 field haft", PackRecipeCategory.WeaponParts, partner: "FieldHaftComponent"),
            new Recipe("sling_fork_LongBlades", "KnotflaxCord", "SlingForkLongBlades", 1, false, "long blades launcher · 1 cord + 1 field haft", PackRecipeCategory.WeaponParts, partner: "FieldHaftComponent"),
            new Recipe("sling_fork_Axes", "KnotflaxCord", "SlingForkAxes", 1, false, "axes launcher · 1 cord + 1 field haft", PackRecipeCategory.WeaponParts, partner: "FieldHaftComponent"),
            new Recipe("sling_fork_Cudgels", "KnotflaxCord", "SlingForkCudgels", 1, false, "cudgels launcher · 1 cord + 1 field haft", PackRecipeCategory.WeaponParts, partner: "FieldHaftComponent"),
            new Recipe("sling_fork_Glaives", "KnotflaxCord", "SlingForkGlaives", 1, false, "glaives launcher · 1 cord + 1 field haft", PackRecipeCategory.WeaponParts, partner: "FieldHaftComponent"),
            new Recipe("sling_fork_Cutting", "KnotflaxCord", "SlingForkCutting", 1, false, "cutting weapons launcher · 1 cord + 1 field haft", PackRecipeCategory.WeaponParts, partner: "FieldHaftComponent"),
            new Recipe("sling_fork_Improvised", "KnotflaxCord", "SlingForkImprovised", 1, false, "improvised weapons launcher · 1 cord + 1 field haft", PackRecipeCategory.WeaponParts, partner: "FieldHaftComponent"),
            new Recipe("shape_haft", "SalvagedTimber", "FieldHaftComponent", 1, false, "shape haft: 1 timber, STR cap 1", PackRecipeCategory.WeaponParts),
            new Recipe(GuardRecipe, "SalvagedTimber", FieldSiteAssignments.GuardBlueprint, 3, false, "make camp guard frame: 3 timber", PackRecipeCategory.FieldSupplies),
            new Recipe(PumpIntakeRecipe, "SalvagedTimber", "CampPumpIntake", 1, false, "make braced pump intake · 1 timber", PackRecipeCategory.FieldSupplies),
            new Recipe(CampBoxRecipe, "SalvagedTimber", CampBoxBlueprint, 4, false, "make camp box · 4 timber", PackRecipeCategory.Storage),
            new Recipe(FieldSatchelRecipe, "KnotflaxCord", "FieldSatchel", 2, false, "weave field satchel · 2 knotflax cord", PackRecipeCategory.Storage),
            new Recipe(WoodenChestRecipe, "SalvagedTimber", "BaseChest", 6, false, "make wooden chest · 6 timber", PackRecipeCategory.Storage),
            new Recipe(DoorRecipe, "SalvagedTimber", "HingedTimberDoor", 2, false, "make hinged timber door · 2 timber + 1 knotflax cord",
                PackRecipeCategory.FieldSupplies, partner: "KnotflaxCord"),
            new Recipe(PanelRecipe, "SalvagedTimber", "TimberWallPanel", 1, false, "make timber wall panel · 1 timber", PackRecipeCategory.FieldSupplies),
            new Recipe(WoodenHoeRecipe, "SalvagedTimber", "WoodenHoe", 2, false, "make wooden hoe · 2 timber", PackRecipeCategory.ToolsAndGear),
            new Recipe(CastNetRecipe, "KnotflaxCord", "KnotflaxCastNet", 2, false, "weave cast net · 2 knotflax cord", PackRecipeCategory.ToolsAndGear),
            new Recipe(BedrollRecipe, "KnotflaxCord", "CampBedroll", 3, false, "weave bedroll · 3 knotflax cord", PackRecipeCategory.FieldSupplies),
            new Recipe(WovenTrapRecipe, "KnotflaxCord", "WovenFishTrap", 3, false, "weave fish trap · 3 knotflax cord", PackRecipeCategory.FieldSupplies),
            new Recipe("make_tonic_flask", "FireClay", "TonicFlask", 1, false, "fire a tonic flask · 1 fire clay", PackRecipeCategory.AlchemySupplies, forge: true),
            new Recipe("make_clay_flask", "FireClay", "ClayFlask", 2, false, "fire a clay flask · 2 fire clay", PackRecipeCategory.AlchemySupplies, forge: true),
            new Recipe("braid_binding", "KnotflaxCord", "PlainCordBindingComponent", 1, false, "braid binding: 1 cord, no bonus", PackRecipeCategory.WeaponParts),
            new Recipe("shape_head", "Tepuibone", "TepuiboneHeadComponent", 1, false, "cudgel head: 1 tepuibone, 1d3/-1PV", PackRecipeCategory.WeaponParts),
            new Recipe("bandage", "KnotflaxCord", "KnotflaxBandage", 1, false, "bandage: 1 cord, stops bleeding only", PackRecipeCategory.MedicalSupplies),
            new Recipe("concentrate_mendleaf", "MendleafSprig", "ConcentratedMendleaf", 2, true, "still: 2 mendleaf -> 1 vital:2", PackRecipeCategory.AlchemySupplies),
            new Recipe("detox_grove_red", "GroveRed", "CleansedGrovePulp", 1, true, "still: detox grove-red -> vital:2", PackRecipeCategory.AlchemySupplies),
        };
        /// <summary>
        /// What the exchange does to the material's worth, read from the real Commerce
        /// values of the stack in hand and of the product. A recipe is allowed to destroy
        /// resale value — a bandage should be worth less than the cord it came from — but
        /// the player should not have to discover that after spending the material.
        /// Worths, not counter prices: a counter pays a fraction of either.
        /// </summary>
        internal static string ResaleNote(Recipe recipe, CavesOfOoo.Data.EntityFactory factory, Entity input, Entity partner = null)
        {
            if (recipe == null || factory == null || input == null
                || input.BlueprintName != recipe.Input || recipe.Units <= 0) return "";
            int material = (input.GetPart<CommercePart>()?.Value ?? 0) * recipe.Units;
            if (recipe.Partner != null)
                material += partner?.GetPart<CommercePart>()?.Value ?? BlueprintWorth(factory, recipe.Partner);
            if (!factory.Blueprints.ContainsKey(recipe.Output)) return "";
            int product = BlueprintWorth(factory, recipe.Output);
            if (product == 0)
                return material > 0 ? " No counter buys this one: make it to use, not to sell." : "";
            if (material == 0 || product == material) return "";
            string stock = material == 1 ? "1 dram of material becomes" : material + " drams of material become";
            // Base worth is what a counter starts from, never what it pays. Say so, or the
            // figure reads as a quotation the first shop will not honour.
            return product < material
                ? $" Worth less prepared (base worth, not a shop price): {stock} {product}."
                : $" Worth more prepared (base worth, not a shop price): {stock} {product}.";
        }

        /// <summary>
        /// The product's base worth, read from the baked blueprint. Browsing recipes must
        /// not build the finished item: that spent an entity ID on every row drawn and ran
        /// the product's construction for a reader that only wanted one number. Baking has
        /// already folded inherited Commerce values into the blueprint.
        /// </summary>
        internal static int BlueprintWorth(CavesOfOoo.Data.EntityFactory factory, string blueprint)
        {
            if (factory == null || string.IsNullOrEmpty(blueprint)
                || !factory.Blueprints.TryGetValue(blueprint, out var baked)
                || !baked.Parts.TryGetValue("Commerce", out var fields)) return 0;
            return fields != null && fields.TryGetValue(nameof(CommercePart.Value), out string raw)
                && int.TryParse(raw, System.Globalization.NumberStyles.Integer,
                    System.Globalization.CultureInfo.InvariantCulture, out int worth) ? Math.Max(0, worth) : DefaultWorth;
        }
        private static readonly int DefaultWorth = new CommercePart().Value;

        /// <summary>": camp box", read from the baked blueprint so naming the product builds nothing; "" when it has no display name.</summary>
        internal static string MadeNote(CavesOfOoo.Data.EntityFactory factory, string blueprint)
        {
            if (factory == null || string.IsNullOrEmpty(blueprint) || !factory.Blueprints.TryGetValue(blueprint, out var baked)
                || !baked.Parts.TryGetValue("Render", out var fields) || fields == null
                || !fields.TryGetValue(nameof(RenderPart.DisplayName), out string name) || string.IsNullOrWhiteSpace(name)) return "";
            return ": " + name;
        }

        internal static bool TryPrepare(Entity actor, PreparationRecipePart part, string id, Zone zone, InventoryTransaction tx)
        {
            string command = "PrepareRecipe|" + id;
            var fields = id.Split('|');
            id = fields[0];
            Recipe recipe = null; foreach (var row in Recipes) if (row.Id == id) { recipe = row; break; }
            var input = part.ParentEntity; var factory = SeedPart.Factory; string authored = part.RecipeIds;
            bool soundTimber = UsesSoundTimber(id);
            if (recipe == null || fields.Length != (recipe.Partner == null ? 1 : 2) || !part.Allows(recipe) || recipe.Still && !AlchemyStillPart.IsNearStill(actor, zone)
                || recipe.Forge && !ForgePart.IsNearForge(actor, zone)
                || soundTimber && !SoundTimberReady(input)
                || recipe.Category == PackRecipeCategory.Storage && !StorageFits(actor, input, recipe))
                return PreparationActions.Reject(actor, input, command, "recipe_or_station");
            var pack = actor?.GetPart<InventoryPart>();
            var partner = recipe.Partner == null ? null : pack?.Objects.FirstOrDefault(item => item?.BlueprintName == recipe.Partner
                && !string.IsNullOrEmpty(item.ID) && PreparationActions.Escaped(item) == fields[1]);
            bool InputsReady() => recipe.Partner == null || partner != null && zone != null
                && partner.BlueprintName == recipe.Partner && UsableStock(actor, input) && UsableStock(actor, partner)
                && !LooseStock.ListedInGroundedInventory(zone, partner, actor) && !LooseStock.ListedInGroundedInventory(zone, input, actor)
                && pack.Objects.Count(i => i?.ID == partner.ID) == 1 && pack.Objects.Count(i => i?.ID == input.ID) == 1;
            bool prepared = PreparationActions.Transform(actor, input, zone, factory, tx, command, recipe.Units, new[] { recipe.Output },
                () => InputsReady() && SeedPart.Factory == factory && part.RecipeIds == authored && part.Allows(recipe) && (!recipe.Still || AlchemyStillPart.IsNearStill(actor, zone))
                    && (!recipe.Forge || ForgePart.IsNearForge(actor, zone)) && (!soundTimber || SoundTimberReady(input)),
                (product, _) => recipe.Id switch
                {
                    "bandage" => product.GetPart<CureTonicPart>()?.CureEffect == "BleedingEffect",
                    "concentrate_mendleaf" or "detox_grove_red" => product.GetPart<ReagentPart>()?.PropertiesRaw == "vital:2",
                    "make_tonic_flask" or "make_clay_flask" => BrewingService.EmptyVessel(product),
                    CastNetRecipe => product.GetPart<CastNetPart>()?.ParentEntity == product
                        && product.GetPart<StackerPart>() is { StackCount: 1 },
                    PanelRecipe or DoorRecipe => PackableFixturePart.IsStructure(product)
                        && PackableFixturePart.IsDoorway(product) == (id == DoorRecipe) && !product.HasPart<DoorPart>()
                        && product.GetPart<PhysicsPart>() is { Takeable: true, Solid: false } physics && physics.Weight == recipe.Units
                        && product.GetPart<DestructiblePart>() is { Gone: false, HP: > 0 }
                        && !product.HasTag("Solid") && !product.HasTag("Wall")
                        && !product.HasPart<InstallationMarkerPart>() && !product.HasPart<StackerPart>(),
                    WoodenHoeRecipe => product.HasPart<HoePart>(),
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
                    BedrollRecipe => product.GetPart<PackableFixturePart>() is { Kind: CampKinds.Bedroll, SetTick: -1 }
                        && product.GetPart<PhysicsPart>() is { Takeable: true, Solid: false, Weight: 3 }
                        && !product.HasPart<BedPart>() && !product.HasPart<StackerPart>() && !product.HasPart<InstallationMarkerPart>(),
                    WovenTrapRecipe => product.GetPart<FishTrapPart>() is { Capacity: 2, Held: 0, LastTick: -1 } trap
                        && trap.ParentEntity == product
                        && product.GetPart<PackableFixturePart>() is { Kind: CampKinds.WovenFishTrap, SetTick: -1 }
                        && product.GetPart<PhysicsPart>() is { Takeable: true, Solid: false }
                        && !product.HasPart<InstallationMarkerPart>() && !product.HasPart<StackerPart>(),
                    FieldSatchelRecipe => EmptyCarriedStorage(product) && !product.HasPart<InstallablePart>()
                        && !product.HasPart<PackableFixturePart>() && !product.HasPart<InstallationMarkerPart>()
                        && StorageFits(actor, input, recipe, product),
                    "sling_frame" or "sling_ball" => product.HasPart<SlingGearPart>() && !product.HasPart<StackerPart>(),
                    _ when id.StartsWith("sling_",StringComparison.Ordinal) => product.BlueprintName==recipe.Output,
                    _ => product.HasPart<WeaponComponentPart>()
                },
                // Says what was made. It said only "You prepare 4 salvaged timber." (seen in play, 2026-12-12).
                "You prepare " + recipe.Units + " " + InventoryPart.GetUnitDisplayName(input) + (partner == null ? "" : " and 1 " + InventoryPart.GetUnitDisplayName(partner))
                    + MadeNote(factory, recipe.Output) + ".", partner);
            if (prepared && id == WoodenHoeRecipe && GuidedLesson.KnowsHoe(actor))
                tx.AfterCommit(() => GuidedLesson.Accomplish(actor, GuidedLesson.Workbench));
            return prepared;
        }

        internal static bool UsesSoundTimber(string id) => id is "sling_frame" or "sling_brace" or DoorRecipe or PanelRecipe or GuardRecipe or PumpIntakeRecipe or CampBoxRecipe or WoodenChestRecipe or WoodenHoeRecipe;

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

        internal static bool AssemblyStock(Entity item) => item != null && LooseStock.IsFree(item)
            && !item.HasPart<RentalPart>() && !item.HasTag("Rentable") && !CraftingMarkPart.IsMarked(item)
            && item.GetPart<ReserveYieldPart>() is not { Released: false } && SoundTimberReady(item);

        internal static bool UsableStock(Entity actor, Entity item) => AssemblyStock(item)
            && !string.IsNullOrEmpty(item.ID) && PreparationActions.Carried(actor, item)
            && actor.GetPart<InventoryPart>().CanConsumeOne(item);

        internal static bool SoundTimberReady(Entity input) => !input.HasEffect<BrokenEffect>()
            && !input.HasEffect<CharredEffect>() && !input.HasEffect<BurningEffect>()
            && input.GetPart<ThermalPart>()?.IsAflame != true;
    }
}
