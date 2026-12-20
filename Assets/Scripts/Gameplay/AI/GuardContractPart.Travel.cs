using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public sealed partial class GuardContractPart
    {
        internal bool CanAppoint(string id, string slot, PatrolArea area, Entity worker, ShiftWindow window, WatchJourney route)
        {
            return route != null && ParentEntity?.ID == route.OwnerID && ParentEntity.GetPart<GuardContractPart>() == this
                && area != null && !string.IsNullOrWhiteSpace(slot) && (Area == null || SlotID == slot && Area.SameWalk(area))
                && !appointments.Exists(a => a.ID == id || a.Conflicts(window))
                && WorkerCalendarPart.Available(worker, id, route.OwnerID, route.Departure, route.ExpectedRelease);
        }

        // This stage is also used by funded admission. A refusal requires the
        // caller to roll back the entire transaction, including the slot.
        internal bool TryAppoint(string id, string slot, PatrolArea area, Entity worker, ShiftWindow window,
            int checkInBy, WatchJourney route, InventoryTransaction tx)
        {
            if (!CanAppoint(id, slot, area, worker, window, route) || !route.CanBook(worker, checkInBy)
                || !area.IsFirst(route.Path[route.Checkpoint]) || route.ExpectedRelease <= window.End
                || !WorkerCalendarPart.TryReserve(worker, id, route.OwnerID, route.Departure, route.ExpectedRelease, tx)
                || !tx.TryClaim(ParentEntity, worker, "BookWatch")) return false;
            var priorArea = Area;
            string priorSlot = SlotID;
            if (!TryAddLocal(id, slot, area, worker, window, checkInBy)) return false;
            var a = Find(id);
            a.Journey = route;
            a.Proposed = true;
            tx.Do(null, () => { appointments.Remove(a); Area = priorArea; SlotID = priorSlot; });
            tx.BeforeCommit(() => a.Proposed && Find(id) == a && SlotID == slot && Area.SameWalk(area)
                && ParentEntity?.ID == route.OwnerID && ParentEntity.GetPart<GuardContractPart>() == this
                && worker.ID == a.WorkerID && route.CanBook(worker, checkInBy));
            tx.ApplyAtCommit(() => a.Proposed = false, () => a.Proposed = true);
            return true;
        }

        internal bool TryDepart(string id, Entity worker, InventoryTransaction tx)
        {
            var a = Find(id);
            if (a?.Journey is not { Departed: false } route || a.Proposed || a.Closed || worker?.ID != a.WorkerID
                || ParentEntity?.ID != route.OwnerID || worker.Parts.Exists(p => p is IJourneyVisit)) return false;
            bool CanLeave() => WorkerCalendarPart.CanStart(worker, id, route.OwnerID)
                && route.CanDepart(worker, WorldClock.CurrentTick, a.CheckInBy);
            if (!CanLeave() || !JourneyPart.TryBind(worker, id, route.OwnerID, route.Path, Area.Revision,
                new[] { route.Checkpoint }, tx)) return false;
            var visit = new WatchVisitPart { Ledger = ParentEntity, Assignment = id };
            tx.Do(() => worker.AddPart(visit), () => worker.RemovePart(visit));
            tx.BeforeCommit(() => Find(id) == a && !a.Closed && worker.GetPart<WatchVisitPart>() == visit && CanLeave());
            tx.ApplyAtCommit(() => route.Departed = true, () => route.Departed = false);
            return true;
        }

        void ObserveReturn(Appointment a, Zone zone, int now)
        {
            if (a.Journey is not { Departed: true, Returned: false } route) return;
            var worker = FindDuty(zone, a.WorkerID)?.ParentEntity;
            if (worker?.GetPart<JourneyPart>() is not { } trip || trip.WorkID != a.ID || trip.PendingVisit != route.Checkpoint)
                return;
            if (zone.GetEntityCell(worker) != Area.Visit(zone, 0) || !GuardCoverageRules.Fit(worker, zone))
                route.RestingSince = -1;
            else if (route.RestingSince < 0) route.RestingSince = now;
        }

        internal bool TryReleaseReturned(string id, Entity worker, InventoryTransaction tx)
        {
            var a = Find(id);
            if (a?.Journey is not { Departed: true, Returned: false } route || !a.Closed || worker?.ID != a.WorkerID
                || worker.GetPart<WatchVisitPart>() is not { } visit || visit.Ledger != ParentEntity || visit.Assignment != id
                || worker.GetPart<JourneyPart>()?.Arrived != true
                || !JourneyPart.TryRelease(worker, id, route.OwnerID, tx)) return false;
            tx.ApplyAtCommit(() => { route.Returned = true; worker.RemovePart(visit); },
                () => { route.Returned = false; worker.AddPart(visit); });
            return true;
        }
    }

    /// <summary>Detachable adapter at a journey stop. The handover and rest
    /// must finish before the worker starts the agreed return leg.</summary>
    public sealed partial class WatchVisitPart : Part, IJourneyVisit, IRejoinVisit
    {
        public Entity Ledger;
        public string Assignment;
        public override string Name => "WatchVisit";

        GuardContractPart Agreement(JourneyPart trip)
        {
            var ledger = Ledger?.GetPart<GuardContractPart>();
            return trip.WorkID == Assignment && Ledger?.ID == trip.OwnerID
                && ledger?.Find(Assignment) is { Closed: true, Journey: { Departed: true, Returned: false } } a
                && a.WorkerID == ParentEntity.ID && a.Journey.Checkpoint == trip.PendingVisit ? ledger : null;
        }

        bool IJourneyVisit.TryVisit(JourneyPart trip, int occurrence, InventoryTransaction tx)
        {
            bool Ready() => Agreement(trip)?.Find(Assignment)?.Journey is { RestingSince: >= 0 } route
                && (long)route.RestingSince + route.Rest <= WorldClock.CurrentTick;
            if (!Ready()) return false;
            tx.BeforeCommit(Ready);
            return true;
        }

        Cell IRejoinVisit.StepBack(JourneyPart trip, Zone zone, Cell at)
        {
            var area = Agreement(trip)?.Area;
            return area?.NextToward(zone, at, area.Visit(zone, 0));
        }
    }
}
