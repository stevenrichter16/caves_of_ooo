using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    internal static class SaltCuring
    {
        internal const string Product = "SaltCuredPerch";
        internal const string Salt = "PaleSalt";
        internal const string Recipe = "cure:" + Product;
        internal const string Instructions = "Pack two fresh perch with one pale-salt. Either species works. No fire needed.";
        private const string Prefix = "SaltCure|";

        // This is a recipe on the authored species. Catches in existing saves learn it too.
        internal static bool Accepts(EntityFactory factory, Entity fish)
            => fish != null && fish.GetPart<CookablePart>()?.ParentEntity == fish && fish.GetPart<FoodPart>()?.ParentEntity == fish
                && factory?.Blueprints.TryGetValue(fish.BlueprintName, out var bp) == true
                && bp.Tags.TryGetValue("CuresTo", out string product) && product == Product;

        private static bool Available(Entity actor, Entity item)
            => WorldResourceActions.Carried(actor, item, single: false)
                && actor.GetPart<InventoryPart>().CanConsumeOne(item)
                && !LocalPorterReservationPart.Blocks(item) && !item.HasEffect<FrozenEffect>();

        internal static bool AvailableFish(EntityFactory factory, Entity actor, Entity fish)
            => Accepts(factory, fish) && Available(actor, fish);

        internal static bool AvailableSalt(Entity actor, Entity salt)
            => salt?.BlueprintName == Salt && Available(actor, salt);

        private static int Count(Entity item) => item.GetPart<StackerPart>()?.StackCount ?? 1;
        internal static bool IsCommand(string value) => value?.StartsWith(Prefix, StringComparison.Ordinal) == true;

        internal static void AddAction(Entity actor, Entity fish, EntityFactory factory, InventoryActionList rows)
        {
            if (!Accepts(factory, fish) || !Available(actor, fish)) return;
            var pack = actor.GetPart<InventoryPart>();
            // Prefer the selected stack, then another of its species. The preview names both fish.
            var other = Count(fish) >= 2 ? fish : pack.Objects
                .Where(item => item != fish && AvailableFish(factory, actor, item))
                .OrderByDescending(item => item.BlueprintName == fish.BlueprintName).FirstOrDefault();
            var salt = pack.Objects.FirstOrDefault(item => AvailableSalt(actor, item));
            var preview = PackRecipeEffects.FromBlueprint(factory, Product);
            string name = MaterialProcessActions.Label(factory, Product);
            InventoryAction row;
            if (other == null || salt == null)
                row = rows.AddDisabled("SaltCure", "salt perch for the road", "missing-ingredients", Instructions);
            else
            {
                string ingredients = fish.BlueprintName == other.BlueprintName
                    ? "2 " + fish.GetDisplayName(includeStackCount: false) : "1 " + fish.GetDisplayName(includeStackCount: false) + " and 1 " + other.GetDisplayName(includeStackCount: false);
                string hint = "Use " + ingredients + " and 1 pale-salt. Makes one 1 lb meal.";
                string command = Prefix + Uri.EscapeDataString(fish.ID) + "|" + Uri.EscapeDataString(other.ID)
                    + "|" + Uri.EscapeDataString(salt.ID);
                row = rows.AddActionWithHint("SaltCure", "salt perch for the road", command, hint, '\0', 18, time: ActionTime.OneAction);
            }
            row.AsRecipe(PackRecipeCategory.Food, name, name, preview.Details, row.Hint ?? Instructions,
                preview.Highlights, preview.Purpose, Recipe);
        }

        internal static bool TryCure(Entity actor, Entity fish, Zone zone, EntityFactory factory,
            string command, InventoryTransaction tx)
        {
            if (!IsCommand(command) || tx == null || !WorldResourceActions.ActorCurrent(actor, zone)) return false;
            var ids = command.Split('|');
            if (ids.Length != 4 || WorldResourceActions.ExactCarried(actor, ids[1]) != fish) return false;
            var other = WorldResourceActions.ExactCarried(actor, ids[2]);
            var salt = WorldResourceActions.ExactCarried(actor, ids[3]);
            var pack = actor.GetPart<InventoryPart>();
            bool Ready() => AvailableFish(factory, actor, fish) && AvailableFish(factory, actor, other)
                && (other != fish || Count(fish) >= 2) && AvailableSalt(actor, salt)
                && salt != fish && salt != other && actor.GetPart<InventoryPart>() == pack;
            if (!Ready() || !tx.TryClaim(actor, actor, command) || !tx.TryClaim(fish, actor, command)
                || !tx.TryClaim(other, actor, command) || !tx.TryClaim(salt, actor, command)) return false;

            var meal = factory.CreateEntity(Product);
            if (meal?.BlueprintName != Product || meal.GetPart<FoodPart>()?.ParentEntity != meal
                || meal.GetPart<PhysicsPart>() is not { Takeable: true, InInventory: null, Equipped: null }
                || meal.SpatialZone != null || Count(meal) != 1 || !Ready()) return false;
            var payment = InventoryTransferSnapshot.Capture(pack, meal);
            tx.Do(null, payment.Restore);
            if (!payment.Apply(() => pack.TryStageConsumeOne(fish, tx) && pack.TryStageConsumeOne(other, tx)
                && pack.TryStageConsumeOne(salt, tx) && pack.AddObject(meal))
                || !payment.ClaimChanges(tx, actor, command)) return false;
            payment.WatchChangedOwners(tx);
            tx.AfterCommit(() => MessageLog.Add("You pack two perch with pale-salt. The salt-cured perch weighs 1 lb."));
            return true;
        }
    }
}
