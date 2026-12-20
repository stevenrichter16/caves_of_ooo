using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>A local holder sells pre-existing stock. The two forms of
    /// settlement are a named payment or consumption of the actual barter
    /// receipt. In either case exhaustion is final until someone resupplies.</summary>
    public sealed class MarketSupplyPart : Part, IWorldAppointment
    {
        public Entity Seller, Buyer;
        public string Site, Goods;
        public int NextTick, Target, Price, Sold, LastSale = -1;
        string IWorldAppointment.AppointmentID => "market." + Site + "." + Goods;
        int IWorldAppointment.Due => Buyer?.GetPart<MarketRequestPart>()?.ReviewAt(this) ?? NextTick;
        void IWorldAppointment.Review(int tick)
        {
            bool consumed = Buyer?.GetPart<MarketRequestPart>()?.Review(this, tick) == true;
            if (tick < NextTick) return;
            NextTick = tick > int.MaxValue - WorldClock.DayLengthTicks ? -1 : tick + WorldClock.DayLengthTicks;
            if (!consumed && ParentEntity.GetPart<JourneySchedulePart>()?.StopNewDepartures != true)
                BusinessAction.Try(tx => TrySell(tick, tx));
        }

        // Outbound work and the handoff must agree on which delivery
        // actually pays for this batch. Another meal cannot stand in for it.
        internal bool HasBarterPayment() => Price == 0 && Buyer?.GetPart<BarterDemandPart>() is { } offer
            && offer.Offers == Goods && offer.Received == offer.Consumed + 1
            && offer.LastReceived is { } meal && meal.BlueprintName == offer.Wants
            && CommercialStock.Read(Buyer, offer.Wants).Offers(meal, 1);

        internal bool TrySell(int tick, InventoryTransaction tx)
        {
            bool Here() => Buyer?.SpatialZone?.ZoneID == Site && !string.IsNullOrEmpty(Site)
                && CommercialExchange.Beside(Seller, Buyer) && CommercialExchange.Willing(Seller, Buyer)
                && !WorkerCalendarPart.Booked(Seller) && MerchantStockService.CounterAvailable(Buyer)
                && WorkEscrowPart.Spendable(Buyer) >= Price && tick == WorldClock.CurrentTick;
            if (tx == null || Price < 0 || Buyer?.GetPart<MarketRequestPart>()?.Pending(this) == true
                || !Here() || tick < 0 || LastSale >= tick
                || !tx.TryClaim(Seller, Buyer, "BuyBatch") || !tx.TryClaim(Buyer, Seller, "BuyBatch")) return false;
            var offer = Buyer.GetPart<BarterDemandPart>();
            if (Price == 0 && !HasBarterPayment()) return false;
            var stock = CommercialStock.Read(Buyer, Goods);
            if (stock.Owner != Buyer || Price > 0 && stock.Uncommitted >= Target) return false;
            var unit = Seller.GetPart<InventoryPart>()?.Objects.FirstOrDefault(i => i?.BlueprintName == Goods
                && LooseStock.IsFree(i) && BarterDeal.Units(i) == 1 && MerchantStockService.ValidFreshPayload(i)
                && MerchantStockService.Key(Seller, i) != null);
            if (unit == null || !TradeSystem.CanBeTraded(unit, Seller, Buyer, "Sell")
                || !TradeSystem.AllowsTraderItem(Buyer, unit, false)
                || !CommercialExchange.MoveExact(Seller, Buyer, unit, tx)) return false;
            if (Price > 0) tx.DeferCurrencyTransfer(Buyer, Seller, Price);
            else
            {
                // The pan crew's exchange consumes one meal here. No drams
                // are charged to, or credited by, a barter-only market.
                var meal = offer.LastReceived;
                var pack = Buyer.GetPart<InventoryPart>();
                if (!tx.TryClaim(meal, Seller, "EatBarterMeal")) return false;
                var receipt = InventoryTransferSnapshot.Capture(pack);
                tx.Do(null, receipt.Restore);
                if (!receipt.Apply(() => pack.TryStageConsumeOne(meal, tx))) return false;
                int used = offer.Consumed;
                tx.BeforeCommit(() => offer.ParentEntity == Buyer && offer.LastReceived == meal
                    && offer.Consumed == used && offer.Received == used + 1);
                var previous = offer.Export;
                tx.ApplyAtCommit(() => { offer.Consumed++; offer.Export = unit; },
                    () => { offer.Consumed = used; offer.Export = previous; });
                tx.AfterCommit(() =>
                {
                    if (MessageLog.CanObserve(Seller) && MessageLog.CanObserve(Buyer))
                        MessageLog.Add($"The {Seller.GetDisplayName()} trades {unit.GetDisplayName()} for the delivered meal.");
                });
            }
            int last = LastSale, count = Sold;
            tx.BeforeCommit(() => Here() && LastSale == last && Sold == count && unit.GetPart<PhysicsPart>().InInventory == Buyer
                && CommercialStock.Read(Buyer, Goods).Ordinary == stock.Ordinary + 1);
            tx.ApplyAtCommit(() => { Sold++; LastSale = tick; }, () => { Sold = count; LastSale = last; });
            return true;
        }
    }
}
