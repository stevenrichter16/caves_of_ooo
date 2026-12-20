using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    // Private, opt-in diagnostics only. Record IDs and scalars, never game
    // graphs. An aborted inventory transaction must leave no business entry.
    internal static class FreightTrace
    {
        const string Channel = "freight";

        internal static void Window(Entity worker, Entity home, string service, string order,
            int revision, int window, int next, ServiceHold hold)
        {
            if (!Diag.IsRecordEnabled(Channel, "Window")) return;
            Diag.Record(Channel, "Window", worker, home, new
            {
                seed = WorldLocationContext.For(home?.SpatialZone)?.WorldSeed, tick = WorldClock.CurrentTick,
                service, order, revision, window, next, hold = hold.ToString(),
                occupiedBy = worker?.GetPart<JourneyPart>()?.WorkID
            });
        }

        internal static void Sale(InventoryTransaction tx, CommercialOrderPart order, CommercialPhase from)
        {
            if (!Diag.IsRecordEnabled(Channel, "Order")) return;
            tx.AfterCommit(() =>
            {
                var trip = order.Worker?.GetPart<JourneyPart>();
                var gear = order.Worker?.GetPart<CargoAssignmentPart>();
                Diag.Record(Channel, "Order", order.Worker, order.Buyer, new
                {
                    seed = WorldLocationContext.For(order.Buyer?.SpatialZone)?.WorldSeed, tick = WorldClock.CurrentTick,
                    order.OrderID, order.DutyID, order.SellerID, order.LotID, order.Units, order.Purpose,
                    from = from.ToString(), to = order.Phase.ToString(), order.Deadline,
                    held = WorkEscrowPart.Find(order.Buyer, order.OrderID)?.Amount ?? 0,
                    sale = order.Phase == CommercialPhase.Accepted ? order.Price : 0,
                    wage = order.Phase == CommercialPhase.Accepted ? order.Wage : 0,
                    refunded = order.Phase == CommercialPhase.Canceled ? order.Cost : 0,
                    box = order.ExternalBox?.ID, support = gear?.Support?.ID, revision = trip?.Revision
                });
            });
        }

        internal static void Swap(InventoryTransaction tx, ExchangeDutyPart duty, string action)
        {
            if (!Diag.IsRecordEnabled(Channel, "Barter")) return;
            var worker = duty.ParentEntity;
            tx.AfterCommit(() => Diag.Record(Channel, "Barter", worker, duty.Home, new
            {
                tick = WorldClock.CurrentTick, action, duty.ID, duty.SourceID, counter = duty.Away?.ID,
                given = duty.Given?.ID, taken = duty.Taken?.ID, duty.Wage,
                held = WorkEscrowPart.Find(duty.Home, duty.ID)?.Amount ?? 0
            }));
        }

        internal static void Watch(WatchCommissionPart board)
        {
            if (!Diag.IsRecordEnabled(Channel, "Watch")) return;
            Diag.Record(Channel, "Watch", board.Desk, payload: new
            {
                board.ID, board.LastReview, board.Next, board.LastHire, board.Shortfall, board.Bookings,
                decision = board.Decision.ToString()
            });
        }
    }
}
