using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>An idle carrier at the same shop can walk aside for the supplier.
    /// Both walks must book together. No step may ignore the other body.</summary>
    public sealed class ClearAislePart : Part, IJourneyVisit, IJourneyCompletion, ILocalReturn
    {
        public Entity Supplier;
        public string WaitingFor;
        public int Until;
        Entity carrier;
        List<TravelPoint> path;

        internal static ClearAislePart Plan(GatheringShiftPart shift, OverworldZoneManager map,
            TravelPoint start, TravelPoint goal, int tick, out List<TravelPoint> walk)
        {
            walk = null;
            var worker = shift.Worker;
            var zone = worker.SpatialZone;
            foreach (var porter in shift.ParentEntity.Parts.OfType<TradeServicePart>()
                .Where(s => s.Home == shift.Market).Select(s => s.Worker).Distinct())
            {
                if (porter == null || porter.SpatialZone != zone || zone.GetEntityCell(porter) is not { } at
                    || !CommercialExchange.Beside(porter, shift.Market) || !CommercialExchange.Willing(worker, porter)
                    || !LocalLabor.Ready(porter, shift.Market, tick) || porter.HasPart<JourneyPart>()
                    || porter.Parts.Any(p => p is IJourneyVisit or IJourneyCompletion)) continue;
                var preview = TravelPlanner.AfterDeparture(map, worker, start, goal, porter);
                var origin = CargoRoutePlanner.Point(at);
                if (!preview.Success || preview.ExposedVisits != 0 || !preview.Steps.Contains(origin)) continue;
                var aisle = preview.Steps.ToHashSet();
                var spots = from x in Enumerable.Range(at.X - 4, 9)
                            from y in Enumerable.Range(at.Y - 4, 9)
                            where Math.Abs(x - at.X) + Math.Abs(y - at.Y) <= 4
                            let point = new TravelPoint(start.ZoneID, x, y)
                            where TravelGround.ValidCell(point) && !aisle.Contains(point)
                            select point;
                var detour = TravelPlanner.Plan(map, porter, new[] { start.ZoneID }, new[] { origin }, spots);
                if (!detour.Success || detour.ExposedVisits != 0 || detour.Steps.Count > 5) continue;
                walk = preview.Steps.ToList();
                return new ClearAislePart { Supplier = worker, carrier = porter, path = detour.Steps.ToList() };
            }
            return null;
        }

        internal bool Start(JourneySchedulePart schedule, string work, int now, int end, InventoryTransaction tx)
        {
            WaitingFor = work;
            Until = end;
            string id = "aisle." + work;
            var actor = carrier;
            var brain = actor.GetPart<BrainPart>();
            var prior = brain.CurrentZone;
            tx.Do(() => brain.CurrentZone = actor.SpatialZone, () => brain.CurrentZone = prior);
            int stop = path.Count - 1;
            for (int i = stop - 1; i >= 0; i--) path.Add(path[i]);
            if (!WorkerCalendarPart.TryReserve(actor, id, Supplier.ID, now, end, tx)
                || !JourneyPart.TryBind(actor, id, Supplier.ID, path, WalkPlan.PolicyVersion, new[] { stop }, tx))
                return false;
            path = null;
            carrier = null;
            tx.Do(() => actor.AddPart(this), () => actor.RemovePart(this));
            return schedule.TryEnroll(actor, tx);
        }

        TravelPoint ILocalReturn.ReturnPoint(JourneyPart trip) => trip.Current;

        bool IJourneyVisit.TryVisit(JourneyPart trip, int occurrence, InventoryTransaction tx) =>
            Supplier?.GetPart<JourneyPart>()?.WorkID != WaitingFor || WorldClock.CurrentTick >= Until;

        bool IJourneyCompletion.TryFinish(JourneySchedulePart schedule)
        {
            var actor = ParentEntity;
            var trip = actor.GetPart<JourneyPart>();
            return trip?.WorkID == "aisle." + WaitingFor && BusinessAction.Try(tx =>
            {
                if (!JourneyPart.TryRelease(actor, trip.WorkID, trip.OwnerID, tx)) return false;
                schedule.Withdraw(actor, tx);
                tx.ApplyAtCommit(() => actor.RemovePart(this), () => actor.AddPart(this));
                return true;
            });
        }
    }
}
