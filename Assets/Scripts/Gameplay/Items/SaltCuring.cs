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

        internal static bool FreeToCure(Entity item)
            => !LocalPorterReservationPart.Blocks(item) && !item.HasEffect<FrozenEffect>();

        private static bool Available(Entity actor, Entity item)
            => WorldResourceActions.Carried(actor, item, single: false)
                && actor.GetPart<InventoryPart>().CanConsumeOne(item)
                && FreeToCure(item);

        internal static bool AvailableFish(EntityFactory factory, Entity actor, Entity fish)
            => Accepts(factory, fish) && Available(actor, fish);

        internal static bool AvailableSalt(Entity actor, Entity salt)
            => salt?.BlueprintName == Salt && Available(actor, salt);

        private static int Count(Entity item) => item.GetPart<StackerPart>()?.StackCount ?? 1;
        internal static bool IsCommand(string value) => value?.StartsWith(Prefix, StringComparison.Ordinal) == true;

        private const string SaltPrefix = "CureFromSalt|";
        internal static bool IsSaltCommand(string value) => value?.StartsWith(SaltPrefix, StringComparison.Ordinal) == true;

        private static string NameOf(Entity item) => StorageLabels.ChoiceName(item, includeStackCount: false);

        private static InventoryAction Offer(InventoryActionList rows, Entity fish, Entity other, Entity salt, bool fromSalt)
        {
            const string action = "salt perch for the road";
            if (other == null || salt == null)
            {
                string need = fish == null ? "2 fresh perch" : other == null ? "1 more fresh perch" : "";
                if (salt == null) need += (need.Length == 0 ? "" : " and ") + "1 pale-salt";
                string help = other == null ? " Lake or cutlass perch works."
                    : " Try shallow ore caches or barter at Wellmeet in the southern salt lands.";
                return rows.AddDisabled("SaltCure", action, "missing-ingredients", "Need " + need + "." + help + " No fire needed.");
            }

            string pair = fish == other ? "2 " + NameOf(fish) : "1 " + NameOf(fish) + " and 1 " + NameOf(other);
            string hint = "Use " + pair + " with 1 " + NameOf(salt) + ". Makes 1 lb of salt-cured perch. No fire needed.";
            string command = (fromSalt ? SaltPrefix : Prefix) + Uri.EscapeDataString(fish.ID) + "|"
                + Uri.EscapeDataString(other.ID) + "|" + Uri.EscapeDataString(salt.ID);
            bool ordinary = fish.BlueprintName == "LakePerch" && other.BlueprintName == "LakePerch";
            return rows.AddActionWithHint("SaltCure", fromSalt ? "salt " + pair : action, command, hint,
                '\0', fromSalt && ordinary ? 19 : 18, time: ActionTime.OneAction);
        }

        internal static void AddAction(Entity actor, Entity fish, EntityFactory factory, InventoryActionList rows)
        {
            if (!AvailableFish(factory, actor, fish)) return;
            var pack = actor.GetPart<InventoryPart>();
            // Prefer the selected stack, then another of its species. The preview names both fish.
            var other = Count(fish) >= 2 ? fish : pack.Objects
                .Where(item => item != fish && AvailableFish(factory, actor, item))
                .OrderByDescending(item => item.BlueprintName == fish.BlueprintName).FirstOrDefault();
            var salt = pack.Objects.FirstOrDefault(item => AvailableSalt(actor, item));
            var row = Offer(rows, fish, other, salt, false);
            var preview = PackRecipeEffects.FromBlueprint(factory, Product);
            string name = MaterialProcessActions.Label(factory, Product);
            row.AsRecipe(PackRecipeCategory.Food, name, name, preview.Details, row.IsDisabled ? row.DisabledReason : row.Hint,
                preview.Highlights, preview.Purpose, Recipe);
        }

        internal static void AddFromSalt(Entity actor, Entity salt, EntityFactory factory, InventoryActionList rows)
        {
            if (rows == null || !AvailableSalt(actor, salt)) return;
            // One choice per species pair. Fish actions still own the recipe and allow selecting a specific catch.
            var kinds = actor.GetPart<InventoryPart>().Objects.Where(item => AvailableFish(factory, actor, item))
                .GroupBy(item => item.BlueprintName).Select(group => group.Take(2).ToArray()).ToArray();
            int start = rows.Actions.Count;
            for (int i = 0; i < kinds.Length; i++)
            {
                var fish = kinds[i][0];
                var second = Count(fish) >= 2 ? fish : kinds[i].ElementAtOrDefault(1);
                if (second != null) Offer(rows, fish, second, salt, true);
                for (int j = i + 1; j < kinds.Length; j++)
                    Offer(rows, fish, kinds[j][0], salt, true);
            }
            if (rows.Actions.Count == start)
                Offer(rows, kinds.Length == 0 ? null : kinds[0][0], null, salt, true);
        }

        internal static bool TryCure(Entity actor, Entity source, Zone zone, EntityFactory factory,
            string command, InventoryTransaction tx)
        {
            bool fromSalt = IsSaltCommand(command);
            if ((!fromSalt && !IsCommand(command)) || source == null || tx == null || !WorldResourceActions.ActorCurrent(actor, zone)) return false;
            var ids = command.Split('|');
            if (ids.Length != 4) return false;
            var fish = WorldResourceActions.ExactCarried(actor, ids[1]);
            var other = WorldResourceActions.ExactCarried(actor, ids[2]);
            var salt = WorldResourceActions.ExactCarried(actor, ids[3]);
            if (source != (fromSalt ? salt : fish)) return false;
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
            // Staged payment can remove the ingredients from the pack. A late freeze or
            // porter reservation still vetoes the meal, even without another change of owner.
            tx.BeforeCommit(() => FreeToCure(fish) && FreeToCure(other) && FreeToCure(salt));
            tx.AfterCommit(() => MessageLog.Add("You pack two perch with pale-salt. The salt-cured perch weighs 1 lb."));
            return true;
        }
    }
}
