using System;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public enum FreightStopStage { Loading, Outbound, Reviewing, Collecting, Returning, Empty, Finished }

    /// <summary>One worker's stop actions. A refused return purchase cannot
    /// undo a receipt or free the worker on the wrong side of the road.</summary>
    public sealed partial class FreightStopsPart : Part, IJourneyVisit, IContinuingVisit, IJourneyCompletion
    {
        public Entity Home, Away;
        public string DutyID, ReturnUse;
        public int Counter, Deadline, Wage, ReturnWeight;
        public FreightStopStage Stage;
        public bool AllowDiversion;
        public string AlternateRoadID;
        // A commissioned pickup already has a funded return order when it
        // leaves home. Its outward walk must never count as a delivery.
        public bool PickupOnly;
        internal string ReturnID => PickupOnly ? DutyID : DutyID + ".home";
        internal CommercialOrderPart Outward => Order(Away, DutyID);
        internal CommercialOrderPart Return => Order(Home, ReturnID);

        internal static CommercialOrderPart Order(Entity owner, string id)
        {
            if (owner == null || string.IsNullOrEmpty(id)) return null;
            CommercialOrderPart match = null;
            foreach (var p in owner.Parts)
                if (p.ParentEntity == owner && p is CommercialOrderPart entry && entry.OrderID == id)
                {
                    if (match != null) return null;
                    match = entry;
                }
            return match;
        }

        bool IContinuingVisit.NeedsAnotherAction(int occurrence) =>
            occurrence == Counter && Stage is FreightStopStage.Reviewing or FreightStopStage.Collecting;

        internal bool Authorizes(CommercialQuote quote, JourneyPart trip) =>
            trip.ParentEntity == ParentEntity && trip.WorkID == DutyID && Stage == FreightStopStage.Reviewing
            && trip.PendingVisit == Counter && Outward?.Phase == CommercialPhase.Accepted
            && quote.Worker == ParentEntity && quote.Seller == Away && quote.Buyer == Home
            && quote.Purpose == ReturnUse && quote.OrderID == ReturnID && quote.Deadline == Deadline
            && quote.Wage == Wage && (long)HandlingService.GetWeight(quote.Source) * quote.Units <= ReturnWeight;

        bool IJourneyVisit.TryVisit(JourneyPart trip, int occurrence, InventoryTransaction tx)
        {
            if (trip.WorkID != DutyID || trip.ParentEntity != ParentEntity) return false;
            if ((AllowDiversion || ParentEntity.HasPart<WayReportsPart>() || ParentEntity.HasPart<TravelMemoryPart>())
                && (occurrence != Counter || Stage == FreightStopStage.Outbound))
            {
                var listener = occurrence == Counter ? Away : Home;
                var traveler = ParentEntity;
                var stop = trip.Current;
                string evidence = DutyID + "#" + occurrence;
                tx.AfterCommit(() =>
                {
                    traveler.GetPart<TravelMemoryPart>()?.Remember(TravelAct.Counter, evidence, listener.ID, stop);
                    WayReportsPart.TellNewest(traveler, listener);
                    WayReportsPart.TellNewest(listener, traveler);
                });
            }
            bool Advance(FreightStopStage next)
            {
                var prior = Stage;
                tx.Do(() => Stage = next, () => Stage = prior);
                tx.BeforeCommit(() => Stage == next && trip.ParentEntity == ParentEntity);
                return true;
            }
            if (occurrence == 0 && Stage == FreightStopStage.Loading)
            {
                var at = trip.Current;
                tx.AfterCommit(() => WayReportsPart.TryObserve(Home, at, WayFinding.Seen, ParentEntity, out _));
                if (PickupOnly)
                    return Return?.Phase == CommercialPhase.Reserved && Advance(FreightStopStage.Collecting);
                return Outward?.TryCollect(tx) == true && Advance(FreightStopStage.Outbound);
            }
            if (occurrence == Counter)
            {
                if (Stage == FreightStopStage.Outbound)
                    return Outward?.TryReceive(tx, releaseDuty: false) == true
                        && Advance(string.IsNullOrEmpty(ReturnUse) ? FreightStopStage.Empty : FreightStopStage.Reviewing);
                if (Stage == FreightStopStage.Reviewing)
                {
                    if (TurnManager.World?.GetPart<JourneySchedulePart>()?.StopNewDepartures == true
                        || TurnManager.World?.Parts.Exists(p => p is TradeServicePart service
                            && service.LastOrderID == DutyID && service.Paused) == true)
                        return Advance(FreightStopStage.Empty);
                    var job = ShopSupplyPart.Find(Home, ReturnUse);
                    var quote = job?.Request(ReturnID, Away, ParentEntity, Wage, Deadline, trip);
                    if (quote == null || !Authorizes(quote, trip)) return Advance(FreightStopStage.Empty);
                    return CommercialOrderPart.TryBook(quote, tx, out _, trip) && Advance(FreightStopStage.Collecting);
                }
                if (Stage == FreightStopStage.Collecting)
                {
                    var order = Return;
                    if (order?.Phase == CommercialPhase.Canceled) return Advance(FreightStopStage.Empty);
                    return order?.TryCollect(tx) == true && Advance(FreightStopStage.Returning);
                }
                return false;
            }
            if (occurrence != trip.Steps.Count - 1 || !CommercialExchange.Beside(ParentEntity, Home)) return false;
            return (Stage == FreightStopStage.Empty || Stage == FreightStopStage.Returning
                && Return?.TryReceive(tx, releaseDuty: false) == true) && Advance(FreightStopStage.Finished);
        }

        bool IJourneyCompletion.TryFinish(JourneySchedulePart schedule)
        {
            var actor = ParentEntity;
            var trip = actor?.GetPart<JourneyPart>();
            if (Stage != FreightStopStage.Finished || trip == null || !trip.Arrived || trip.WorkID != DutyID
                || schedule == null || !schedule.Workers.Contains(actor)) return false;
            var tx = new InventoryTransaction();
            try
            {
                if (actor.GetPart<CargoAssignmentPart>() is { } gear)
                {
                    if (gear.DutyID != DutyID || gear.EmployerID != trip.OwnerID || !gear.TryRelease(tx)) return false;
                }
                else if (!JourneyPart.TryRelease(actor, DutyID, trip.OwnerID, tx)) return false;
                schedule.Withdraw(actor, tx);
                tx.ApplyAtCommit(() => actor.RemovePart(this), () => actor.AddPart(this));
                tx.AfterCommit(() => ConfirmLoadedWalk(actor, trip));
                if (ReturnUse == TradeFounding.Records) tx.AfterCommit(() => RoadTimber.Unload(actor, Home));
                tx.Commit();
                return true;
            }
            finally { if (!tx.IsCommitted) tx.Rollback(); }
        }
    }
}
