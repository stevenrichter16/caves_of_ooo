using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public enum VisitResult { Outward, Absent, Bought, Supplied, Unavailable, TooDear, Declined, TurnedBack }

    /// <summary>A personal outing. The destination is a plan. No check on
    /// distant stock, hold on the goods, guaranteed meeting or free return.</summary>
    public sealed partial class RoadTravelerPart : Part, IJourneyVisit, IJourneyCompletion,
        IWalkAuthority, ICommercialNeed
    {
        public Entity Host;
        public string RoadID, Home, Destination, Goods, ItemName, Reason, WorkID;
        public int HomeX, HomeY, Started, Returned, Bought, Spent, LastVisit = -1;
        public VisitResult Result;
        public int ReviewAt, Refuge;
        public string LastOpening;
        public WalkResponse Response;

        // Freight inspects the whole route when it books. Budget the same
        // walking time and margin as ConnectWindows, including the stop.
        // This is a departure check. A real delay can still cost a shipment.
        bool RoomBeforeFreight(Entity world, int now, int length)
        {
            long back = now + 10L * length + 150;
            foreach (var part in world.Parts)
            {
                if (part is TradeServicePart line && line.RoadID == RoadID && !line.Paused
                    && line.NextTick >= now && line.NextTick <= back) return false;
                if (part is BarterCircuitPart barter && barter.RoadID == RoadID && !barter.Paused
                    && barter.NextTick >= now && barter.NextTick <= back) return false;
            }
            return true;
        }

        internal void Leave(string id, int now, int next, JourneySchedulePart schedule, EstablishedRoadPart roads)
        {
            var actor = ParentEntity;
            var zone = actor?.SpatialZone;
            if (zone == null || zone.ZoneID != Home || zone.GetEntityCell(actor) is not { } at
                || at.X != HomeX || at.Y != HomeY || at.Level != WalkLevel.Ground
                || actor.GetPart<RoadTravelerPart>() != this || actor.HasPart<JourneyPart>() || !string.IsNullOrEmpty(WorkID)
                || !SpreadActorContext.Actor(actor, zone, out var brain) || !TravelGround.Eligible(actor, null)
                || actor.HasTag("Player") || brain.InConversation || brain.Target != null || brain.PartyLeader != null
                || brain.PeekGoal()?.IsBusy() == true || TradeSystem.TraderUnableToTrade(actor, out _)
                || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true || actor.HasEffect<SittingEffect>()
                || actor.HasEffect<RootedEffect>() || actor.GetEffect<GrappledEffect>() is { Broken: false }
                || SpreadActorContext.Nearest(actor, zone, Math.Min(8, brain.SightRadius),
                    other => FactionManager.IsHostile(other, actor)) != null
                || actor.Parts.Count(p => p is IJourneyVisit) != 1 || actor.Parts.Count(p => p is IJourneyCompletion) != 1
                || !NeedsPanel || HasGoods() || OfferedAtHome() || WorkEscrowPart.Spendable(actor) < 1
                || WorldLocationContext.For(zone) is not { } map) return;

            var home = CargoRoutePlanner.Point(at);
            var path = RoadVisitRoute.RoundTrip(map, roads, this, home, out int stop);
            if (path == null || stop <= 0 || path[stop].ZoneID != Destination || !path.Last().Equals(home)
                || !RoomBeforeFreight(roads.ParentEntity, now, path.Count)) return;
            var duty = "walk." + id + "." + now.ToString(CultureInfo.InvariantCulture);
            var prior = brain.CurrentZone;
            var history = (Started, WorkID, Result, Response, ReviewAt, Refuge, LastOpening, Attempted);
            BusinessAction.Try(tx =>
            {
                tx.Do(() => brain.CurrentZone = zone, () => brain.CurrentZone = prior);
                if (!WorkerCalendarPart.TryReserve(actor, duty, actor.ID, now, next, tx)
                    || !JourneyPart.TryBind(actor, duty, actor.ID, path, WalkPlan.PolicyVersion, new[] { stop }, tx)
                    || !schedule.TryEnroll(actor, tx)) return false;
                tx.ApplyAtCommit(() =>
                {
                    Started++;
                    WorkID = duty;
                    Result = VisitResult.Outward;
                    Response = WalkResponse.None;
                    ReviewAt = Refuge = 0;
                    LastOpening = null;
                    Attempted = false;
                }, () => (Started, WorkID, Result, Response, ReviewAt, Refuge, LastOpening, Attempted) = history);
                return true;
            });
        }

        bool MyTrip(JourneyPart trip) => trip != null && trip.Enrolled && trip.WorkID == WorkID
            && ParentEntity == trip.ParentEntity && trip.OwnerID == ParentEntity.ID
            && trip.Home.ZoneID == Home && trip.RequiredVisits.Count == (Result == VisitResult.TurnedBack ? 0 : 1);

        bool IJourneyVisit.TryVisit(JourneyPart trip, int occurrence, InventoryTransaction tx)
        {
            if (!MyTrip(trip) || trip.PendingVisit != occurrence || trip.Current.ZoneID != Destination) return false;
            int now = WorldClock.CurrentTick;
            if (Result != VisitResult.Outward) return true;
            if (!CommercialExchange.Beside(ParentEntity, Host) || !CommercialExchange.Willing(ParentEntity, Host))
                return Arrive(VisitResult.Absent, now, tx);
            return Shop(now, tx);
        }

        bool Arrive(VisitResult result, int tick, InventoryTransaction tx)
        {
            var before = (Result, LastVisit);
            tx.Do(() => (Result, LastVisit) = (result, tick), () => (Result, LastVisit) = before);
            return true;
        }

        bool IJourneyCompletion.TryFinish(JourneySchedulePart schedule)
        {
            var actor = ParentEntity;
            var trip = actor.GetPart<JourneyPart>();
            var duty = WorkID;
            return MyTrip(trip) && trip.Arrived && trip.Current.Equals(trip.Home) && BusinessAction.Try(tx =>
            {
                if (!JourneyPart.TryRelease(actor, duty, actor.ID, tx)) return false;
                schedule.Withdraw(actor, tx);
                tx.ApplyAtCommit(() => { WorkID = null; Returned++; }, () => { WorkID = duty; Returned--; });
                return true;
            });
        }

        // Reuse the ordinary local yield and detour checks. The one visit
        // lives on the journey itself, so its index needs no second update.
        bool IWalkAuthority.AllowsChange(JourneyPart trip) => MyTrip(trip);
        int IWalkAuthority.ReviewAfter { get => ReviewAt; set => ReviewAt = value; }
        int IWalkAuthority.Refuge { get => Refuge; set => Refuge = value; }
        string IWalkAuthority.CheckedReport { get => LastOpening; set => LastOpening = value; }
        WalkResponse IWalkAuthority.Decision { get => Response; set => Response = value; }
        IReadOnlyList<TravelPoint> IWalkAuthority.Alternate(JourneyPart trip, OverworldZoneManager world) => null;
        bool IWalkAuthority.TryShiftVisit(JourneyPart trip, int before, int after, InventoryTransaction tx) => MyTrip(trip);
    }
}
