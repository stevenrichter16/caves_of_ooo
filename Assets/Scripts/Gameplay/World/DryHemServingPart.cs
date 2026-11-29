using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>The Dry Hem stove's private handoff for Pell's single serving.</summary>
    public sealed class DryHemServingPart : Part, IPostCommitInventoryActionNotification, IDescribeState, IMenuStatus
    {
        internal const string StoveComponentId = "guest-warming-stove";
        internal const string TakeAction = "WestBankTakeGuestServing";
        private const string StoveOwnerId = "morrowfast-owner:" + StoveComponentId;
        private const string TakePrefix = TakeAction + ":";
        private const string TakeLabel = "take the roasted hearthbulb";
        private const int StoveX = 33;
        private const int StoveY = 10;
        private const int ServingWeight = 1;

        [System.NonSerialized] private bool _taking;

        public override string Name => "DryHemServing";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 26;

        internal static void Ensure(Zone zone)
        {
            var stove = FindAuthoredStove(zone);
            if (stove == null) return;
            if (!stove.HasPart<InventoryPart>()) stove.AddPart(new InventoryPart { MaxWeight = ServingWeight });
            if (!stove.HasPart<DryHemServingPart>()) stove.AddPart(new DryHemServingPart());
        }

        internal static Entity AtStove(Zone zone)
        {
            var stove = FindAuthoredStove(zone);
            if (stove == null || stove.GetPart<DryHemServingPart>()?.ParentEntity != stove
                || stove.GetPart<InventoryPart>()?.ParentEntity != stove) return null;
            return stove;
        }

        private static Entity FindAuthoredStove(Zone zone)
        {
            if (!MorrowfastSceneRuntime.IsActive(zone)) return null;
            var stove = MorrowfastSceneRuntime.FindOwner(zone, StoveComponentId);
            return stove?.ID == StoveOwnerId && stove.GetPart<MorrowfastPropPart>() is { } prop
                && prop.ParentEntity == stove && prop.ComponentId == StoveComponentId
                && stove.GetPart<CampfirePart>() is { } fire && fire.ParentEntity == stove
                && stove.GetPart<PhysicsPart>() is { Takeable: false } && WorldResourceActions.Ground(stove, zone)
                && zone.GetEntityCell(stove) is { X: StoveX, Y: StoveY } cell
                && cell.Objects.Count(owner => owner.ID == StoveOwnerId) == 1 ? stove : null;
        }

        internal static bool HasServingStock(Entity stove)
            => stove?.GetPart<DryHemServingPart>()?._taking == true
                || stove?.GetPart<InventoryPart>() is { } stock && (stock.Objects.Count > 0 || stock.EquippedItems.Count > 0);

        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<DryHemServingPart>() == this
            && command?.StartsWith(TakePrefix, StringComparison.Ordinal) == true;

        public bool NotifyAfterCommit(string command) => OwnsInventoryReceipt(command);

        public string DescribeState(DescribeContext context)
        {
            var zone = context.Zone ?? ParentEntity?.SpatialZone;
            if (!VisibleStove(zone)) return null;
            var order = CurrentOrder(zone);
            if (WaitingDish(order) == null) return null;
            return context.Viewer == order.PaidSeller ? "A roasted hearthbulb is waiting for you."
                : "A roasted hearthbulb is set aside.";
        }

        public void AppendMenuStatus(DescribeContext context, List<string> lines)
        {
            if (DescribeState(context) is { } line) lines.Add(line);
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID is not ("GetInventoryActions" or "InventoryAction")) return true;
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
            if (!CanReachStove(actor, zone)) return true;
            var order = CurrentOrder(zone);
            if (order?.PaidSeller != actor || WaitingDish(order) is not { } dish) return true;

            if (e.ID == "GetInventoryActions")
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                if (CanReceive(actor, dish))
                    actions?.AddAction(TakeAction, TakeLabel, Key(actor, dish), 'v', 45, time: ActionTime.OneAction);
                else
                    actions?.AddDisabled(TakeAction, TakeLabel, "dry-hem-serving-pack-full",
                        "Make room in your pack for one serving.", 'v', 45);
                return true;
            }

            var command = e.GetStringParameter("Command");
            if (!OwnsInventoryReceipt(command) || command != Key(actor, dish)) return true;
            e.Handled = e.GetParameter<InventoryTransaction>("InventoryTransaction") is { } tx
                && Take(actor, zone, order, dish, command, tx);
            return !e.Handled;
        }

        private bool Take(Entity actor, Zone zone, WestBankProduceOrderPart order, Entity dish, string command,
            InventoryTransaction tx)
        {
            if (!CanReceive(actor, dish) || !tx.TryClaim(actor, actor, command) || !tx.TryClaim(ParentEntity, actor, command)
                || !tx.TryClaim(order.ParentEntity, actor, command) || !tx.TryClaim(dish, actor, command)) return false;

            var origin = zone.GetEntityCell(actor);
            var stove = ParentEntity;
            var stock = stove.GetPart<InventoryPart>();
            var pack = actor.GetPart<InventoryPart>();
            var dishIdentity = RouteWorkMenu.Identity(dish);
            var source = InventoryTransferSnapshot.Capture(stock);
            var destination = InventoryTransferSnapshot.Capture(pack, dish);
            tx.Do(() => _taking = true, () => _taking = false);
            tx.Do(null, source.Restore);
            tx.Do(null, destination.Restore);
            if (!source.Apply(() => stock.RemoveObject(dish)) || !destination.Apply(() => pack.AddRetrievedObject(dish)))
                return false;
            source.WatchChangedOwners(tx);
            destination.WatchChangedOwners(tx);

            tx.BeforeCommit(() => ParentEntity == stove && CanReachStove(actor, zone) && zone.GetEntityCell(actor) == origin
                && CurrentOrder(zone) == order && order.PaidSeller == actor && order.KitchenDish == dish
                && command == Key(actor, dish) && dishIdentity() && stove.GetPart<InventoryPart>() == stock
                && stock.Objects.Count == 0 && stock.EquippedItems.Count == 0 && actor.GetPart<InventoryPart>() == pack
                && WorldResourceActions.Carried(actor, dish) && Fits(actor, dish, true));
            tx.AfterCommit(() =>
            {
                _taking = false;
                MessageLog.Add("You take your roasted hearthbulb from the Dry Hem stove.");
                Diag.Record("event", "WestBankGuestServingTaken", actor, stove, new { item = dish.ID });
            });
            return true;
        }

        private static WestBankProduceOrderPart CurrentOrder(Zone zone)
        {
            var order = WestBankProduceOrderPart.AtCounter(zone);
            var counter = order?.ParentEntity;
            return counter?.ID == WestBankProduceOrderPart.PostID && WorldResourceActions.Ground(counter, zone) ? order : null;
        }

        private Entity WaitingDish(WestBankProduceOrderPart order)
        {
            var dish = order?.KitchenDish;
            return order?.PaidSeller != null && dish?.BlueprintName == "RoastedHearthbulb"
                && dish.GetPart<FoodPart>()?.ParentEntity == dish && ParentEntity.GetPart<InventoryPart>() is { } stock
                && stock.Objects.Count == 1 && stock.EquippedItems.Count == 0 && WorldResourceActions.Carried(ParentEntity, dish)
                ? dish : null;
        }

        private bool VisibleStove(Zone zone) => ParentEntity != null && AtStove(zone) == ParentEntity
            && WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, zone.GetEntityCell(ParentEntity));

        private bool CanReachStove(Entity actor, Zone zone) => actor?.HasTag("Player") == true
            && RouteWorkMenu.ActorReady(actor, zone) && VisibleStove(zone)
            && SpatialQuery.Distance(zone, actor, ParentEntity) <= 1
            && (WorldLocationContext.For(zone) is not { } world || world.ActiveZone == zone);

        private static bool CanReceive(Entity actor, Entity dish) => actor.GetPart<InventoryPart>() is { } pack
            && pack.ParentEntity == actor && !pack.Objects.Any(item => item?.ID == dish.ID)
            && !pack.EquippedItems.Values.Any(item => item?.ID == dish.ID) && Fits(actor, dish, false);

        private static bool Fits(Entity actor, Entity dish, bool alreadyCarried)
            => LocalPorterPart.FitsWeight(actor, dish, InventoryPart.GetItemWeight(dish), alreadyCarried, out _);

        private static string Key(Entity actor, Entity dish)
            => TakePrefix + Uri.EscapeDataString(actor.ID) + ":" + Uri.EscapeDataString(dish.ID);
    }
}
