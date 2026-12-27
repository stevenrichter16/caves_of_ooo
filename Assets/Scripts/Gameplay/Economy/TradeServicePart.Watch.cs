using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>A publicly posted shift. Only this location, revision,
    /// posting date and window are public. Service is never inferred.</summary>
    public sealed class WatchNoticePart : Part
    {
        public string Site;
        [SavedSnapshot] string ZoneID;
        public string Assignment;
        [SavedSnapshot] int X, Y;
        public int Revision, Posted, Start, End;

        public WatchNoticePart() { }
        internal WatchNoticePart(TravelPoint approach)
        {
            ZoneID = approach.ZoneID;
            X = approach.X;
            Y = approach.Y;
        }

        internal bool Current(Entity counter, int tick)
        {
            if (tick < Posted || tick - Posted >= WorldClock.DayLengthTicks || tick >= End || counter == null
                || ParentEntity?.SpatialZone == null || ParentEntity.SpatialZone != counter.SpatialZone
                || (ParentEntity != counter && SpatialQuery.Distance(counter.SpatialZone, counter, ParentEntity) > 1)
                || ParentEntity.GetPart<WatchSectionPart>() is not { } section
                || section.Revision != Revision || section.Site != Site
                || ParentEntity.GetPart<GuardContractPart>() is not { } board
                || board.Scheduled(Start)?.ID != Assignment || board.Area?.Matches(Site, Revision) != true
                || board.Area.ZoneID != ZoneID) return false;
            return true;
        }

        internal int Arrival(IReadOnlyList<TravelPoint> path, int depart, int speed)
        {
            if (path == null || speed <= 0) return -1;
            var at = new TravelPoint(ZoneID, X, Y);
            for (int i = 0; i < path.Count; i++)
            {
                if (!at.Equals(path[i])) continue;
                long expected = depart + ((long)i * TurnManager.ActionThreshold + speed - 1) / speed;
                if (expected >= Start && expected < End) return (int)expected;
            }
            return -1;
        }
    }

    public sealed partial class WatchSectionPart
    {
        internal void Publish(GuardContractPart board, GuardContractPart.Appointment shift)
        {
            var calendar = ParentEntity?.GetPart<WatchDispatchPart>()?.Calendar;
            if (board.ParentEntity != ParentEntity || board.Area?.Matches(Site, Revision) != true
                || shift.Proposed || shift.Closed || calendar?.GetPart<EstablishedRoadPart>() is not { } roads
                || !roads.TryGet(RoadID, out var road) || Occurrence < 0 || Occurrence >= road.Outward.Count
                || WorldLocationContext.For(ParentEntity.SpatialZone) is not { } map || map.WorldSeed != road.WorldSeed
                || !map.CachedZones.TryGetValue(board.Area.ZoneID, out var site)) return;
            var approach = road.Outward[Occurrence];
            var post = board.Area.Visit(site, 0);
            if (approach.ZoneID != site.ZoneID || post == null
                || System.Math.Abs(post.X - approach.X) + System.Math.Abs(post.Y - approach.Y) > 1) return;
            int now = WorldClock.CurrentTick;
            if (ParentEntity.Parts.Exists(p => p is WatchNoticePart prior && prior.Assignment == shift.ID)) return;
            ParentEntity.AddPart(new WatchNoticePart(approach) { Site = Site, Revision = Revision, Assignment = shift.ID,
                Posted = now, Start = shift.Window.Start, End = shift.EffectiveEnd });
            foreach (var part in calendar.Parts)
                if (part is TradeServicePart service && service.Home == ParentEntity && service.LastTick == now)
                    service.ReviewWatch(now);
        }
    }

    public sealed partial class TradeServicePart
    {
        public string PostedWatch;
        public int ExpectedWatchAt = -1, WatchReadAt = -1;

        internal WatchNoticePart PlanWatch(IReadOnlyList<TravelPoint> path, int depart, out int expected)
        {
            expected = -1;
            if (path == null || Worker == null || Home?.SpatialZone == null || depart < WorldClock.CurrentTick) return null;
            var zone = Home.SpatialZone;
            int speed = Worker.GetStatValue("Speed", TurnManager.DefaultSpeed);
            WatchNoticePart best = null;
            foreach (var counter in zone.GetReadOnlyEntitiesWithPart<WatchNoticePart>())
                foreach (var part in counter.Parts)
                {
                    if (part is not WatchNoticePart notice || !notice.Current(Home, WorldClock.CurrentTick)) continue;
                    int arrival = notice.Arrival(path, depart, speed);
                    if (arrival < 0 || best != null && (arrival > expected || arrival == expected
                        && string.CompareOrdinal(notice.Assignment, best.Assignment) >= 0)) continue;
                    best = notice;
                    expected = arrival;
                }
            return best;
        }

        internal void ReviewWatch(int now)
        {
            PostedWatch = null;
            ExpectedWatchAt = WatchReadAt = -1;
            if (Paused || Hold != ServiceHold.None || Worker?.GetPart<JourneyPart>() is not { Enrolled: true } trip
                || trip.WorkID != LastOrderID || PlanWatch(trip.Steps, now, out int expected) is not { } notice) return;
            PostedWatch = notice.Assignment;
            WatchReadAt = now;
            ExpectedWatchAt = expected;
        }
    }
}
