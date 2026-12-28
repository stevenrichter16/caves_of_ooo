using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// The tinkering recipes, paid for with carried goods. A thing is made from its main material's row, an
    /// improvement is offered on the thing it improves, and both appear only once every material is carried.
    /// The recipe list names what is missing before that.
    /// </summary>
    internal static class GearMaking
    {
        const string MakePrefix = "MakeGear|", ImprovePrefix = "ImproveGear|";
        internal const string Forge = "Forge", Cutting = "Cutting", Fire = "Fire";
        static readonly string[] Workmanship =
        {
            SharpTinkerModification.ModTag, ReinforcedPlatingTinkerModification.ModTag, HardenedShellTinkerModification.ModTag,
            FlexweaveTinkerModification.ModTag, DuelistCutTinkerModification.ModTag, BalancedTinkerModification.ModTag
        };

        internal static bool IsCommand(string command) => command != null
            && (command.StartsWith(MakePrefix, StringComparison.Ordinal) || command.StartsWith(ImprovePrefix, StringComparison.Ordinal));

        internal static bool IsBuild(TinkerRecipe recipe) => string.Equals(recipe?.Type, "Build", StringComparison.OrdinalIgnoreCase);

        internal static PackRecipeCategory Section(TinkerRecipe recipe)
            => Enum.TryParse(recipe.Section, out PackRecipeCategory section) && section != PackRecipeCategory.None
                ? section : PackRecipeCategory.Tinkering;

        /// <summary>Plain stock only: never a borrowed, reserved, set-aside, broken or improved thing.</summary>
        internal static bool Usable(Entity actor, Entity item) => PreparationActions.Carried(actor, item)
            && actor.GetPart<InventoryPart>().CanConsumeOne(item) && PlainStock(item);

        // A stored ingredient can suggest a recipe. Only Usable stock can pay for it.
        internal static bool PlainStock(Entity item) => item != null && LooseStock.IsFree(item)
            && !item.HasTag("NoTrade") && !item.HasTag("Rentable") && !item.HasPart<RentalPart>() && !CompanionLoans.Borrowed(item)
            && item.GetPart<ReserveYieldPart>()?.Released != false && !CraftingMarkPart.IsMarked(item)
            && !item.HasEffect<BrokenEffect>() && item.GetIntProperty("ModificationCount") == 0
            // Automatic payments must never empty a vessel or discard work
            // applied outside the tinkering menu.
            && (!item.HasPart<LiquidVesselPart>() || BrewingService.EmptyVessel(item))
            && !item.Properties.ContainsKey(GearPlan.MadeWith) && !item.HasPart<IItemEnhancement>()
            && item.GetPart<WeaponTemperPart>() is not { TemperCount: > 0 }
            && item.GetPart<DippedWeaponPart>() is not { Hits: > 0 };

        internal static int Count(Entity actor, string blueprint)
        {
            int count = 0;
            foreach (var item in actor.GetPart<InventoryPart>().Objects)
                if (item?.BlueprintName == blueprint && Usable(actor, item)) count += item.GetPart<StackerPart>()?.StackCount ?? 1;
            return count;
        }

        static bool HasAll(Entity actor, GearPlan plan)
        {
            foreach (var need in plan.Needs) if (Count(actor, need.Blueprint) < need.Count) return false;
            return plan.Needs.Count > 0;
        }

        internal static bool Fits(TinkerRecipe recipe, Entity target, out ITinkerModification modification, out string reason)
        {
            modification = null; reason = "That cannot be improved this way.";
            if (target == null || IsBuild(recipe) || recipe.Needs.Count == 0
                || !TinkerModificationRegistry.TryCreate(recipe.Blueprint, out var found)) return false;
            int done = Workmanship.Count(target.HasTag);
            if (done >= MaterialTraits.Improvements(target))
            { reason = done > 1 ? "This piece has been improved as far as it will go." : "This piece has already been improved."; return false; }
            var weapon = target.GetPart<MeleeWeaponPart>();
            bool edged = weapon?.Attributes?.IndexOf("Cutting", StringComparison.Ordinal) >= 0
                || weapon?.Attributes?.IndexOf("Piercing", StringComparison.Ordinal) >= 0;
            if (found is SharpTinkerModification && !edged) { reason = "It has no edge or point to sharpen."; return false; }
            if ((found is FlexweaveTinkerModification || found is DuelistCutTinkerModification)
                && !(target.GetPart<ArmorPart>()?.AV >= 1)) { reason = "It has no armor to give up."; return false; }
            if (!found.CanApply(target, out reason)) return false;
            modification = found;
            return true;
        }

        internal static bool TimberOnly(TinkerRecipe recipe, GearPlan plan = null)
        {
            var needs = plan?.Needs ?? recipe.Needs;
            return IsBuild(recipe) && (plan?.Work ?? recipe.Work) == Cutting
                && needs.Count == 1 && needs[0].Blueprint == "SalvagedTimber";
        }

        static string WorkRefusal(Entity actor, Entity item, Zone zone, GearPlan plan) => plan.Work switch
        {
            Forge => ForgePart.IsNearForge(actor, zone) ? null : "Stand beside a working forge.",
            Cutting => MaterialCuttingWorkReceipt.ForGear(actor, item, zone, TimberOnly(plan.Recipe, plan)) != null
                ? null : MaterialCuttingWorkReceipt.GearHint(TimberOnly(plan.Recipe, plan), actor, zone),
            Fire => CookingService.StationsBeside(actor, zone).Count > 0 ? null : "Stand beside a lit fire.",
            _ => null
        };

        internal static string WorkText(TinkerRecipe recipe, GearPlan plan) => (plan?.Work ?? recipe.Work) switch
        {
            Forge => "Working forge nearby",
            Cutting => TimberOnly(recipe, plan) ? "Knife, hatchet or wood axe" : "Cutting tool",
            Fire => "Lit fire nearby", _ => null
        };

        internal static string MaterialName(EntityFactory factory, string blueprint)
            => (factory?.Blueprints.TryGetValue(blueprint, out var found) == true && found.Parts.ContainsKey("LiquidVessel")
                ? "empty " : "") + MaterialProcessActions.Label(factory, blueprint);

        internal static string MaterialText(EntityFactory factory, IReadOnlyList<(string Blueprint, int Count)> needs) => string.Join(", ",
            needs.Select(need => need.Count + " × " + MaterialName(factory, need.Blueprint)));

        internal static string Title(EntityFactory factory, TinkerRecipe recipe)
        {
            if (IsBuild(recipe)) return MaterialProcessActions.Label(factory, recipe.Blueprint);
            string title = string.IsNullOrWhiteSpace(recipe.DisplayName) ? recipe.Blueprint : recipe.DisplayName;
            return title.StartsWith("Apply ", StringComparison.OrdinalIgnoreCase) ? title.Substring(6) : title;
        }

        internal static void AddActions(Entity actor, Entity item, Zone zone, InventoryActionList actions)
        {
            var factory = ForgePart.Factory;
            if (actions == null || factory == null || !PreparationActions.CurrentActor(actor, zone) || !PreparationActions.Carried(actor, item)) return;
            bool stock = Usable(actor, item);
            bool gear = !item.HasTag("NoTrade") && !item.HasTag("Rentable") && !item.HasPart<RentalPart>() && !CompanionLoans.Borrowed(item)
                && (item.HasPart<MeleeWeaponPart>() || item.HasPart<ArmorPart>()) && LooseStock.IsFree(item);
            if (!stock && !gear) return;
            // The first carried stack of a material speaks for all of it.
            bool speaks = stock && actor.GetPart<InventoryPart>().Objects.First(e => e?.BlueprintName == item.BlueprintName && Usable(actor, e)) == item;
            string[] bindings = null;
            foreach (var recipe in TinkerRecipeRegistry.GetAllRecipes())
            {
                if (recipe.Needs.Count == 0) continue;
                if (!IsBuild(recipe))
                {
                    var usual = gear && Fits(recipe, item, out _, out _) ? GearPlan.Create(factory, recipe) : null;
                    if (usual != null && HasAll(actor, usual)) AddRow(actor, item, zone, factory, usual, actions);
                    continue;
                }
                if (!speaks || !factory.Blueprints.ContainsKey(recipe.Blueprint)) continue;
                string with = recipe.Needs[0].Blueprint == item.BlueprintName ? "" : item.BlueprintName;
                if (GearPlan.Create(factory, recipe, with) is not GearPlan plan) continue;
                if (HasAll(actor, plan)) AddRow(actor, item, zone, factory, plan, actions);
                if (!GearPlan.TakesBinding(factory, recipe)) continue;
                bindings ??= actor.GetPart<InventoryPart>().Objects.Where(e => e != null && GearPlan.IsBinding(factory, e.BlueprintName) && Usable(actor, e))
                    .Select(e => e.BlueprintName).Distinct().ToArray();
                foreach (string binding in bindings)
                    if (GearPlan.Create(factory, recipe, with, binding) is GearPlan bound && HasAll(actor, bound))
                        AddRow(actor, item, zone, factory, bound, actions);
            }
        }

        static string ImproveHint(Entity item) => MaterialTraits.Improvements(item) < 2 ? "One action. This material can be improved once."
            : Workmanship.Any(item.HasTag) ? "One action. This is the last improvement it will take." : "One action. Iron can be improved twice.";

        static void AddRow(Entity actor, Entity item, Zone zone, EntityFactory factory, GearPlan plan, InventoryActionList actions)
        {
            var recipe = plan.Recipe; bool build = IsBuild(recipe);
            string title = Title(factory, recipe), cost = MaterialText(factory, plan.Needs), refusal = WorkRefusal(actor, item, zone, plan);
            string display = (build ? "make " + plan.Label : "work in " + title).ToLowerInvariant() + ": " + cost;
            string choice = plan.Plain ? "" : "|" + plan.Swap?.Use + "|" + plan.Binding;
            string name = (build ? "MakeGear:" : "ImproveGear:") + recipe.ID + choice;
            var row = refusal != null ? actions.AddDisabled(name, display, "work-unavailable", refusal, '\0', 4)
                : actions.AddActionWithHint(name, display, (build ? MakePrefix : ImprovePrefix) + recipe.ID + choice,
                    build ? "One action. Uses up the materials." : ImproveHint(item), '\0', 4, false, ActionTime.OneAction);
            if (!build)
            {
                row.AsRecipe(Section(recipe), title, InventoryPart.GetUnitDisplayName(item),
                    TinkerModificationPreview.Describe(item, recipe.Blueprint), "Uses " + cost + ".", purpose: recipe.Description,
                    recipeId: "tinker:" + recipe.ID).WithRecipeVariant(InventoryPart.GetUnitDisplayName(item));
                return;
            }
            DescribeBuild(row, factory, plan, cost);
        }

        internal static InventoryAction Preview(EntityFactory factory, GearPlan plan, string reason)
        {
            var cost = MaterialText(factory, plan.Needs);
            var row = new InventoryActionList().AddDisabled("tinker:" + plan.Recipe.ID, plan.Label, "recipe-reference", reason);
            DescribeBuild(row, factory, plan, cost);
            return row;
        }

        static void DescribeBuild(InventoryAction row, EntityFactory factory, GearPlan plan, string cost)
        {
            var recipe = plan.Recipe;
            string title = Title(factory, recipe);
            var preview = PackRecipeEffects.FromBlueprint(factory, recipe.Blueprint, plan);
            row.AsRecipe(Section(recipe), title, recipe.NumberMade > 1 ? recipe.NumberMade + " × " + title : plan.Plain ? null : plan.Label,
                preview.Details, "Uses " + cost + "." + (plan.Plain ? GearPlan.Alternatives(factory, recipe) : ""),
                preview.Highlights, preview.Purpose, "tinker:" + recipe.ID).WithRecipeVariant(plan.Variant);
            row.RecipeListOnly = true;
            row.GearPlan = plan;
        }

        /// <summary>Whether this row would also spend <paramref name="item"/>, for the list of things it can be crafted with.</summary>
        internal static bool Spends(string command, Entity item) => TryRead(command, out var plan)
            && plan.Needs.Any(need => need.Blueprint == item?.BlueprintName) && PlainStock(item);

        // "MakeGear|recipe" for the usual materials, "MakeGear|recipe|main material|binding" for a choice of either.
        static bool TryRead(string command, out GearPlan plan)
        {
            plan = null;
            if (!IsCommand(command)) return false;
            bool build = command.StartsWith(MakePrefix, StringComparison.Ordinal);
            string[] words = command.Split('|');
            if (words.Length != 2 && (words.Length != 4 || !build || words[2].Length + words[3].Length == 0)
                || !TinkerRecipeRegistry.TryGetRecipe(words[1], out var recipe) || IsBuild(recipe) != build) return false;
            plan = words.Length == 2 ? GearPlan.Create(ForgePart.Factory, recipe) : GearPlan.Create(ForgePart.Factory, recipe, words[2], words[3]);
            return plan != null;
        }

        internal static bool TryAct(Entity actor, Entity item, Zone zone, string command, InventoryTransaction tx,
            Entity selectedIngredient = null)
        {
            var factory = ForgePart.Factory;
            bool Reject(string reason) => PreparationActions.Reject(actor, item, command, reason);
            if (factory == null || !TryRead(command, out var plan)) return Reject("unknown_recipe");
            var recipe = plan.Recipe;
            if (!PreparationActions.CurrentActor(actor, zone) || !PreparationActions.Carried(actor, item)) return Reject("unavailable");
            bool build = IsBuild(recipe);
            ITinkerModification modification = null;
            if (build ? plan.Needs[0].Blueprint != item.BlueprintName || !Usable(actor, item)
                : !LooseStock.IsFree(item) || !Fits(recipe, item, out modification, out _)) return Reject("wrong_item");
            if (!HasAll(actor, plan)) return Reject("not_enough_material");
            if (WorkRefusal(actor, item, zone, plan) != null
                || plan.Work == Forge && !ForgeWorkReceipt.Begin(actor, zone, tx, command)
                || plan.Work == Cutting && MaterialCuttingWorkReceipt.ForGear(actor, item, zone, TimberOnly(recipe, plan))?.Begin(tx, command) != true)
                return Reject("work_unavailable");
            if (!PreparationActions.Begin(actor, item, zone, tx, command)) return false;

            var pack = actor.GetPart<InventoryPart>();
            var takes = new List<(Entity Item, int Units)>();
            foreach (var need in plan.Needs)
            {
                int left = need.Count;
                // An explicit choice takes precedence over the representative
                // stack that generated this recipe row.
                foreach (var source in pack.Objects.OrderBy(e => e == selectedIngredient ? 0 : e == item ? 1 : 2))
                {
                    if (left == 0) break;
                    if (source.BlueprintName != need.Blueprint || !Usable(actor, source)) continue;
                    // The piece being improved is never its own material.
                    if (!build && source == item) continue;
                    int units = Math.Min(left, source.GetPart<StackerPart>()?.StackCount ?? 1);
                    if (!tx.TryClaim(source, actor, command)) return Reject("in_progress");
                    takes.Add((source, units));
                    left -= units;
                }
                if (left > 0) return Reject("not_enough_material");
            }

            if (selectedIngredient != null && !takes.Any(t => t.Item == selectedIngredient))
                return Reject("wrong_item");

            var products = new Entity[build ? recipe.NumberMade : 0];
            for (int i = 0; i < products.Length; i++)
            {
                if (!factory.Blueprints.ContainsKey(recipe.Blueprint)) return Reject("unknown_output");
                var product = products[i] = factory.CreateEntity(recipe.Blueprint);
                if (!PreparationActions.Fresh(product, recipe.Blueprint) || PreparationActions.HasIdentity(pack.Objects, product)
                    || !plan.Apply(product) || !tx.TryClaim(product, actor, command)) return Reject("invalid_output");
            }

            int ceiling = pack.MaxWeight < 0 ? int.MaxValue : Math.Max(pack.MaxWeight, pack.GetCarriedWeight());
            var receipt = InventoryTransferSnapshot.Capture(pack, products);
            var before = build ? null : new Piece(item);
            bool restored = false;
            Action restore = () => { if (restored) return; restored = true; before?.Restore(); receipt.Restore(); };
            tx.Do(null, restore);
            if (!receipt.Apply(() =>
            {
                foreach (var take in takes)
                    for (int i = 0; i < take.Units; i++) if (!pack.TryConsumeOne(take.Item)) return false;
                foreach (var product in products) if (!pack.AddCraftedUnit(product, out _)) return false;
                return pack.GetCarriedWeight() <= ceiling && (build || modification.Apply(item, out _));
            }) || !receipt.ClaimChanges(tx, actor, command))
            { restore(); return Reject("capacity_or_transfer"); }

            string title = plan.Label;
            PreparationActions.Complete(tx, actor, item, command, !build ? "You finish the " + item.GetDisplayName() + "."
                : recipe.NumberMade > 1 ? "You make " + recipe.NumberMade + " × " + title + "." : "You make: " + title + ".");
            return true;
        }

        /// <summary>Everything the workmanship changes can touch on a piece that is not being worn.</summary>
        sealed class Piece
        {
            readonly Entity item; readonly string name, bonuses; readonly int pen, hit, av, dv, speed, count; readonly bool counted;
            readonly string[] tags;
            internal Piece(Entity item)
            {
                this.item = item; name = item.GetPart<RenderPart>()?.DisplayName; bonuses = item.GetPart<EquippablePart>()?.EquipBonuses;
                pen = item.GetPart<MeleeWeaponPart>()?.PenBonus ?? 0; hit = item.GetPart<MeleeWeaponPart>()?.HitBonus ?? 0;
                if (item.GetPart<ArmorPart>() is ArmorPart armor) { av = armor.AV; dv = armor.DV; speed = armor.SpeedPenalty; }
                count = item.GetIntProperty("ModificationCount"); counted = item.IntProperties.ContainsKey("ModificationCount");
                tags = Workmanship.Where(tag => !item.HasTag(tag)).ToArray();
            }
            internal void Restore()
            {
                if (item.GetPart<RenderPart>() is RenderPart render) render.DisplayName = name;
                if (item.GetPart<EquippablePart>() is EquippablePart worn) worn.EquipBonuses = bonuses;
                if (item.GetPart<MeleeWeaponPart>() is MeleeWeaponPart weapon) { weapon.PenBonus = pen; weapon.HitBonus = hit; }
                if (item.GetPart<ArmorPart>() is ArmorPart armor) { armor.AV = av; armor.DV = dv; armor.SpeedPenalty = speed; }
                foreach (string tag in tags) item.Tags.Remove(tag);
                if (counted) item.SetIntProperty("ModificationCount", count); else item.IntProperties.Remove("ModificationCount");
            }
        }
    }
}
