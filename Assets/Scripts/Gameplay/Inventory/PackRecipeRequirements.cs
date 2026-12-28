using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>Read-only quantities for the recipe sheet. The action still
    /// owns station reach, exact payment, and recipe-specific refusals.</summary>
    internal sealed class PackRecipeRequirements
    {
        internal readonly List<string> Tools = new List<string>();
        internal readonly List<(string Name, int Have, int Need)> Ingredients = new List<(string, int, int)>();
        internal readonly List<(string Place, string Contents, string Advice, bool CanWork)> Nearby = new();
        private readonly EntityFactory _factory;
        private readonly Entity _actor;
        private readonly InventoryPart _pack;
        private readonly Entity _source;
        private Entity _probe;
        private bool _matches;

        // Read the very same input predicates as the requirements pane. In
        // discovery mode no stock is pooled, no quote is opened and no recipe is learned.
        internal static IEnumerable<InventoryAction> ForIngredient(EntityFactory factory, Entity actor, Entity item)
            => PackRecipeCatalog.Build(factory).Actions.Where(row => UsesIngredient(factory, actor, row, item));

        internal static bool UsesIngredient(EntityFactory factory, Entity actor, InventoryAction action, Entity item)
        {
            if (item == null || action?.RecipeId == null) return false;
            var result = new PackRecipeRequirements(factory, actor, null) { _probe = item };
            result.Read(action);
            return result._matches;
        }

        private PackRecipeRequirements(EntityFactory factory, Entity actor, Entity source)
        {
            _factory = factory;
            _actor = actor;
            _pack = actor?.GetPart<InventoryPart>();
            _source = source;
        }

        internal static PackRecipeRequirements Read(EntityFactory factory, Entity actor, InventoryAction action, Entity source)
        {
            if (action?.RecipeId == null) return null;
            var result = new PackRecipeRequirements(factory, actor, source);
            result.Read(action);
            return result;
        }

        // Link hand preparation and equipment recipes by the actual product, never
        // by the name shown to the player. Upgrades do not make a new item.
        internal static string BuildProduct(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (!id.StartsWith("tinker:", StringComparison.Ordinal))
                return PreparationRecipeService.Recipes.FirstOrDefault(recipe => recipe.Id == id)?.Output;
            return TinkerRecipeRegistry.TryGetRecipe(id.Substring(7), out var recipe) && GearMaking.IsBuild(recipe)
                ? recipe.Blueprint : null;
        }

        internal static int? OutputWeight(EntityFactory factory, InventoryAction action, Entity source)
        {
            if (factory == null || action?.RecipeId == null) return null;
            string id = action.RecipeId;
            string output = PreparationRecipeService.Recipes.FirstOrDefault(recipe => recipe.Id == id)?.Output;
            if (output != null) return UnitWeight(output);
            if (id == GearDismantling.Command && GearDismantling.TryYield(source, factory, out var recovery))
                return UnitWeight(recovery.Output) * recovery.Count;
            if (FindProcess(factory, id) is { } process)
            {
                long total = 0;
                for (int i = 0; i < process.OutputBlueprints.Count; i++)
                {
                    if (UnitWeight(process.OutputBlueprints[i]) is not int weight) return null;
                    total += (long)weight * process.OutputCounts[i];
                }
                return (int)Math.Min(int.MaxValue, total);
            }
            if (id == SaltCuring.Recipe) return UnitWeight(SaltCuring.Product);
            if (id == "still:bake-clay") return UnitWeight(LiquidSettlingPart.ClayBlueprint);
            if (id.StartsWith("tinker:", StringComparison.Ordinal)
                && TinkerRecipeRegistry.TryGetRecipe(id.Substring(7), out var tinker)
                && tinker.Type == "Build")
                return action.GearPlan != null && UnitWeight(tinker.Blueprint) is int usual ? action.GearPlan.Weight(usual) * Math.Max(1, tinker.NumberMade)
                    : UnitWeight(tinker.Blueprint) * Math.Max(1, tinker.NumberMade);
            if (id.StartsWith("cook:", StringComparison.Ordinal))
                return UnitWeight(source?.GetPart<CookablePart>()?.Into ?? Field(id.Substring(5), "Cookable", "Into"));
            if (id.StartsWith("botanical:", StringComparison.Ordinal))
                return UnitWeight(Field(id.Substring(10), "BotanicalProcessing", "OutputBlueprint"));
            return null;

            int? UnitWeight(string blueprint)
            {
                if (string.IsNullOrEmpty(blueprint)) return null;
                int weight = SiftableStockPart.Weight(factory, blueprint);
                return weight >= 0 ? weight : null;
            }
            string Field(string blueprint, string part, string field) =>
                factory.Blueprints.TryGetValue(blueprint, out var data) && data.Parts.TryGetValue(part, out var values)
                    && values.TryGetValue(field, out var value) ? value : null;
        }

        private static MaterialProcessDefinition FindProcess(EntityFactory factory, string id)
        {
            var process = MaterialProcessRegistry.Get(id);
            if (process != null || !id.StartsWith(SiftableStockPart.ProcessId + ":", StringComparison.Ordinal)) return process;
            string blueprint = id.Substring(SiftableStockPart.ProcessId.Length + 1);
            return factory?.Blueprints.TryGetValue(blueprint, out var source) == true
                && source.Parts.TryGetValue("SiftableStock", out var stock)
                && stock.TryGetValue("Contents", out string contents)
                ? SiftableStockPart.DeclaredDefinition(factory, blueprint, contents) : null;
        }

        private string Name(string blueprint) => MaterialProcessActions.Label(_factory, blueprint);
        private static int Units(Entity item) => item.GetPart<StackerPart>()?.StackCount ?? 1;
        private IEnumerable<Entity> Carries(Func<Entity, bool> match) =>
            _pack == null ? Enumerable.Empty<Entity>() : _pack.Objects.Where(item => item != null && _pack.CanConsumeOne(item) && match(item));

        private void Add(string name, int need, long have)
        {
            if (need > 0) Ingredients.Add((name, (int)Math.Clamp(have, 0, int.MaxValue), need));
        }

        private void Item(string blueprint, int need = 1) =>
            Match(Name(blueprint), item => item.BlueprintName == blueprint, need);

        private void Match(string label, Func<Entity, bool> match, int need = 1)
        {
            if (_probe != null) { _matches |= match(_probe); return; }
            Add(label, need, Carries(match).Sum(item => (long)Units(item)));
        }

        private void Selected(string blueprint, int need, Func<Entity, bool> acceptable)
        {
            if (_probe != null) { _matches |= _probe.BlueprintName == blueprint && acceptable(_probe); return; }
            var candidates = Carries(item => item.BlueprintName == blueprint && acceptable(item)
                && (_source == null || item == _source));
            Add(Name(blueprint), need, candidates.Select(Units).DefaultIfEmpty(0).Max());
        }

        private void Read(InventoryAction action)
        {
            string id = action.RecipeId;
            var preparation = PreparationRecipeService.Recipes.FirstOrDefault(recipe => recipe.Id == id);
            if (preparation != null)
            {
                if (preparation.Still) Tools.Add("Working alchemy still nearby");
                if (preparation.Forge) Tools.Add("Working forge nearby");
                Selected(preparation.Input, preparation.Units, item =>
                    item.GetPart<PreparationRecipePart>()?.Allows(preparation) == true
                    && (!PreparationRecipeService.UsesSoundTimber(id) || PreparationRecipeService.SoundTimberReady(item))
                    && (preparation.Partner == null || PreparationRecipeService.AssemblyStock(item)));
                if (preparation.Partner != null)
                    Match(Name(preparation.Partner), item => item.BlueprintName == preparation.Partner
                        && PreparationRecipeService.AssemblyStock(item) && (action.RecipePartner == null || item == action.RecipePartner));
                return;
            }

            var process = FindProcess(_factory, id);
            if (process != null)
            {
                ReadProcess(process, action);
                return;
            }

            int split = id.IndexOf(':');
            string family = split < 0 ? id : id.Substring(0, split);
            string key = split < 0 ? "" : id.Substring(split + 1);
            switch (family)
            {
                case "cure" when id == SaltCuring.Recipe:
                    if (_probe != null)
                    {
                        _matches = SaltCuring.FreeToCure(_probe)
                            && (_probe.BlueprintName == SaltCuring.Salt || SaltCuring.Accepts(_factory, _probe));
                        break;
                    }
                    Match("Fresh perch (either species)", item => SaltCuring.AvailableFish(_factory, _actor, item), 2);
                    Match(Name(SaltCuring.Salt), item => SaltCuring.AvailableSalt(_actor, item));
                    break;
                case "cook":
                    Tools.Add("Usable fire nearby");
                    Selected(key, _source == null ? 1 : Math.Max(1, Units(_source)), item => item.HasPart<CookablePart>());
                    break;
                case "botanical":
                    Selected(key, 1, item => item.HasPart<BotanicalProcessingPart>());
                    break;
                case "brew": ReadBrew(key); break;
                case "proofing": ReadProofing(key); break;
                case "repair":
                    if (RepairRecipeRegistry.Get(key) is { } repair)
                    {
                        string label = string.IsNullOrEmpty(repair.SubstituteName)
                            ? repair.MaterialName : repair.MaterialName + " or " + repair.SubstituteName;
                        Match(label, item => RepairMaterialPart.ReadPayment(_factory, item, repair, out _), repair.Quantity);
                    }
                    break;
                case "tinker": ReadTinker(key, action.GearPlan); break;
                case "still": ReadStill(key); break;
                case "forge":
                    if (key == "quench") Tools.Add("Working forge nearby");
                    Component("Weapon head or blade", part => WeaponForgingService.IsBladeSlot(part.Slot));
                    Component("Haft", part => WeaponForgingService.IsHaftSlot(part.Slot));
                    Component("Binding", part => WeaponForgingService.IsBindingSlot(part.Slot));
                    if (key == "quench") Match("Weapon coating", item => item.GetPart<BrewItemPart>()?.WorthLanding == true);
                    break;
                case "infuse":
                    Tools.Add("Working forge nearby");
                    Item(key);
                    Match("Compatible equipment", item => (_probe != null || PreparationActions.Carried(_actor, item))
                        && MineralPreparationPart.FitsRecipe(item, key));
                    break;
                case "LoadSpringTrap":
                    Match("Empty spring trap", item => item.GetPart<SpringTrapKitPart>() is { Loaded: "" });
                    string prefix = SpringTrapKitPart.LoadPrefix;
                    if (action.Command.StartsWith(prefix, StringComparison.Ordinal)) Item(action.Command.Substring(prefix.Length));
                    else Match("Fire moss, frost lichen, or spark root",
                        item => item.BlueprintName is "FireMoss" or "FrostLichen" or "SparkRoot");
                    break;
                case GearDismantling.Command:
                    if (GearDismantling.TryYield(_source, _factory, out var recovery))
                        Tools.Add(recovery.Metal ? "Working forge nearby" : recovery.Timber
                            ? "Knife, hatchet or assembled wood axe" : "Usable cutting tool");
                    break;
                case "field-binding":
                    Component("Replacement binding", part => WeaponForgingService.IsBindingSlot(part.Slot));
                    goto case "FieldHeadRecovery";
                case "FieldHeadRecovery":
                    Tools.Add("Usable cutting tool");
                    Match("Assembled weapon", item => item.HasPart<WeaponAssemblyPart>() && (_source == null || item == _source));
                    break;
                case WeaponSalvagePart.SalvageCommand:
                    Tools.Add("Working forge nearby");
                    Match("Assembled weapon", item => item.HasPart<WeaponAssemblyPart>() && (_source == null || item == _source));
                    break;
            }
        }

        private void Component(string name, Func<WeaponComponentPart, bool> match)
            => Match(name, item => item.GetPart<WeaponComponentPart>() is { } part && match(part));

        private void ReadProcess(MaterialProcessDefinition process, InventoryAction action)
        {
            if (_probe != null)
            {
                _matches = _probe.BlueprintName == process.SourceBlueprint
                    ? MaterialProcessPlan.PermissionPart(_probe, process) != null
                        && (process.Id != SiftableStockPart.ProcessId || _probe.HasPart<SiftableStockPart>())
                    : process.AdditionalInputBlueprints.Contains(_probe.BlueprintName)
                        && MaterialProcessTemplate.Capture(_factory, _probe.BlueprintName)?.Snapshot(_probe, true,
                            allowClayStamp: _probe.BlueprintName == "FireClay") != null;
                return;
            }
            if (action.RecipeTool != null && action.RecipeAssistTool != null)
                Tools.Add(action.RecipeTool.GetDisplayName() + " and " + action.RecipeAssistTool.GetDisplayName());
            else if (SeedFramePart.IsKnotflaxWork(process))
                Tools.Add("Hand sieve or public seed frame");
            else
            {
                string tool = process.WorkKind switch
                {
                    "ForgeCold" when AnvilPointWorkReceipt.Supports(process) => "Working forge, or anvil and sound hammer",
                    "ForgeCold" => "Working forge or installed camp bench",
                    "HandCutting" => "Usable cutting tool",
                    "Screening" => "Sound hand sieve",
                    AlchemyStillPart.WorkKind => "Working alchemy still nearby",
                    _ => null
                };
                if (tool != null) Tools.Add(tool);
            }
            var stillInput = process.WorkKind == AlchemyStillPart.WorkKind
                ? MaterialProcessTemplate.Capture(_factory, process.SourceBlueprint) : null;
            Selected(process.SourceBlueprint, process.InputCount,
                item => MaterialProcessPlan.PermissionPart(item, process) != null
                    && (process.Id != SiftableStockPart.ProcessId || item.HasPart<SiftableStockPart>())
                    && (process.WorkKind != AlchemyStillPart.WorkKind || stillInput?.Snapshot(item, true) != null));
            for (int i = 0; i < process.AdditionalInputBlueprints.Count; i++)
            {
                string blueprint = process.AdditionalInputBlueprints[i];
                var template = MaterialProcessTemplate.Capture(_factory, blueprint);
                Match(Name(blueprint), item => item != _source && item.BlueprintName == blueprint
                    && template?.Snapshot(item, true, allowClayStamp: blueprint == "FireClay") != null,
                    process.AdditionalInputCounts[i]);
            }
            if (_factory != null && MaterialProcessPlan.SingleStoredTool(_factory, process)
                && Ingredients.Any(line => line.Have < line.Need))
                ReadToolSupplies(process);
        }

        // Counts here are locations, never extra payment authority for a pack recipe.
        // Do not gather world menus here. That would replace the player's open choices.
        private void ReadToolSupplies(MaterialProcessDefinition process)
        {
            var zone = _actor?.SpatialZone;
            if (_pack == null || zone == null || !_actor.HasTag("Player") || _factory != ForgePart.Factory
                || !RouteWorkMenu.ActorReady(_actor, zone)) return;
            var here = zone.GetEntityCell(_actor);
            var context = new InventoryContext(_actor, zone);
            var inputs = new[] { process.SourceBlueprint }.Concat(process.AdditionalInputBlueprints).ToArray();
            foreach (var box in zone.GetReadOnlyEntitiesWithPart<ContainerPart>())
            {
                if (box.BlueprintName != "CampBox" || !WorldResourceActions.Nearby(_actor, box, zone)
                    || MaterialProcessService.IsProtected(box)
                    || MaterialProcessStock.Resolve(_actor, box, zone) is not { } stock || !stock.ToolBoxAccessible()) continue;
                var items = stock.Container.Contents.Where(item => inputs.Contains(item.BlueprintName)
                    && stock.Contains(item) && stock.Available(item)
                    && new TakeFromContainerCommand(box, item).Validate(context).IsValid
                    && (item.BlueprintName != process.SourceBlueprint || MaterialProcessPlan.PermissionPart(item, process) != null)
                    && MaterialProcessTemplate.Capture(_factory, item.BlueprintName)?.Snapshot(item, true,
                        allowClayStamp: item.BlueprintName == "FireClay") != null).ToArray();
                var wanted = items.Where(item =>
                {
                    var line = Ingredients[Array.IndexOf(inputs, item.BlueprintName)];
                    return line.Have < line.Need;
                }).ToArray();
                if (wanted.Length == 0) continue;

                bool CanWork(Entity source)
                {
                    var plan = MaterialProcessPlan.TryCreateFromStock(_actor, source, process.Id, zone, _factory, stock);
                    return plan != null && plan.StoredToolWeight >= 0
                        && (MaterialProcessService.TryQuote(plan, storeTool: true) != null
                            || MaterialProcessService.TryQuote(plan) != null
                            || stock.OtherToolBoxes().Any(receiver =>
                                MaterialProcessService.TryQuote(plan, storeTool: true, otherBox: receiver) != null));
                }
                bool direct = items.Any(item => item.BlueprintName == process.SourceBlueprint && CanWork(item));
                var at = zone.GetEntityCell(box);
                string bearing = at == here ? "here" : SoundingRodPart.Bearing(at.X - here.X, at.Y - here.Y);
                string contents = string.Join(", ", inputs.Where(bp => items.Any(item => item.BlueprintName == bp))
                    .Select(bp => items.Where(item => item.BlueprintName == bp).Sum(item => (long)Units(item)) + " " + Name(bp)));
                string advice = direct ? "Use this box to make the tool."
                    : _pack.MaxWeight >= 0 && (long)_pack.GetCarriedWeight() + wanted.Min(HandlingService.GetWeight) > _pack.MaxWeight
                        ? "Make room in your pack before taking supplies."
                        : "Take the missing supplies into your pack.";
                Nearby.Add(($"{stock.DisplayName} ({bearing})", contents, advice, direct));
            }
            Nearby.Sort((a, b) => a.CanWork != b.CanWork ? b.CanWork.CompareTo(a.CanWork)
                : string.Compare(a.Place, b.Place, StringComparison.Ordinal));
        }

        private void ReadBrew(string id)
        {
            var rule = BrewRuleRegistry.GetAllRules().FirstOrDefault(candidate => candidate.ID == id);
            if (rule == null) return;
            var forbidden = Tags(rule.ForbidAny);
            bool CanSupply(Entity item, string property)
            {
                var properties = item.GetPart<ReagentPart>()?.GetProperties();
                return properties != null && properties.Any(p => p.Property == property)
                    && !properties.Any(p => forbidden.Contains(p.Property, StringComparer.OrdinalIgnoreCase));
            }
            foreach (string property in Tags(rule.RequireAll))
                Match("Reagent with " + property, item => CanSupply(item, property));
            if (!BrewingService.NeedsVessel(rule.Form)) return;
            if (_probe != null) _matches |= BrewingService.EmptyVessel(_probe);
            else Add("Empty flask", 1, BrewingService.VesselCount(_actor));
        }

        private void ReadProofing(string id)
        {
            var element = ProofingRegistry.All.FirstOrDefault(candidate => candidate.Id == id);
            if (element == null) return;
            SelectedOrMatch("Reagent with " + element.Property, item => ProofingRegistry.Units(item, element) > 0);
            int needed = _source == null ? 1 : Math.Max(1, ProofingRegistry.Units(_source, element));
            if (_probe != null)
            {
                _matches |= ProofingPressActions.FlaskForRecipe(_probe, element, needed) != null;
                return;
            }
            Add("Compatible flask with room", 1, _pack?.Objects.Count(item =>
                ProofingPressActions.CompatibleFlask(_actor, item, element, needed) != null) ?? 0);
        }

        private void SelectedOrMatch(string label, Func<Entity, bool> match) =>
            Match(label, item => (_source == null || _source == item) && match(item));

        private void ReadTinker(string id, GearPlan plan)
        {
            if (!TinkerRecipeRegistry.TryGetRecipe(id, out var recipe)) return;
            if (GearMaking.WorkText(recipe, plan) is string work) Tools.Add(work);
            if (!GearMaking.IsBuild(recipe))
            {
                if (_probe != null) _matches |= GearMaking.Fits(recipe, _probe, out _, out _);
                else Match("Piece to improve", item => (_source == null || _source == item) && GearMaking.Fits(recipe, item, out _, out _));
            }
            if (_probe != null) _matches |= GearPlan.Uses(_factory, recipe, _probe.BlueprintName) && GearMaking.PlainStock(_probe);
            else foreach (var need in plan?.Needs ?? recipe.Needs)
                Add(GearMaking.MaterialName(_factory, need.Blueprint), need.Count, _actor == null ? 0 : GearMaking.Count(_actor, need.Blueprint));
        }

        private void ReadStill(string id)
        {
            Tools.Add("Working alchemy still nearby");
            bool brine = id.StartsWith("distill", StringComparison.Ordinal);
            bool clay = id == "bake-clay";
            if (_probe != null)
            {
                _matches = brine ? BrineDistillation.FitsRecipe(_probe, id == "distill-crust")
                    : _probe.GetPart<LiquidVesselPart>() is { Volume: > 0 } vessel && vessel.LiquidId == LiquidSettlingPart.Feed;
                return;
            }
            int fuel = brine ? BrineDistillation.Fuel : clay ? LiquidSettlingPart.ClayFuel : LiquidSettlingPart.FuelPerBatch;
            Tools.Add($"Lit fire with {fuel} fuel" + (brine || clay ? "" : " or a hot vent"));
            if (brine)
            {
                Add("Brine measures", BrineDistillation.Feed, _pack?.Objects
                    .Select(item => BrineDistillation.BrineMeasures(_actor, item)).DefaultIfEmpty(0).Max() ?? 0);
                Add("Separate empty flask", 1, _pack?.Objects.Count(item =>
                    BrineDistillation.CanReceive(_actor, item, id == "distill-crust")) ?? 0);
                return;
            }
            int amount = clay ? LiquidSettlingPart.ClayRatio : LiquidSettlingPart.Ratio;
            Add("Bog mire measures", amount, Carries(item =>
                !item.HasEffect<BrokenEffect>() && item.GetPart<LiquidVesselPart>()?.LiquidId == LiquidSettlingPart.Feed)
                .Select(item => item.GetPart<LiquidVesselPart>().Volume).DefaultIfEmpty(0).Max());
        }

        private static string[] Tags(string text) => (text ?? "").Split(new[] { ',', ' ', ';', '|' }, StringSplitOptions.RemoveEmptyEntries);
    }
}
