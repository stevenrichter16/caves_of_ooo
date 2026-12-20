using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // The sponsor supplies the actual investigation, terms and return
    // receipt. A sighting alone has no authority over any of those.
    internal interface ISearchWork
    {
        bool TryCheck(SearchAimPart aim, InventoryTransaction tx);
        bool TryCheckIn(SearchAimPart aim, InventoryTransaction tx);
    }

    /// <summary>One revisable search visit and a fixed return. The searcher
    /// must already be engaged and authorized to look for this subject.</summary>
    public sealed class SearchAimPart : Part, IJourneyVisit, IWalkAuthority
    {
        public string WorkID, SubjectID, PendingID, UsedID, LastOpening;
        public Entity Counter;
        public bool Returning, Recalled, CheckedIn;
        public int NextSurvey, RefugeStep;
        public WalkResponse Response;
        int IWalkAuthority.ReviewAfter { get => NextSurvey; set => NextSurvey = value; }
        int IWalkAuthority.Refuge { get => RefugeStep; set => RefugeStep = value; }
        string IWalkAuthority.CheckedReport { get => LastOpening; set => LastOpening = value; }
        WalkResponse IWalkAuthority.Decision { get => Response; set => Response = value; }
        bool IWalkAuthority.AllowsChange(JourneyPart trip) => Bound(trip);
        IReadOnlyList<TravelPoint> IWalkAuthority.Alternate(JourneyPart trip, OverworldZoneManager world) => null;
        bool IWalkAuthority.TryShiftVisit(JourneyPart trip, int before, int after, InventoryTransaction tx)
            => after > trip.Cursor && Bound(trip);

        internal bool Bound(JourneyPart trip) => trip != null && ParentEntity == trip.ParentEntity
            && trip.WorkID == WorkID && trip.Enrolled && !CheckedIn && !string.IsNullOrEmpty(SubjectID)
            && ParentEntity.GetPart<SearchAimPart>() == this
            && trip.RequiredVisits.Count == (Returning && Recalled ? 1 : 2)
            && trip.RequiredVisits[trip.RequiredVisits.Count-1] == trip.Steps.Count-1
            && trip.Home.Equals(trip.Steps[trip.Steps.Count-1]);

        public bool TryRedirect(WayReport report)
        {
            if (Recalled || Returning || !Bound(ParentEntity?.GetPart<JourneyPart>())
                || !Known(report) || PendingID == report.ID) return false;
            PendingID = report.ID;
            NextSurvey = 0;
            return true;
        }

        internal bool Known(WayReport report) => report != null && report.Fresh && report.ID != UsedID
            && report.SubjectID == SubjectID && report.Kind is WayFinding.Seen or WayFinding.Fallen
            && ParentEntity?.GetPart<WayReportsPart>()?.Latest(report.Kind, SubjectID) == report;

        public bool Recall()
        {
            if (Recalled || Returning || !Bound(ParentEntity?.GetPart<JourneyPart>())) return false;
            Recalled = true;
            PendingID = null;
            NextSurvey = 0;
            return true;
        }

        bool IJourneyVisit.TryVisit(JourneyPart trip, int occurrence, InventoryTransaction tx)
        {
            if (!Bound(trip)) return false;
            var handlers = ParentEntity.Parts.OfType<ISearchWork>().Take(2).ToArray();
            if (handlers.Length != 1) return false;
            if (Returning)
            {
                if (occurrence != trip.Steps.Count-1 || !trip.Current.Equals(trip.Home)
                    || Counter?.SpatialZone != ParentEntity.SpatialZone
                    || SpatialQuery.Distance(ParentEntity.SpatialZone, ParentEntity, Counter) > 1
                    || !handlers[0].TryCheckIn(this, tx)) return false;
                tx.Do(() => CheckedIn = true, () => CheckedIn = false);
                return true;
            }
            if (occurrence != trip.RequiredVisits[0] || !handlers[0].TryCheck(this, tx)) return false;
            tx.Do(() => Returning = true, () => Returning = false);
            return true;
        }
    }

    public sealed partial class JourneyPart
    {
        // The only revisable mandatory destination is a search assignment.
        // A commercial receipt and its original location cannot enter here.
        bool TryRetarget(OverworldZoneManager world, WalkRules rules, int tick)
        {
            var actor = ParentEntity;
            if (Provider(actor) is not SearchAimPart aim || actor.HasPart<CargoRoutePart>()
                || !aim.Bound(this) || aim.Returning || completed != 0
                || !aim.Recalled && string.IsNullOrEmpty(aim.PendingID)) return false;
            WayReport news = null;
            if (!aim.Recalled)
            {
                news = actor.GetPart<WayReportsPart>()?.Find(aim.PendingID);
                if (!aim.Known(news)) { aim.PendingID = null; return false; }
            }
            if (tick < aim.NextSurvey) return true;
            aim.Response = WalkResponse.Wait;
            aim.NextSurvey = tick <= int.MaxValue-120 ? tick+120 : int.MaxValue;
            var ids = steps.Select(p => p.ZoneID).Distinct().ToArray();
            if (ids.Length > 24 || news != null && !ids.Contains(news.At.ZoneID)) return true;

            // Use the reported location, even if the subject has since left.
            // Search the neighboring stance, since the subject can stand on it.
            IEnumerable<TravelPoint> Neighbors(TravelPoint at)
            {
                for (int y = at.Y-1; y <= at.Y+1; y++)
                for (int x = at.X-1; x <= at.X+1; x++)
                {
                    var p = new TravelPoint(at.ZoneID, x, y);
                    if (TravelGround.ValidCell(p)) yield return p;
                }
            }
            var checks = new WalkRules { ExtraWeight = rules?.ExtraWeight ?? 0, MayTraverse = rules?.MayTraverse,
                DangerAt = rules?.DangerAt };
            var way = TravelPlanner.Plan(world, actor, ids, new[] { Current },
                news == null ? new[] { Home } : Neighbors(news.At), checks);
            if (!way.Success || way.ExposedVisits != 0) return true;
            int at = Cursor + way.Steps.Count-1;
            var revised = steps.Take(Cursor).Concat(way.Steps).ToList();
            if (news != null)
            {
                var back = TravelPlanner.Plan(world, actor, ids, new[] { revised[at] }, new[] { Home }, checks);
                if (!back.Success || back.ExposedVisits != 0 || back.Steps.Count < 2) return true;
                revised.AddRange(back.Steps.Skip(1));
            }
            if (revised.Count > Limit || !aim.Bound(this) || !At(actor, Current)
                || news != null && !aim.Known(news)) return true;
            var oldSteps = steps;
            var oldVisits = visits;
            steps = revised.ToArray();
            visits = news == null ? new[] { at } : new[] { at, revised.Count-1 };
            if (!Valid()) { steps = oldSteps; visits = oldVisits; return true; }
            aim.UsedID = news?.ID;
            aim.PendingID = null;
            aim.Returning = news == null;
            aim.NextSurvey = 0;
            aim.Response = WalkResponse.Redirect;
            return true;
        }
    }
}
