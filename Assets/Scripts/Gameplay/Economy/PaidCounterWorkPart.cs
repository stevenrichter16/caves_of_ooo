using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // A batch ticket buys a local service. The lamp session and written
    // records are ordinary business, with no authority over player projects.
    public sealed class PaidCounterWorkPart : Part
    {
        public string Use, LastLotID;
        public Entity Customer;
        public bool DeliverUnit;
        public int Tickets, Completed, Fee, Earned, LastWorked = -1;

        internal bool TryServe(int now, InventoryTransaction tx)
        {
            var counter = ParentEntity;
            var customer = Customer;
            var job = ShopSupplyPart.Find(counter, Use);
            var policy = counter?.GetPart<RepeatCustomerPart>();
            bool deliver = DeliverUnit;
            bool repeat = policy?.Applies(this) == true;
            int quoted = Fee, fee = repeat ? policy.Price(this, now) : Fee, before = Completed;
            bool Ready() => ParentEntity == counter && ShopSupplyPart.Find(counter, Use) == job
                && counter.SpatialZone?.ZoneID == job.Site && Customer == customer && Fee == quoted && DeliverUnit == deliver
                && counter.GetPart<RepeatCustomerPart>() == policy && repeat == (policy?.Applies(this) == true)
                && before == Completed && before >= 0 && Completed < Tickets && Tickets > 0
                && now == WorldClock.CurrentTick && now >= 0 && (LastWorked < 0
                    || WorldClock.DayIndex(LastWorked) < WorldClock.DayIndex(now))
                && CommercialExchange.Beside(counter, customer)
                && CommercialExchange.Willing(counter, customer)
                && !WorkerCalendarPart.Booked(customer) && !WorkerCalendarPart.Booked(counter)
                && MerchantStockService.CounterAvailable(counter)
                && WorkEscrowPart.Spendable(customer) >= fee;
            if (tx == null || job == null || fee <= 0 || Earned > int.MaxValue - fee || !Ready()) return false;
            var stock = CommercialStock.Read(counter, job.Goods);
            bool assigned = job.Dedicated || job.ProtectDelivery && ForwardStockPart.HasOutstanding(counter, Use);
            var unit = assigned ? ForwardStockPart.Unused(counter, Use)?.Cargo : stock.FindLot(1);
            if (assigned && (unit == null || !stock.Offers(unit, 1) || BarterDeal.Units(unit) != 1)) return false;
            if (unit == null || !tx.TryClaim(counter, customer, "Serve")
                || !tx.TryClaim(customer, counter, "Commission") || !tx.TryClaim(unit, customer, Use)) return false;
            CommercialOrderPart delivery = null;
            foreach (var part in counter.Parts)
                if (part is CommercialOrderPart order && order.Phase == CommercialPhase.Accepted
                    && order.Cargo == unit && order.UsedAt < 0 && order.LotID == unit.ID && order.Purpose == Use)
                    delivery = order;

            var pack = counter.GetPart<InventoryPart>();
            // A retained tool goes home with the client. It must still be
            // present for later work or reclamation, even after Continue.
            if (deliver)
            {
                if (BarterDeal.Units(unit) != 1 || !TradeSystem.CanBeTraded(unit,customer,counter,"Buy")
                    || !CommercialExchange.MoveExact(counter,customer,unit,tx)) return false;
                var tools = customer.GetPart<InventoryPart>();
                tx.BeforeCommit(() => LocalGatheringClaims.Carried(unit,customer,tools)
                    && LooseStock.IsFree(unit) && LocalLabor.Fits(tools));
            }
            else if (!LocalLabor.Consume(pack,unit,tx)) return false;
            tx.DeferCurrencyTransfer(customer, counter, fee);
            if (repeat) policy.Record(this, fee, now, tx);
            tx.BeforeCommit(() => Ready() && CommercialStock.Read(counter, job.Goods).Ordinary == stock.Ordinary - 1
                && (delivery == null || delivery.ParentEntity == counter && delivery.UsedAt < 0));
            var old = (LastWorked, LastLotID, Earned, Completed);
            tx.ApplyAtCommit(() =>
            {
                LastWorked = now; LastLotID = unit.ID; Earned += fee; Completed++;
                if (delivery != null) { delivery.UsedAt = now; delivery.ConsumedBy = customer.ID; }
            }, () =>
            {
                (LastWorked, LastLotID, Earned, Completed) = old;
                if (delivery != null) { delivery.UsedAt = -1; delivery.ConsumedBy = null; }
            });
            return true;
        }
    }
}
