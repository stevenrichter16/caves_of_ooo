using System;
using System.Globalization;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Any weapon or armor, and any tool or camp good with a recipe, can be taken apart for some of what it is made of. Metal is worked down beside a
    /// forge; everything else comes apart under a cutting tool. The answer is asked of the item's material, so new
    /// gear needs no recipe, and gear in an older save answers too.
    /// </summary>
    internal static class GearDismantling
    {
        internal const string Command = "DismantleGear";
        /// <summary>Blueprint tag for gear with no material of its own: Metal, Leather, Wood, Cloth, Bone or Glass.</summary>
        internal const string MadeOf = "MadeOf";
        const int MostPieces = 3;

        internal static bool IsCommand(string command) => command == Command;

        internal readonly struct Yield
        {
            internal readonly string Output; internal readonly int Count; internal readonly bool Metal;
            internal bool Timber => !Metal && Output == "SalvagedTimber";
            internal Yield(string output, int count, bool metal) { Output = output; Count = count; Metal = metal; }
        }

        internal static string Material(Entity item, EntityFactory factory)
        {
            if (factory != null && item.BlueprintName != null && factory.Blueprints.TryGetValue(item.BlueprintName, out var blueprint)
                && blueprint.Tags.TryGetValue(MadeOf, out string authored)) return authored;
            switch (item.GetPart<MaterialPart>()?.MaterialID)
            {
                case "Iron": case "Steel": return "Metal";
                case "Leather": return "Leather";
                case "Wood": return "Wood";
                case "Cloth": return "Cloth";
                case "Bone": return "Bone";
                case "Glass": case "Crystal": return "Glass";
            }
            var composition = item.GetPart<CompositionPart>();
            return new[] { "Metal", "Leather", "Wood" }.FirstOrDefault(kind => composition?.Contains(kind) == true);
        }

        /// <summary>What one unit gives back: about half its weight, never worth more than the item was.</summary>
        internal static bool TryYield(Entity item, EntityFactory factory, out Yield yield)
        {
            yield = default;
            if (item == null || factory == null) return false;
            if (!(item.HasPart<MeleeWeaponPart>() || item.HasPart<ArmorPart>())) return TryMadeYield(item, factory, out yield);
            string kind = Material(item, factory);
            int weight = item.GetPart<PhysicsPart>()?.Weight ?? 0, worth = item.GetPart<CommercePart>()?.Value ?? 0;
            // What it was really made with outranks what the ordinary piece is made of.
            var made = GearPlan.SwapOf(item);
            bool metal = made != null ? made.Remains == made.Use && item.GetPart<MaterialPart>()?.HasMaterialTag("Metal") == true : kind == "Metal";
            // As with leather below, too little to reuse still leaves its lacing.
            string[] outputs = made != null ? new[] { made.Remains, "KnotflaxCord" } : kind switch
            {
                "Metal" => new[] { "RecoveredIronBlank" },
                // Too little hide to reuse still leaves its lacing.
                "Leather" => new[] { "CuredLeatherOffcut", "KnotflaxCord" },
                "Wood" => new[] { "SalvagedTimber" },
                "Cloth" => new[] { "KnotflaxCord" },
                "Bone" => new[] { "Bone" },
                "Glass" => new[] { "CoarseGrit" },
                _ => Array.Empty<string>()
            };
            foreach (string output in outputs)
            {
                int unitWeight = Number(factory, output, "Physics", "Weight"), unitWorth = Number(factory, output, "Commerce", "Value");
                if (unitWeight < 1 || unitWeight > weight) continue;
                int count = Math.Min(MostPieces, weight / (2 * unitWeight));
                if (unitWorth > 0) count = Math.Min(count, worth / unitWorth);
                // A light material can make up a heavy piece's weight in wood; never give back more of it than went in.
                if (made != null && made.Use == output && TinkerRecipeRegistry.TryGetBuildRecipeForBlueprint(item.BlueprintName, out var recipe))
                    count = Math.Min(count, recipe.Needs[0].Count * made.Per);
                yield = new Yield(output, Math.Max(1, count), metal && output == outputs[0]);
                return true;
            }
            return false;
        }

        /// <summary>Other things built at a forge or with a knife give back about half of their main material.</summary>
        static bool TryMadeYield(Entity item, EntityFactory factory, out Yield yield)
        {
            yield = default;
            if (!TinkerRecipeRegistry.TryGetBuildRecipeForBlueprint(item.BlueprintName, out var recipe) || recipe.Needs.Count == 0
                || GearMaking.Section(recipe) == PackRecipeCategory.Materials
                || recipe.Work != GearMaking.Forge && recipe.Work != GearMaking.Cutting
                || item.GetPart<ContainerPart>()?.Contents.Count > 0) return false;
            var main = recipe.Needs[0];
            int each = main.Count / Math.Max(1, recipe.NumberMade), worth = Number(factory, main.Blueprint, "Commerce", "Value");
            if (each < 1 || worth > (item.GetPart<CommercePart>()?.Value ?? 0)) return false;
            yield = new Yield(main.Blueprint, Math.Min(MostPieces, Math.Max(1, each / 2)), recipe.Work == GearMaking.Forge);
            return true;
        }

        static int Number(EntityFactory factory, string blueprint, string part, string field)
            => factory.Blueprints.TryGetValue(blueprint, out var found) && found.Parts.TryGetValue(part, out var fields)
                && fields.TryGetValue(field, out string text)
                && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : 0;

        static bool Offered(Entity actor, Entity item, Zone zone) => PreparationActions.CurrentActor(actor, zone)
            && PreparationActions.Carried(actor, item) && !item.HasTag("NoTrade") && !item.HasTag("QuestItem")
            && !item.HasPart<RentalPart>() && !CompanionLoans.Borrowed(item) && !item.HasPart<WeaponAssemblyPart>();

        static string Describe(EntityFactory factory, Yield yield)
        {
            string name = MaterialProcessActions.Label(factory, yield.Output);
            return yield.Count == 1 ? name : yield.Count.ToString(CultureInfo.InvariantCulture) + " x " + name;
        }

        /// <summary>One line for the item sheet.</summary>
        internal static string Summary(Entity item)
        {
            const string unavailable = "Disassembly unavailable.";
            if (item == null) return unavailable;
            if (item.HasPart<WeaponAssemblyPart>() || item.HasPart<WeaponSalvagePart>())
                return WeaponSalvagePart.RecoverySummary(item) ?? unavailable;
            var factory = ForgePart.Factory;
            return TryYield(item, factory, out var yield)
                ? "Can be taken apart for " + Describe(factory, yield) + (yield.Metal ? ", beside a working forge."
                    : yield.Timber ? ", with a knife, hatchet or assembled wood axe." : ", with a cutting tool.")
                : unavailable;
        }

        internal static void AddActions(Entity actor, Entity item, Zone zone, InventoryActionList actions)
        {
            var factory = ForgePart.Factory;
            if (actions == null || !Offered(actor, item, zone) || !TryYield(item, factory, out var yield)
                // An authored way to recover this exact item says more than the general one.
                || actions.Actions.Any(action => action.RecipeCategory == PackRecipeCategory.Reclamation)) return;
            string result = Describe(factory, yield), label = "take apart for " + result;
            const string purpose = "Recover some of the material. The item and anything added to it are lost.";
            if (yield.Metal ? !ForgePart.IsNearForge(actor, zone) : MaterialCuttingWorkReceipt.ForGear(actor, item, zone, yield.Timber) == null)
                actions.AddDisabled(Command, label, yield.Metal ? "forge-required" : "cutter-required",
                    yield.Metal ? "Stand beside a working forge to work the metal down." : MaterialCuttingWorkReceipt.GearHint(yield.Timber, actor, zone), '\0', 4)
                    .AsRecipe(PackRecipeCategory.Reclamation, result, purpose: purpose);
            else
                actions.AddActionWithHint(Command, label, Command, "One action. The item is lost, with anything added to it.",
                    '\0', 4, false, ActionTime.OneAction).AsRecipe(PackRecipeCategory.Reclamation, result, purpose: purpose);
        }

        internal static bool TryAct(Entity actor, Entity item, Zone zone, string command, InventoryTransaction tx)
        {
            var factory = ForgePart.Factory;
            if (!Offered(actor, item, zone) || !TryYield(item, factory, out var yield))
                return PreparationActions.Reject(actor, item, command, "not_dismantlable");
            if (yield.Metal ? !ForgePart.IsNearForge(actor, zone) || !ForgeWorkReceipt.Begin(actor, zone, tx, command)
                : MaterialCuttingWorkReceipt.ForGear(actor, item, zone, yield.Timber)?.Begin(tx, command) != true)
                return PreparationActions.Reject(actor, item, command, yield.Metal ? "forge" : "cutter");
            string name = item.GetDisplayName(), result = Describe(factory, yield);
            return PreparationActions.Transform(actor, item, zone, factory, tx, command, 1,
                Enumerable.Repeat(yield.Output, yield.Count).ToArray(),
                () => ForgePart.Factory == factory && (!yield.Metal || ForgePart.IsNearForge(actor, zone)),
                (output, index) => output.BlueprintName == yield.Output,
                "You take apart the " + name + " and keep " + result + ".");
        }
    }
}
