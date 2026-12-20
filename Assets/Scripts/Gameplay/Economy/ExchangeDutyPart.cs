using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public enum ExchangeStage { Reserved, Loaded, Swapped, Returned }

    /// <summary>Both lots are reserved at booking. Ownership changes at the
    /// swap, whereas the return fee requires the very same salt back home.</summary>
    public sealed class ExchangeDutyPart : Part, IJourneyVisit, IJourneyCompletion
    {
        public string ID, SourceID, GiveKey, TakeKey;
        public Entity Home, Away, Given, Taken;
        public int Wage, Counter;
        public ExchangeStage Stage;

        bool Match(Entity holder, Entity item, string key) => CommercialLotPart.Matches(holder, item, key, ID, 1);
        internal bool Ready(Entity holder)
        {
            var market = Away.GetPart<BarterDemandPart>();
            var posting = Home.GetPart<ForwardStockPart>();
            return posting?.Waiting is { } intake && intake.OrderID == SourceID && intake.Cargo == Given
                && posting.ReturnRoom() && market?.Open == true && market.Export == Taken
                && CommercialStock.Read(Away, market.Offers).Ordinary >= market.Retain
                && WorkEscrowPart.Find(Home, ID)?.Amount == Wage
                && CommercialExchange.Willing(Home, Away) && CommercialExchange.Willing(ParentEntity, Away)
                && CommercialExchange.Willing(ParentEntity, Home)
                && Match(holder, Given, GiveKey) && Match(Away, Taken, TakeKey);
        }

        static void Movable(Entity unit, InventoryTransaction tx)
        {
            var mark = unit.GetPart<CommercialLotPart>();
            tx.ApplyAtCommit(() => mark.MayChangeHands = true, () => mark.MayChangeHands = false);
        }

        bool IJourneyVisit.TryVisit(JourneyPart trip, int occurrence, InventoryTransaction tx)
        {
            var worker = ParentEntity;
            if (trip.ParentEntity != worker || trip.WorkID != ID || trip.OwnerID != Home.ID) return false;
            int now = WorldClock.CurrentTick;
            if (occurrence == 0 && Stage == ExchangeStage.Reserved)
            {
                if (!Ready(Home) || !CommercialExchange.Beside(worker, Home)
                    || !CommercialExchange.MoveExact(Home, worker, Given, tx)) return false;
                Movable(Given, tx);
                tx.BeforeCommit(() => Ready(worker) && CommercialExchange.Beside(worker, Home)
                    && LocalPorterPart.FitsWeight(worker, Given, InventoryPart.GetItemWeight(Given), true, out _));
                tx.ApplyAtCommit(() => Stage = ExchangeStage.Loaded, () => Stage = ExchangeStage.Reserved);
                FreightTrace.Swap(tx, this, "Collect");
                return true;
            }
            if (occurrence == Counter && Stage == ExchangeStage.Loaded)
            {
                var demand = Away.GetPart<BarterDemandPart>();
                if (!Ready(worker) || !CommercialExchange.Beside(worker, Away)
                    || !CommercialLotPart.TryRelease(Given, ID, tx) || !CommercialLotPart.TryRelease(Taken, ID, tx)
                    || !TradeSystem.FireStartTradeEvent(worker, Away)
                    || !TradeSystem.CanBeTraded(Given, worker, Away, "Sell")
                    || !TradeSystem.CanBeTraded(Taken, worker, Away, "Buy")
                    || !TradeSystem.AllowsTraderItem(Away, Given, false)
                    || !TradeSystem.AllowsTraderItem(Away, Taken, true)
                    || MerchantStockService.Key(worker, Given) != GiveKey || MerchantStockService.Key(Away, Taken) != TakeKey
                    || !CommercialExchange.MoveExact(worker, Away, Given, tx)
                    || !CommercialExchange.MoveExact(Away, worker, Taken, tx)
                    || !CommercialLotPart.TryIsolate(worker, Taken, TakeKey, ID, 1, tx, out var unit)
                    || unit != Taken) return false;
                Movable(Taken, tx);
                tx.BeforeCommit(() => Match(worker, Taken, TakeKey) && demand.ParentEntity == Away && demand.Open && demand.Export == Taken
                    && CommercialExchange.Beside(worker, Away) && CommercialExchange.Willing(worker, Away)
                    && CommercialExchange.Willing(Home, Away) && WorkEscrowPart.Find(Home, ID)?.Amount == Wage
                    && CommercialStock.Read(Away, demand.Offers).Ordinary >= demand.Retain
                    && MerchantStockService.Key(Away, Given) == GiveKey && BarterDeal.Units(Given) == 1
                    && LocalPorterPart.FitsWeight(worker, Taken, InventoryPart.GetItemWeight(Taken), true, out _));
                var before = (demand.LastReceived, demand.Received, demand.ReceivedAt);
                FreightTrace.Swap(tx, this, "Exchange");
                tx.ApplyAtCommit(() =>
                {
                    demand.LastReceived = Given; demand.Received++; demand.ReceivedAt = now;
                    Stage = ExchangeStage.Swapped;
                }, () => { (demand.LastReceived, demand.Received, demand.ReceivedAt) = before; Stage = ExchangeStage.Loaded; });
                return true;
            }
            return occurrence == trip.Steps.Count - 1 && Receive(worker, tx);
        }

        internal bool Receive(Entity worker, InventoryTransaction tx)
        {
            int now = WorldClock.CurrentTick;
            if (tx == null || worker == null || worker != ParentEntity && !CombatSystem.IsDeathHandled(ParentEntity)
                || Stage != ExchangeStage.Swapped
                || !CommercialExchange.Beside(worker, Home) || !Match(worker, Taken, TakeKey)
                || Home.GetPart<ForwardStockPart>() is not { } posting || !posting.ReturnRoom()
                || posting.Waiting is not { } receipt || receipt.OrderID != SourceID || receipt.Cargo != Given
                || WorkEscrowPart.Find(Home, ID) is not { } pay || !CommercialLotPart.TryRelease(Taken, ID, tx)
                || !CommercialExchange.MoveExact(worker, Home, Taken, tx)
                || !pay.TryClose(Wage, null, 0, worker, Wage, tx)) return false;
            tx.BeforeCommit(() => Stage == ExchangeStage.Swapped && CommercialExchange.Beside(worker, Home)
                && (worker == ParentEntity ? CommercialExchange.Willing(worker, Home) : CommercialExchange.CanMeet(worker, Home))
                && MerchantStockService.CounterAvailable(Home) && posting.Waiting == receipt
                && MerchantStockService.Key(Home, Taken) == TakeKey && BarterDeal.Units(Taken) == 1);
            var old = (posting.LastReturnedID, posting.Returned, posting.Returns, posting.ReturnedAt);
            ArrivalMealPart.Offer(Home,worker,posting.Exchange,ID,tx);
            FreightTrace.Swap(tx, this, "Return");
            tx.ApplyAtCommit(() =>
            {
                receipt.UsedAt = now; receipt.ConsumedBy = ID;
                posting.LastReturnedID = Taken.ID; posting.Returned = Taken;
                posting.ReturnedAt = now; posting.Returns++; Stage = ExchangeStage.Returned;
            }, () =>
            {
                receipt.UsedAt = -1; receipt.ConsumedBy = null;
                (posting.LastReturnedID, posting.Returned, posting.Returns, posting.ReturnedAt) = old;
                Stage = ExchangeStage.Swapped;
            });
            return true;
        }

        public bool Cancel()
        {
            var schedule = TurnManager.World?.GetPart<JourneySchedulePart>();
            // Loss of demand or consent is precisely when a refund is needed.
            // Both original, marked lots must still be at their own counters.
            if (schedule == null || Stage != ExchangeStage.Reserved || ParentEntity == null
                || Home == null || Away == null || !WorkerCalendarPart.Holds(ParentEntity, ID, Home.ID)
                || !Match(Home, Given, GiveKey) || !Match(Away, Taken, TakeKey)
                || WorkEscrowPart.Find(Home, ID)?.Amount != Wage) return false;
            return Close(schedule, true);
        }

        bool IJourneyCompletion.TryFinish(JourneySchedulePart schedule) =>
            Stage == ExchangeStage.Returned && Close(schedule, false);

        bool Close(JourneySchedulePart schedule, bool cancel)
        {
            var worker = ParentEntity;
            return BusinessAction.Try(tx =>
            {
                if (cancel && (!CommercialLotPart.TryRelease(Given, ID, tx) || !CommercialLotPart.TryRelease(Taken, ID, tx)
                    || WorkEscrowPart.Find(Home, ID) is not { } pay || !pay.TryClose(Wage, null, 0, null, 0, tx))) return false;
                if (!JourneyPart.TryRelease(worker, ID, Home.ID, tx, cancelUnstarted: cancel)) return false;
                if (cancel) FreightTrace.Swap(tx, this, "Cancel");
                schedule.Withdraw(worker, tx);
                tx.ApplyAtCommit(() => worker.RemovePart(this), () => worker.AddPart(this));
                return true;
            });
        }
    }
}
