using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using UnityEngine;

namespace CavesOfOoo.Core
{
    // The owner chooses the serving locally. A remote booking repeats the
    // remembered offer, never an inventory of the box or the visitor's health.
    internal static partial class PorterMealCache
    {
        const string OfferPickup = "OfferPickupMeal|";

        // Guard and approach edits are independent of permission to eat.
        static string Draft(FieldPickupPlanPart plan) =>
            FormattableString.Invariant($"{PreparationActions.Escaped(plan.ParentEntity)}:{plan.MachinePlacement}:{plan.StoragePlacement}");

        static FieldPickupPlanPart ClayStop(Entity owner, Entity box, Zone zone)
        {
            if (zone?.ZoneID != SoddenDistrictPlan.WorksZoneID || LocalPorterReservationPart.Blocks(box)
                || PeatWorksClayOrderPart.At(zone) is { Phase: not PeatClayOrderPhase.Open }) return null;
            var plan = FieldPickupPlanPart.FindForBox(owner, box, zone, out _);
            return plan != null && WorldResourceActions.DisclosedGroundOccupant(plan.ParentEntity, zone,
                zone.GetEntityCell(plan.ParentEntity)) ? plan : null;
        }

        static string Named(Entity item) => StorageLabels.WithMark(item, InventoryPart.GetUnitDisplayName(item));

        static bool PickupSupply(Entity item, Entity box) => StoredSupply(item, box)
            && (SoddenPreparationRules.Dressing(item) || CompanionCareActions.WorkerMealHealing(item) != null);

        static bool MatchesOffer(Permit permit, Entity item, Entity box) =>
            PickupSupply(item, box) && Named(item) == permit.ItemName
            && permit.Dressing == SoddenPreparationRules.Dressing(item)
            && (permit.Dressing || permit.Healing == CompanionCareActions.WorkerMealHealing(item));

        static string OfferKey(Entity box, FieldPickupPlanPart plan, Entity food)
            => OfferPickup + Revision(box) + "|" + Draft(plan) + "|" + PreparationActions.Escaped(food)
                + "|" + Uri.EscapeDataString(Named(food)) + "|" + (SoddenPreparationRules.Dressing(food) ? "dressing" : CompanionCareActions.WorkerMealHealing(food));

        static void AddPickupOffers(Entity owner, Entity box, Zone zone, InventoryActionList rows, Entity[] supplies)
        {
            if (supplies.Length == 0 || ClayStop(owner, box, zone) is not { } plan) return;
            foreach (var item in supplies)
            {
                bool dressing = SoddenPreparationRules.Dressing(item);
                if (!dressing && CompanionCareActions.WorkerMealHealing(item) == null) continue;
                string hint = dressing
                    ? "The buyer can use one dressing here for bleeding or ordinary poison. It will not treat gas poisoning or restore HP."
                    : $"If hurt, the buyer can eat one serving from this box to {CompanionCareActions.WorkerMealDescription(item)}.";
                var row = rows.AddActionWithHint(dressing ? "OfferPickupDressing" : "OfferPickupMeal",
                    $"offer {Named(item)} at the next clay pickup", OfferKey(box, plan, item),
                    hint + " If unused, it stays here. The sale price stays the same.", priority: 17, time: ActionTime.Free);
                row.WorldMenuInput = item;
            }
        }

        static bool OfferAtStop(Entity owner, Entity box, Zone zone, string command, InventoryTransaction tx)
        {
            var plan = ClayStop(owner, box, zone);
            if (plan == null || Read(box) != null) return false;
            var food = box.GetPart<ContainerPart>().Contents.FirstOrDefault(item => PickupSupply(item, box)
                && OfferKey(box, plan, item) == command);
            if (food == null || !tx.TryClaim(food, owner, command)) return false;
            var permit = ForBox(owner, box, food, zone);
            permit.Pickup = Draft(plan);
            permit.Dressing = SoddenPreparationRules.Dressing(food);
            permit.Healing = CompanionCareActions.WorkerMealHealing(food);
            permit.ItemName = Named(food);
            permit.Source = Named(box);
            tx.BeforeCommit(() => CanManage(owner, box, zone) && Read(box) == null && ClayStop(owner, box, zone) == plan
                && PickupSupply(food, box) && OfferKey(box, plan, food) == command);
            SetOnCommit(box, JsonUtility.ToJson(permit), tx);
            tx.AfterCommit(() => MessageLog.Add($"You offer one {permit.ItemName} for the next clay pickup."));
            return true;
        }

