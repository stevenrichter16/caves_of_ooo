using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public static class MorrowfastBridgeBay
    {
        public const string LiftCommand = "LiftMorrowfastBridgeBay", RelayCommand = "RelayMorrowfastBridgeBay";
        const string Bridge = "western-footbridge", Timber = "SalvagedTimber";
        const int Boards = 3, MiddleX = 24, NorthY = 13, SouthY = 14;

        internal static bool IsCommand(string command) => command == LiftCommand || command == RelayCommand;

        static bool Anchored(MorrowfastPropPart bridge, Zone zone)
        {
            if (bridge?.ComponentId != Bridge || !MorrowfastSceneRuntime.IsActive(zone)) return false;
            var owner = bridge.ParentEntity;
            return owner?.ID == "morrowfast-owner:western-footbridge" && owner.GetPart<MorrowfastPropPart>() == bridge
                && MorrowfastSceneRuntime.FindOwner(zone, Bridge) == owner && WorldResourceActions.Ground(owner, zone)
                && zone.GetEntityPosition(owner) == (MiddleX, SouthY)
                && zone.GetReadOnlyEntities().Count(e => e.ID == owner.ID) == 1;
        }

        static bool EmptyBay(Entity bridge, Zone zone)
        {
            for (int y = NorthY; y <= SouthY; y++)
            {
                var cell = zone.GetCell(MiddleX, y);
                foreach (var e in cell.Occupants)
                    if (e != bridge && !(e.ID == $"morrowfast-terrain:{MiddleX}:{y}" && e.HasTag(MorrowfastSceneRuntime.TerrainTag)))
                        return false;
            }
            return true;
        }

        static bool UsableBoard(Entity actor, Entity board) => board?.BlueprintName == Timber
            && PreparationActions.Carried(actor, board) && PreparationRecipeService.SoundTimberReady(board)
            && board.GetPart<StackerPart>() is { StackCount: > 0 };

        static string ContextBlock(MorrowfastPropPart bridge, Entity actor, Zone zone)
        {
            if (!Anchored(bridge, zone) || !MorrowfastSceneRuntime.IsValidActor(actor, zone)
                || !PreparationActions.CurrentActor(actor, zone) || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || !MorrowfastSceneRuntime.WithinOwnerReach(actor, bridge.ParentEntity, zone))
                return "Stand beside the western footbridge to work on the deck.";
            if (!EmptyBay(bridge.ParentEntity, zone)) return "The middle bay must be clear of people and loose objects.";
            return null;
        }

        static string StockBlock(Entity actor, bool lifted)
        {
            var pack = actor.GetPart<InventoryPart>();
            if (lifted)
            {
                long units = pack.Objects.Where(e => UsableBoard(actor, e) && !MaterialProcessService.IsProtected(e))
                    .Sum(e => (long)e.GetPart<StackerPart>().StackCount);
                return units >= Boards ? null : $"Carry three sound salvaged timber to relay the bay. You have {units}.";
            }
            var factory = HarvestablePart.Factory;
            if (factory == null || !HarvestablePart.CanCreateYield(factory, Timber)) return "The deck timber is unavailable.";
            int weight = SiftableStockPart.Weight(factory, Timber);
            return weight > 0 && CarriedStorage.FitsCombinedLoad(pack, (long)weight * Boards) ? null : "Make room in your pack for three boards.";
        }

        static string Passage(bool lifted) => lifted
            ? "The middle bay is open to the river. Fit three sound timber on the stringers to reopen both lanes."
            : "Three loose-laid boards rest on the middle stringers. Lift them by hand to take the timber and open a gap across both lanes. Relay three sound timber to reopen the crossing.";

        static string VisibleLoad(MorrowfastPropPart bridge, Zone zone, Entity viewer)
        {
            var order = WestBankProduceOrderPart.AtCounter(zone);
            var counter = order?.ParentEntity;
            var worker = order?.Courier;
            var here = worker == null ? null : zone.GetEntityCell(worker);
            if (worker?.ID != WestBankProduceCourierPart.CourierId || worker.GetPart<WestBankProduceCourierPart>()?.Counter != counter) return null;
            bool workerVisible = WorldResourceActions.DisclosedGroundOccupant(worker, zone, here);
            var pickup = worker.GetPart<MerchantPickupCarrierPart>()?.Buyer?.GetPart<MerchantPickupPart>();
            if (pickup?.Phase == MerchantPickupPhase.Collecting
                && pickup.DescribeReservedBridgePickup(viewer, worker, zone, MiddleX, workerVisible) is string reserved) return reserved;
            if (!workerVisible) return null;
            bool fish = pickup?.Phase == MerchantPickupPhase.Carrying && pickup.Worker == worker && pickup.Seller == viewer;
            bool bulb = order.PendingSeller == viewer && order.HasWorkFor(worker);
            var cargo = fish ? pickup.Cargo : bulb ? order.PendingCrop : null;
            if (!WorldResourceActions.Carried(worker, cargo, false)) return null;
            string side = here.X < MiddleX ? "west of" : here.X > MiddleX ? "east of" : "on";
            int held = fish ? pickup.Escrow : order.Budget;
            int destinationX = fish ? pickup.BridgeDeliveryX(zone) : zone.GetEntityPosition(counter).x;
            string timing = "";
            if (here.X != MiddleX && destinationX != MiddleX)
            {
                bool across = Math.Sign(here.X - MiddleX) == Math.Sign(destinationX - MiddleX);
                timing = across ? " She has reached the buyer’s side." : bridge.MiddleBayLifted
                    ? " She still needs the middle bay to cross." : " Lifting now would break her crossing.";
            }
            return $"Mira is {side} the middle bay with your {InventoryPart.GetUnitDisplayName(cargo)}. The order holds {held} drams." + timing;
        }

        internal static string Describe(MorrowfastPropPart bridge, DescribeContext context)
        {
            if (context?.Viewer?.HasTag("Player") != true || !Anchored(bridge, context.Zone)
                || !WorldResourceActions.DisclosedGroundOccupant(bridge.ParentEntity, context.Zone, context.Zone.GetEntityCell(bridge.ParentEntity))) return null;
            var load = VisibleLoad(bridge, context.Zone, context.Viewer);
            return load == null ? Passage(bridge.MiddleBayLifted) : Passage(bridge.MiddleBayLifted) + " " + load;
        }

        internal static void AddActions(MorrowfastPropPart bridge, Entity actor, Zone zone, InventoryActionList rows)
        {
            if (rows == null || !Anchored(bridge, zone)) return;
            bool lifted = bridge.MiddleBayLifted;
            string command = lifted ? RelayCommand : LiftCommand;
            string label = lifted ? "relay the middle bay (3 timber, reopen both lanes)" : "lift the middle bay (take 3 timber, close both lanes)";
            string block = ContextBlock(bridge, actor, zone) ?? StockBlock(actor, lifted);
            if (block != null) rows.AddDisabled(command, label, "bay-work-unavailable", block, 'b', 25);
            else rows.AddActionWithHint(command, label, command, VisibleLoad(bridge, zone, actor) ?? Passage(lifted), 'b', 25, time: ActionTime.OneAction);
        }

        internal static bool Perform(MorrowfastPropPart bridge, Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            bool relay = command == RelayCommand;
            if (tx == null || !IsCommand(command) || bridge.MiddleBayLifted != relay || ContextBlock(bridge, actor, zone) != null
                || StockBlock(actor, relay) != null) return false;
            var owner = bridge.ParentEntity;
            var start = zone.GetEntityCell(actor);
            var pack = actor.GetPart<InventoryPart>();
            if (!tx.TryClaim(owner, actor, command) || !tx.TryClaim(actor, actor, command)
                || !MaterialProcessService.ReserveInput(owner, tx)) return false;
            bool SiteCurrent() => actor.GetPart<InventoryPart>() == pack && zone.GetEntityCell(actor) == start
                && bridge.MiddleBayLifted == relay && ContextBlock(bridge, actor, zone) == null;
            if (!(relay ? SpendBoards(actor, zone, tx) : GatherBoards(actor, tx))) return false;
            tx.BeforeCommit(SiteCurrent);
            tx.ApplyAtCommit(() => bridge.MiddleBayLifted = !relay, () => bridge.MiddleBayLifted = relay);
            tx.AfterCommit(() =>
            {
                MorrowfastSceneRuntime.MarkOwnerDirty(zone, Bridge);
                MessageLog.Add(relay ? "You relay three sound boards. Both bridge lanes are open." : "You lift three boards from the middle bay. Both bridge lanes are broken.");
            });
            return true;
        }

        static bool GatherBoards(Entity actor, InventoryTransaction tx)
        {
            var pack = actor.GetPart<InventoryPart>();
            var factory = HarvestablePart.Factory;
            // Successive new units can enter one existing stack. Only its final receipt has the final count.
            var last = new Dictionary<Entity, InventoryUnitOutputReceipt>();
            for (int n = 0; n < Boards; n++)
            {
                var board = factory.CreateEntity(Timber);
                if (!CropYieldService.Fresh(board, Timber) || !PreparationRecipeService.SoundTimberReady(board)
                    || !InventoryUnitOutputReceipt.TryPlace(pack, actor, board, tx, LiftCommand, out var receipt)
                    || !UsableBoard(actor, receipt.Recipient)) return false;
                last[receipt.Recipient] = receipt;
            }
            tx.BeforeCommit(() => CarriedStorage.FitsCombinedLoad(pack, 0) && last.All(pair => pair.Value.Current() && UsableBoard(actor, pair.Key)));
            return true;
        }

        static bool SpendBoards(Entity actor, Zone zone, InventoryTransaction tx)
        {
            var pack = actor.GetPart<InventoryPart>();
            int needed = Boards;
            foreach (var item in pack.Objects.Where(e => UsableBoard(actor, e) && !MaterialProcessService.IsProtected(e)).ToArray())
            {
                var stack = item.GetPart<StackerPart>();
                var physics = item.GetPart<PhysicsPart>();
                string id = item.ID;
                int count = stack.StackCount, take = Math.Min(needed, count), left = count - take;
                bool SameItem() => item.ID == id && item.BlueprintName == Timber && item.GetPart<PhysicsPart>() == physics
                    && item.GetPart<StackerPart>() == stack;
                if (!tx.TryClaim(item, actor, RelayCommand) || !MaterialProcessService.ReserveInput(item, tx)) return false;
                for (int i = 0; i < take; i++)
                    if (!UsableBoard(actor, item) || !MaterialProcessPayment.Spend(actor, item, actor, zone, tx, SameItem)) return false;
                tx.BeforeCommit(() => SameItem() && PreparationRecipeService.SoundTimberReady(item)
                    && (left > 0 ? UsableBoard(actor, item) && stack.StackCount == left
                        : stack.StackCount == 1 && item.SpatialZone == null && physics.InInventory == null && physics.Equipped == null
                            && !pack.Objects.Any(e => e?.ID == id)));
                needed -= take;
                if (needed == 0) return true;
            }
            return false;
        }
    }

    public sealed partial class MerchantPickupPart
    {
        // When the buyer is out of sight the only known destination is the booked public stall.
        internal int BridgeDeliveryX(Zone zone)
        {
            var current = zone.GetEntityCell(Buyer);
            return WorldResourceActions.DisclosedGroundOccupant(Buyer, zone, current)
                ? current.X : MorrowfastSceneRuntime.GetAuthoredAnchor("southern-food-vendor").x;
        }

        // Use the same physical custody and two reservation marks the porter validates on pickup.
        internal string DescribeReservedBridgePickup(Entity viewer, Entity carrier, Zone zone, int middleX, bool workerVisible)
        {
            if (Seller != viewer || Worker != carrier || !CurrentZone(zone) || !BuyerCurrent(zone) || !CarrierCurrent(zone)
                || MorrowfastSceneRuntime.FindOwner(zone, "southern-food-vendor") != Buyer
                || MaterialBlueprint != FishTrapPart.FishBlueprint || !Pending(zone)) return null;
            var source = zone.GetEntityCell(Box);
            if (!WorldResourceActions.DisclosedGroundOccupant(Box, zone, source)
                || WorldResourceActions.ExactGround(zone, Box.ID) != Box) return null;
            bool sign = Box == LoadingPost;
            if (sign && Box.ID != "morrowfast-west-bridge-loading-point") return null;
            string sourceName = sign ? "at the public loading sign" : "in your camp box";
            string amount = Units == 1 ? CargoName() : Units + " " + CargoName();
            string custody = $"Your {amount} {(Units == 1 ? "is" : "are")} reserved {sourceName}.";
            string held = $"The order holds {DramAmount(Escrow)}.";
            if (!workerVisible) return custody + " " + held;
            int approach = Math.Sign(zone.GetEntityCell(carrier).X - middleX);
            int pickup = Math.Sign(LandingX - middleX);
            int delivery = Math.Sign(BridgeDeliveryX(zone) - middleX);
            bool crossToCollect = approach != 0 && pickup != 0 && approach != pickup;
            bool crossToDeliver = delivery != 0 && pickup != 0 && pickup != delivery;
            string route;
            if (approach == 0 || pickup == 0)
                route = "Mira needs the middle bay clear for pickup" + (crossToDeliver ? " and must cross after pickup to reach the delivery counter." : ".");
            else if (crossToCollect)
                route = crossToDeliver ? "Mira must cross to collect and cross back for delivery." : "Mira must cross to collect the fish.";
            else
                route = crossToDeliver ? "Mira is on the pickup bank but must cross after pickup for delivery."
                    : "Mira is already on the pickup bank." + (delivery == pickup ? " The booked counter is on that bank." : "");
            return $"{custody} {route} {held}";
        }
    }
}
