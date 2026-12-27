using System;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public sealed partial class WestBankProduceOrderPart
    {
        private const string KitchenPrefix = "WestBankKitchen:";
        private const string KitchenSend = "WestBankDeliverToDryHem";
        private const string KitchenReturn = "WestBankReturnDryHemStock";

        public Entity KitchenRunner;
        public Entity KitchenDish;
        public string KitchenAttempt;
        public string KitchenNote;
        public bool KitchenReturning;

        private static bool IsKitchenCommand(string command)
            => command?.StartsWith(KitchenPrefix, StringComparison.Ordinal) == true;

        private bool PaidOrder(Zone zone) => zone?.ZoneID == MorrowfastSceneRuntime.ZoneID && ActiveZone(zone)
            && CounterCurrent(zone) && Budget == 0 && PaidSeller != null && ReceivedCrop != null
            && PendingCrop == null && PendingSeller == null && KitchenDish == null;

        private bool PaidBulbAtCounter() => IsRawBulb(ReceivedCrop) && Count(ReceivedCrop) == 1
            && ParentEntity.GetPart<InventoryPart>() is { Objects: { Count: 1 }, EquippedItems: { Count: 0 } } stock
            && stock.Objects[0] == ReceivedCrop && WorldResourceActions.Carried(ParentEntity, ReceivedCrop);

        private string KitchenOrderStatus(DescribeContext context)
        {
            if (KitchenDish != null) return "Pell’s order is filled. The Dry Hem prepared the hearthbulb.";
            if (KitchenRunner != null)
                return context.Viewer == PaidSeller && !string.IsNullOrEmpty(KitchenNote)
                    && CellStatusReadout.IsDisclosedCell(context.Zone, context.Zone?.GetEntityCell(KitchenRunner))
                    ? KitchenNote : "Pell’s paid hearthbulb is assigned to a Dry Hem runner.";
            return PaidBulbAtCounter()
                ? "Pell’s order is filled. Ask Mira or Nell to take the bulb to The Dry Hem."
                : "Pell’s order is filled. The paid bulb is away from the counter.";
        }

        private void AddKitchenRows(Entity seller, Entity courier, Zone zone, InventoryActionList actions)
        {
            if (!PaidOrder(zone) || seller != PaidSeller || actions == null) return;
            if (KitchenRunner == courier && !KitchenReturning)
            {
                bool carrying = WorldResourceActions.Carried(courier, ReceivedCrop);
                actions.AddActionWithHint(KitchenReturn, carrying ? "return Pell’s bulb to the counter" : "cancel the kitchen delivery",
                    KitchenKey(seller, courier, returning: true), KitchenNote, 'j', 45, time: ActionTime.OneAction);
            }
            else if (KitchenRunner == null && PaidBulbAtCounter() && BuyerPresent(zone))
            {
                string label = "bring Pell’s bulb to The Dry Hem";
                var stove = DryHemServingPart.AtStove(zone);
                if (stove == null)
                    actions.AddDisabled(KitchenSend, label, "dry-hem-stove-unavailable",
                        "The Dry Hem needs its warming stove.", 'j', 45);
                else if (!CookStockEmpty(stove))
                    actions.AddDisabled(KitchenSend, label, "dry-hem-serving-full",
                        "Make room for one serving at the warming stove.", 'j', 45);
                else if (CarrierBlocker(courier, zone) is string reason)
                    actions.AddDisabled(KitchenSend, label, "dry-hem-runner-unavailable", reason, 'j', 45);
                else if (WorkRoute(courier, zone) == null)
                    actions.AddDisabled(KitchenSend, label, "dry-hem-runner-unavailable", RouteBlocker(courier, zone), 'j', 45);
                else
                    actions.AddActionWithHint(KitchenSend, label, KitchenKey(seller, courier, returning: false),
                        "The runner carries the paid bulb to the warming stove and roasts it. Open the guesthouse door for them.",
                        'j', 45, time: ActionTime.OneAction);
            }
        }

        private bool BookKitchen(Entity seller, Entity courier, Zone zone, string command, InventoryTransaction tx)
        {
            if (!PaidOrder(zone) || seller != PaidSeller || !AtCourier(seller, courier, zone)
                || !tx.TryClaim(ParentEntity, seller, command) || !tx.TryClaim(courier, seller, command)
                || !tx.TryClaim(ReceivedCrop, seller, command)) return false;
            if (command == KitchenKey(seller, courier, returning: true) && KitchenRunner == courier && !KitchenReturning)
            {
                bool carrying = WorldResourceActions.Carried(courier, ReceivedCrop);
                ChangeKitchen(tx, carrying ? courier : null, carrying, KitchenAttempt);
                tx.BeforeCommit(() => PaidOrder(zone) && AtCourier(seller, courier, zone)
                    && (carrying ? KitchenRunner == courier && WorldResourceActions.Carried(courier, ReceivedCrop)
                        : KitchenRunner == null && !WorldResourceActions.Carried(courier, ReceivedCrop)));
                tx.AfterCommit(() => MessageLog.Add(carrying ? $"{CourierName(courier)} will take Pell’s bulb back to the counter."
                    : "You cancel the kitchen delivery."));
                return true;
            }
            if (command != KitchenKey(seller, courier, returning: false) || KitchenRunner != null) return false;
            var stove = DryHemServingPart.AtStove(zone);
            bool CanStart() => PaidOrder(zone) && AtCourier(seller, courier, zone) && CookStockEmpty(stove)
                && DryHemServingPart.AtStove(zone) == stove && BuyerPresent(zone) && PaidBulbAtCounter()
                && FitsOne(courier) && LocalPorterPart.CanDoLocalWork(courier, zone) && WorkRoute(courier, zone) != null;
            if (!CanStart()) return false;
            ChangeKitchen(tx, courier, false, Guid.NewGuid().ToString("N"));
            tx.BeforeCommit(() => KitchenRunner == courier && CanStart());
            tx.AfterCommit(() => MessageLog.Add($"{CourierName(courier)} will bring Pell’s bulb to the warming stove."));
            return true;
        }

        private bool AdvanceKitchen(Entity courier, Zone zone)
        {
            var crop = ReceivedCrop;
            var stove = DryHemServingPart.AtStove(zone);
            string name = CourierName(courier);
            bool Current() => PaidOrder(zone) && KitchenRunner == courier && ReceivedCrop == crop
                && CourierPresent(courier, zone) && LocalPorterPart.CanDoLocalWork(courier, zone);
            bool PauseKitchen(string message) { KitchenNote = message; return true; }
            if (!Current()) return PauseKitchen($"{name} is holding the Dry Hem delivery.");
            bool carrying = WorldResourceActions.Carried(courier, crop);
            if (!carrying && !PaidBulbAtCounter())
                return PauseKitchen("The paid hearthbulb is away from the counter.");
            if (!KitchenReturning && (!BuyerPresent(zone) || !CookStockEmpty(stove)))
                return PauseKitchen($"{name} is waiting for the Dry Hem’s warming stove.");

            bool cook = carrying && !KitchenReturning;
            bool Ready() => Current() && (carrying ? CourierCanCarry(courier, crop, zone)
                && WorldResourceActions.Carried(courier, crop) : FitsOne(courier) && PaidBulbAtCounter())
                && (KitchenReturning || (BuyerPresent(zone) && DryHemServingPart.AtStove(zone) == stove && CookStockEmpty(stove)));
            var route = !cook ? WorkRoute(courier, zone)
                : LocalPorterPart.RouteToCell(courier, zone.GetEntityCell(stove), zone, c => CanWorkAtStove(courier, zone, stove, c));
            if (route == null)
                return PauseKitchen(cook ? $"{name} is waiting for a clear way to the warming stove. Check the guesthouse door."
                    : $"{name} is waiting for room at the produce counter.");
            if (route.Count > 0)
            {
                if (!Step(courier, zone, route[0], Ready)) return PauseKitchen($"{name} is waiting for a clear step.");
                KitchenNote = null;
                return true;
            }

            bool Arrived() => Ready() && (cook ? CanWorkAtStove(courier, zone, stove, zone.GetEntityCell(courier))
                : zone.GetEntityPosition(courier) == (X - 1, Y));
            using var action = ActionResolutionGuard.TryEnterAction(courier);
            if (action == null || !Arrived()) return true;
            var tx = new InventoryTransaction();
            try
            {
                bool staged = cook ? StageKitchenCook(courier, crop, stove, zone, tx)
                    : StageKitchenCounter(courier, crop, zone, carrying, tx);
                if (staged) { tx.Commit(); return true; }
            }
            catch (Exception error)
            {
                Diag.Record("event", "DryHemWorkInterrupted", courier, crop,
                    new { error = error.GetType().Name });
                if (tx.IsCommitted) return true;
            }
            finally { if (!tx.IsCommitted) tx.Rollback(); }
            return PauseKitchen($"{name} will wait with the paid hearthbulb.");
        }

        private bool StageKitchenCounter(Entity courier, Entity crop, Zone zone, bool returning, InventoryTransaction tx)
        {
            var buyer = ParentEntity;
            var from = returning ? courier : buyer;
            var to = returning ? buyer : courier;
            var pack = from.GetPart<InventoryPart>();
            var target = to.GetPart<InventoryPart>();
            if (target == null || pack == null || !IsRawBulb(crop) || Count(crop) != 1
                || !tx.TryClaim(crop, courier, KitchenReturn) || !tx.TryClaim(ParentEntity, courier, KitchenReturn)
                || !MoveSingle(pack, target, crop, tx)) return false;
            if (returning) ChangeKitchen(tx, null, false, KitchenAttempt);
            tx.BeforeCommit(() => PaidOrder(zone) && ReceivedCrop == crop && WorldResourceActions.Carried(to, crop)
                && zone.GetEntityPosition(courier) == (X - 1, Y) && LocalPorterPart.CanDoLocalWork(courier, zone)
                && from.GetPart<InventoryPart>() == pack && to.GetPart<InventoryPart>() == target
                && (returning ? KitchenRunner == null && PaidBulbAtCounter()
                    : KitchenRunner == courier && CourierCanCarry(courier, crop, zone)
                        && BuyerPresent(zone) && DryHemServingPart.AtStove(zone) != null));
            tx.AfterCommit(() => MessageLog.Add(returning ? $"{CourierName(courier)} returns the same bulb to Pell’s counter."
                : $"{CourierName(courier)} takes the paid hearthbulb from Pell’s counter."));
            return true;
        }

        private static bool CanWorkAtStove(Entity courier, Zone zone, Entity stove, Cell at)
        {
            var heat = zone.GetEntityCell(stove);
            if (at == null || heat == null || Math.Abs(at.X - heat.X) + Math.Abs(at.Y - heat.Y) != 1) return false;
            var room = MorrowfastSceneRuntime.GetRoomAt(zone, heat.X, heat.Y);
            return room != null && MorrowfastSceneRuntime.GetRoomAt(zone, at.X, at.Y) == room
                && LocalPorterPart.ClearStep(courier, zone, at);
        }

        private bool StageKitchenCook(Entity courier, Entity crop, Entity stove, Zone zone, InventoryTransaction tx)
        {
            var stationPack = stove.GetPart<InventoryPart>();
            var runnerPack = courier.GetPart<InventoryPart>();
            bool AtHeat() => ActiveZone(zone) && CounterCurrent(zone) && CourierPresent(courier, zone)
                && CanWorkAtStove(courier, zone, stove, zone.GetEntityCell(courier)) && LocalPorterPart.CanDoLocalWork(courier, zone)
                && DryHemServingPart.AtStove(zone) == stove && stove.GetPart<InventoryPart>() == stationPack
                && courier.GetPart<InventoryPart>() == runnerPack && BuyerPresent(zone)
                && Budget == 0 && PaidSeller != null && ReceivedCrop == crop;
            if (!AtHeat() || !CookStockEmpty(stove) || !tx.TryClaim(ParentEntity, courier, KitchenSend)
                || !CookingService.TryCookOneAt(courier, crop, zone, stove, MaterialReactionResolver.Factory, tx, out var dish)
                || !CookStockEmpty(stove) || !MoveSingle(runnerPack, stationPack, dish, tx)) return false;
            string rawId = crop.ID;
            string dishId = dish.ID;
            ChangeKitchen(tx, null, false, KitchenAttempt);
            tx.Do(() => KitchenDish = dish, () => KitchenDish = null);
            tx.BeforeCommit(() => AtHeat() && KitchenRunner == null && KitchenDish == dish
                && crop.ID == rawId && dish.ID == dishId && crop.SpatialZone == null
                && crop.GetPart<PhysicsPart>()?.InInventory == null
                && dish.BlueprintName == Cooked && dish.GetPart<FoodPart>() != null && Count(dish) == 1
                && stationPack.Objects.Count == 1 && stationPack.Objects[0] == dish
                && WorldResourceActions.Carried(stove, dish));
            tx.AfterCommit(() =>
            {
                MessageLog.Add("Pell has set aside the roasted hearthbulb for you at the warming stove.");
                Diag.Record("event", "DryHemServingReady", courier, stove, new { raw = rawId, dish = dishId });
            });
            return true;
        }

        private static bool CookStockEmpty(Entity stove)
            => stove?.GetPart<InventoryPart>() is { Objects: { Count: 0 }, EquippedItems: { Count: 0 } };

        private void ChangeKitchen(InventoryTransaction tx, Entity runner, bool returning, string attempt)
        {
            var previous = KitchenRunner;
            bool wasReturning = KitchenReturning;
            string oldNote = KitchenNote, oldAttempt = KitchenAttempt;
            tx.Do(() => { KitchenRunner = runner; KitchenReturning = returning; KitchenAttempt = attempt; KitchenNote = null; },
                () => { KitchenRunner = previous; KitchenReturning = wasReturning; KitchenAttempt = oldAttempt; KitchenNote = oldNote; });
        }

        private string KitchenKey(Entity seller, Entity courier, bool returning)
            => $"{KitchenPrefix}{returning}:{seller.ID}:{courier.ID}:{ReceivedCrop?.ID}:{KitchenAttempt}";
    }
}