        static Permit Offered(Entity seller, FieldPickupPlanPart plan, Zone zone)
        {
            var box = plan.Storage;
            var p = Read(box);
            return p?.Owner == seller.ID && p.Pickup == Draft(plan) && string.IsNullOrEmpty(p.Purchase)
                && AtStop(p, box, zone) ? p : null;
        }

        internal static string Terms(Entity seller, FieldPickupPlanPart plan, Zone zone, out string hint)
        {
            var p = Offered(seller, plan, zone);
            hint = p == null ? "" : p.Dressing
                ? $" Ressa may use one {p.ItemName} from {p.Source} for bleeding or ordinary poison. One extra turn."
                : $" If hurt, Ressa may eat one {p.ItemName} from {p.Source}. One extra turn.";
            return p == null ? "" : ":meal:" + plan.Storage.GetIntProperty(RevisionKey);
        }

        // Called inside the same transaction that claims the pickup box.
        internal static void Bind(Entity seller, Entity worker, FieldPickupPlanPart plan, Zone zone,
            string purchase, InventoryTransaction tx)
        {
            var box = plan.Storage;
            var prior = box.GetProperty(PermitKey);
            var revision = Revision(box);
            tx.BeforeCommit(() => box.GetProperty(PermitKey) == prior && Revision(box) == revision);
            var p = Offered(seller, plan, zone);
            if (p == null) return;
            p.Worker = worker.ID;
            p.WorkerName = worker.GetProperty("LocalPersonalName", worker.GetDisplayName());
            p.Purchase = purchase;
            SetOnCommit(box, JsonUtility.ToJson(p), tx);
        }

        internal static void Release(Entity box, string purchase, InventoryTransaction tx)
        {
            if (box == null || string.IsNullOrEmpty(purchase) || Read(box)?.Purchase != purchase) return;
            var prior = box.GetProperty(PermitKey);
            tx.BeforeCommit(() => box.GetProperty(PermitKey) == prior);
            SetOnCommit(box, null, tx);
        }

        // The sale has already paid out. Only the next action at the original
        // loading square can use this promise, and an unused offer costs no turn.
        internal static bool TryPickupServing(Entity worker, Entity seller, Entity box, Zone zone,
            string purchase, Func<bool> atPaidStop)
        {
            if (box == null || string.IsNullOrEmpty(purchase) || Read(box) is not { } permit
                || permit.Purchase != purchase) return false;
            bool Allowed() => permit.Worker == worker.ID && permit.Owner == seller?.ID && atPaidStop()
                && !LocalPorterReservationPart.Blocks(box) && !FactionManager.IsHostile(worker, seller)
                && !FactionManager.IsHostile(seller, worker);
            if (Allowed() && AtStop(permit, box, zone))
            {
                var item = box.GetPart<ContainerPart>().Contents.FirstOrDefault(i => i?.ID == permit.Item);
                var hp = permit.Dressing ? worker.GetStat("Hitpoints") : Injured(worker);
                if (hp != null && MatchesOffer(permit, item, box)
                    && UseSupply(worker, seller, zone, box, item, permit, hp, Allowed)) return true;
            }
            var tx = new InventoryTransaction();
            if (!tx.TryClaim(box, worker, PermitKey)) return false;
            try
            {
                Release(box, purchase, tx);
                tx.Commit();
            }
            finally { if (!tx.IsCommitted) tx.Rollback(); }
            return false;
        }
    }
}
