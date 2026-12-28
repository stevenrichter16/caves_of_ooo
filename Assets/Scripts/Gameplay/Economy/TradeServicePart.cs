using System;
using System.Globalization;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public enum ServiceHold { None, Paused, Occupied, MissingRoad, Closed, NoSurplus, NoDemand, Funds, Terms, Passage, Refused, OlderOrder }

    /// <summary>One departure window. The road, orders, people, appointments
    /// to work locally and signed delivery receipts all have distinct owners.</summary>
    public sealed partial class TradeServicePart : Part, IWorldAppointment
    {
        public string ServiceID, RoadID, Use, ReturnUse, LastOrderID;
        public Entity Home, Away, Worker;
        public int NextTick, Interval = WorldClock.DayLengthTicks, Wage = 2, ReturnWeight;
        public int Departures, Windows, LastTick = -1, WaitingSince = -1;
        public ServiceHold Hold;
        public bool Paused;
        string IWorldAppointment.AppointmentID => "freight." + ServiceID;
        int IWorldAppointment.Due => NextTick;
        void IWorldAppointment.Review(int tick) => Review(tick);

        internal void Review(int now)
        {
            if (ParentEntity == null || ParentEntity != TurnManager.World || NextTick < 0 || now < NextTick
                || now != WorldClock.CurrentTick || now <= LastTick) return;
            LastTick = now;
            if (Worker?.GetPart<FreightStopsPart>() is { } prior && prior.DutyID == LastOrderID && prior.Deadline <= now)
                TradeOperations.ReleaseUncollected(this, ParentEntity.GetPart<JourneySchedulePart>());
            CommercialHistoryPart.Ledger(Away, ServiceID, false)?.Reduce();
            CommercialHistoryPart.Ledger(Home, ServiceID, true)?.Reduce();
            Windows++;
            NextTick = Interval > 0 && now <= int.MaxValue - Interval ? now + Interval : -1;
            Hold = Attempt(now);
            if (Hold == ServiceHold.None) RoadTimber.Order(this);
            ReviewWatch(now);
            if (Hold != ServiceHold.None) Away?.GetPart<CounterBidPart>()?.Review(this);
            FreightTrace.Window(Worker, Home, ServiceID, LastOrderID, RoadRevision, Windows, NextTick, Hold);
            if (Hold is ServiceHold.None or ServiceHold.NoDemand or ServiceHold.Paused) WaitingSince = -1;
            else if (WaitingSince < 0) WaitingSince = now;
        }

        ServiceHold Attempt(int now)
        {
            var schedule = ParentEntity.GetPart<JourneySchedulePart>();
            if (Paused || schedule == null || schedule.StopNewDepartures || NextTick < 0
                || string.IsNullOrWhiteSpace(ServiceID)) return ServiceHold.Paused;
            if (Worker == null || Worker.HasPart<JourneyPart>() || CombatSystem.IsDeathHandled(Worker))
            {
                ReviewOverdue();
                return ServiceHold.Occupied;
            }
            if (Home?.SpatialZone == null || Away?.SpatialZone == null
                || !MerchantStockService.CounterAvailable(Home) || !MerchantStockService.CounterAvailable(Away)
                || ShopSupplyPart.Find(Away, Use) is not { } supply) return ServiceHold.Closed;
            var map = WorldLocationContext.For(Home.SpatialZone);
            if (map == null || WorldLocationContext.For(Away.SpatialZone) != map
                || ParentEntity.GetPart<EstablishedRoadPart>() is not { } roads
                || !roads.TryGet(RoadID, out var road) || road.WorldSeed != map.WorldSeed
                || road.PolicyVersion != WalkPlan.PolicyVersion) return ServiceHold.MissingRoad;
            var item = supply.Select(Home, CommercialStock.Read(Home, supply.Goods));
            string id = ServiceID + "." + now.ToString(CultureInfo.InvariantCulture);
            if (item == null || CommercialNeed.Room(Away, Use, item, now) < 1)
            {
                var hold = item == null ? ServiceHold.NoSurplus : ServiceHold.NoDemand;
                // Missed connections can leave a finished batch occupying
                // the only work space for the next paid input. A dedicated
                // buyer can commission collection on the regular timetable.
                var back = ShopSupplyPart.Find(Home, ReturnUse);
                if (back is not { Dedicated: true, ProtectDelivery: true }) return hold;
                var pickup = back.Request(id + ".home", Away, Worker, Wage, NextTick);
                if (pickup == null) return hold;
                var collection = SelectCircuit(pickup, map, road, pickupOnly: true);
                if (collection == null) return ServiceHold.Passage;
                if (!BusinessAction.Try(tx => collection.TryBook(map, schedule, tx, AllowDiversion,
                    AlternateRoadID, RoadID, RoadRevision))) return ServiceHold.Refused;
                LastOrderID = pickup.OrderID;
                return ServiceHold.None;
            }
            var quote = supply.Request(id, Home, Worker, Wage, NextTick);
            if (quote == null) return WorkEscrowPart.Spendable(Away) < (long)Wage +
                (supply.ContractPrice > 0 ? supply.ContractPrice : CommercialExchange.Price(Home, item, 1))
                ? ServiceHold.Funds : ServiceHold.Terms;
            var trip = SelectCircuit(quote, map, road);
            if (trip == null) return ServiceHold.Passage;
            if (OlderRequestFits(quote, now, map)) return ServiceHold.OlderOrder;
            if (!BusinessAction.Try(tx => trip.TryBook(map, schedule, tx, AllowDiversion, AlternateRoadID,
                RoadID, RoadRevision)))
                return ServiceHold.Refused;
            LastOrderID = id;
            Departures++;
            return ServiceHold.None;
        }
    }

    internal static class BusinessAction
    {
        internal static bool Try(Func<InventoryTransaction, bool> stage)
        {
            var tx = new InventoryTransaction();
            try
            {
                if (!stage(tx)) return false;
                tx.Commit();
                return true;
            }
            catch (InvalidOperationException) when (!tx.IsCommitted) { return false; }
            finally { if (!tx.IsCommitted) tx.Rollback(); }
        }
    }
}
