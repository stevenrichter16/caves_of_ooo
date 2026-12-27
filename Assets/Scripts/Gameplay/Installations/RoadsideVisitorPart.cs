using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // A passerby may spend one ordinary opportunity at a stop. No business
    // is required for the itinerary, nor can an advertisement redirect it.
    public sealed partial class RoadsideVisitorPart : Part, IJourneyReaction
    {
        public int MaxFee = 2, Purchases, Paid;
        // An on-duty employer may restrict the visit to one service.
        public string AllowedService;
        public string LastDuty, LastHost, Services, LastReceipt;
        public int WakeTick;
        public Entity Bed;
        bool pending;

        internal bool CanAcceptMeal => !pending && WakeTick == 0 && Permitted("Meal");

        bool Permitted(string service) => string.IsNullOrEmpty(AllowedService) || AllowedService == service;

        // A committed pump stroke can open one square and flood another.
        // Only nearby witnesses learn of either change. The walk planner
        // still rechecks the real load, crossing and approach on its turn.
        internal static void ObservePump(Zone zone, Cell source, Cell outlet)
        {
            var visitors = zone.GetReadOnlyEntitiesWithPart<RoadsideVisitorPart>();
            if (visitors.Count == 0) return;
            foreach (var visitor in visitors.ToArray())
            {
                if (visitor.GetPart<JourneyPart>() is not { Enrolled: true, Suspended: false }) continue;
                WayReportsPart.TryObserve(visitor, new TravelPoint(zone.ZoneID, outlet.X, outlet.Y),
                    WayFinding.Blocked, null, out _);
                WayReportsPart.TryObserve(visitor, new TravelPoint(zone.ZoneID, source.X, source.Y),
                    WayFinding.Open, null, out _);
            }
        }

        bool IJourneyReaction.TryReact(Entity worker, OverworldZoneManager map, TurnManager turns)
        {
            if (RoadBed.Resting(this)) return true;
            var zone = worker.SpatialZone;
            if (worker != ParentEntity || worker.HasPart<CargoRepairDutyPart>() || worker.GetPart<BrainPart>()?.Target != null
                || zone == null || WorldLocationContext.For(zone) != map) return false;
            var boxes = zone.GetReadOnlyEntitiesWithPart<RoadsideOfferPart>();
            if (boxes.Count == 0) return false;
            // Snapshot before staging. A successful visit changes membership.
            var nearby = boxes.Where(box => CommercialExchange.Beside(worker, box))
                .SelectMany(box => box.Parts.OfType<RoadsideOfferPart>())
                .OrderBy(p => p.Service == "Bed").ThenBy(p => p.Fee).ThenBy(p => p.PostingOrder)
                .ThenBy(p => p.Service, StringComparer.Ordinal).ToArray();
            foreach (var offer in nearby)
            {
                if (!Permitted(offer.Service)) continue;
                var service = RoadsideActions.Find(offer.Service);
                if (service == null || !offer.Current(worker, zone)) continue;
                // A passing worker with no use for this service didn't turn down its price.
                if (!service.Requested(worker, offer)) continue;
                if (offer.Fee > Math.Min(MaxFee, service.Price)) { offer.Refusal = "price declined"; continue; }
                if (WorkEscrowPart.Spendable(worker) < offer.Fee) { offer.Refusal = "cannot afford"; continue; }
                if (BusinessAction.Try(tx => TryStage(offer, tx))) return true;
            }
            return false;
        }

        internal bool TryStage(RoadsideOfferPart offer, InventoryTransaction tx)
        {
            var worker = ParentEntity;
            var zone = worker?.SpatialZone;
            var box = offer?.ParentEntity;
            var host = offer?.Host;
            if (pending || WakeTick != 0 || worker?.HasEffect<SittingEffect>() == true || tx == null || box == null || host == null || zone == null
                || worker.GetPart<JourneyPart>() is not { Enrolled: true, Suspended: false } trip
                || RoadsideActions.Find(offer.Service) is not { } service) return false;
            var at = zone.GetEntityCell(worker);
            var facility = offer.Facility;
            int fee = offer.Fee, tick = WorldClock.CurrentTick;
            string stockID = offer.StockID, grantID = offer.GrantID, selected = "|" + service.Key + "|";
            var previous = (LastDuty, LastHost, Services, LastReceipt, Purchases, Paid);
            bool Current() => worker.GetPart<RoadsideVisitorPart>() == this && worker.SpatialZone == zone
                && WorldClock.CurrentTick == tick && zone.GetEntityCell(worker) == at
                && worker.GetPart<JourneyPart>() == trip && trip.Enrolled && !trip.Suspended && trip.WorkerID == worker.ID
                && at != null && trip.Current.ZoneID == zone.ZoneID && zone.GetCell(trip.Current.X, trip.Current.Y, trip.Current.Level) == at
                && WorkerCalendarPart.MayWork(worker, trip.WorkID, trip.OwnerID, true)
                && RouteWorkMenu.ActorReady(worker, zone) && worker.GetPart<BrainPart>() is { Target: null, InConversation: false, PartyLeader: null }
                && Permitted(service.Key) && offer.ParentEntity == box && offer.Host == host && offer.Service == service.Key
                && !string.IsNullOrEmpty(grantID) && offer.GrantID == grantID
                && offer.StockID == stockID && offer.Facility == facility && offer.Units == service.Units
                && offer.Fee == fee && fee <= MaxFee && fee <= service.Price && WorkEscrowPart.Spendable(worker) >= fee
                && Paid <= int.MaxValue - fee && Purchases < int.MaxValue && offer.Current(worker, zone)
                && (LastDuty != trip.WorkID || Services?.Contains(selected) != true);
            if (!Current() || !service.Requested(worker, offer)
                || !tx.TryClaim(worker, worker, service.Key) || !tx.TryClaim(box, worker, service.Key)
                || facility != null && !tx.TryClaim(facility, worker, service.Key)) return false;
            tx.Do(() => pending = true, () => pending = false);
            // Spending the last serving removes it from the box during staging.
            string meal = service is RoadMeal && offer.Stock is { } food ? InventoryPart.GetUnitDisplayName(food) : null;
            if (!service.Stage(worker, offer, Current, tx)) return false;
            tx.BeforeCommit(Current);
            if (fee > 0) tx.DeferCurrencyTransfer(worker, host, fee);
            RoadsideActions.Credit(worker, offer, tx, meal);
            tx.ApplyAtCommit(() =>
            {
                Services = (LastDuty == trip.WorkID ? Services : "") + selected;
                LastDuty = trip.WorkID;
                LastHost = host.ID;
                LastReceipt = offer.NameOfService;
                Purchases++;
                Paid += fee;
                pending = false;
            }, () => (LastDuty, LastHost, Services, LastReceipt, Purchases, Paid) = previous);
            return true;
        }
    }
}
