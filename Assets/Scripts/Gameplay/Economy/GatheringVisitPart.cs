using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>A round trip between a workplace and a separate gathering
    /// site. The journey owns movement, energy, save progress and the visit
    /// action. The crop owns the goods and recovery time.</summary>
    public sealed class GatheringVisitPart : Part, IJourneyVisit, IJourneyCompletion, IJourneyReaction, IDoorVisit, IWalkAuthority, ILocalFootwork, ILocalReturn
    {
        public Entity Source;
        public string WorkID, Goods;
        public int Limit;
        public bool Opened;
        public int NextSurvey, RefugeStep;
        public WalkResponse Response;
        public string LastOpening;

        internal static bool Depart(GatheringShiftPart shift, LocalYieldPart crop, int tick)
        {
            var worker = shift.Worker;
            var zone = worker?.SpatialZone;
            var origin = zone?.GetEntityCell(worker);
            var source = shift.Source;
            var site = zone?.GetEntityCell(source);
            if (origin == null || site == null || source.SpatialZone != zone || shift.Workplace?.SpatialZone != zone
                || zone.GetEntityCell(shift.Workplace) != origin || !LocalLabor.Sound(shift.Workplace)
                || shift.ParentEntity != TurnManager.World || shift.ParentEntity.GetPart<JourneySchedulePart>() is not { StopNewDepartures: false } schedule
                || !LocalLabor.Ready(worker, source, tick) || worker.HasPart<JourneyPart>()
                || worker.Parts.Any(p => p is IJourneyVisit or IJourneyCompletion)
                || crop.Closed || !LocalLabor.Sound(source) || crop.Room(shift.Limit) <= 0
                || tick > int.MaxValue - shift.Interval || crop.RipeAt >= tick + shift.Interval
                || WorldLocationContext.For(zone) is not { } map) return false;
            var pen = source.GetPart<TendedPenPart>();
            if (pen != null && source.GetPart<DoorPart>()?.Usable(zone) != true) return false;
            var start = new TravelPoint(zone.ZoneID, origin.X, origin.Y);
            var end = new TravelPoint(zone.ZoneID, site.X, site.Y);
            var target = source.GetPart<GatheringSitePart>()?.Approach(site) ?? end;
            var steps = Path(map, worker, start, target);
            ClearAislePart waiting = null;
            if (steps == null && shift.Market != null)
            {
                waiting = ClearAislePart.Plan(shift, map, start, target, tick, out steps);
                if (waiting == null) return false;
            }
            if (steps == null) return false;
            if (pen != null) steps.Add(end);
            int stop = steps.Count - 1;
            if (stop < 1) return false;
            for (int i = stop - 1; i >= 0; i--) steps.Add(steps[i]);
            string id = "gather." + source.ID + "." + shift.Goods + "." + tick;
            var visit = new GatheringVisitPart { Source = source, Goods = shift.Goods, WorkID = id, Limit = shift.Limit };
            var brain = worker.GetPart<BrainPart>();
            var prior = brain.CurrentZone;
            return BusinessAction.Try(tx =>
            {
                if (waiting != null && !waiting.Start(schedule, id, tick, tick + shift.Interval, tx)) return false;
                tx.Do(() => brain.CurrentZone = zone, () => brain.CurrentZone = prior);
                if (!WorkerCalendarPart.TryReserve(worker, id, source.ID, tick, tick + shift.Interval, tx)
                    || !JourneyPart.TryBind(worker, id, source.ID, steps, WalkPlan.PolicyVersion, new[] { stop }, tx))
                    return false;
                tx.Do(() => worker.AddPart(visit), () => worker.RemovePart(visit));
                return schedule.TryEnroll(worker, tx);
            });
        }

        static List<TravelPoint> Path(OverworldZoneManager map, Entity worker, TravelPoint start, TravelPoint target)
        {
            WalkPlan From(TravelPoint at) =>
                TravelPlanner.Plan(map, worker, new[] { start.ZoneID }, new[] { at }, new[] { target });
            var plan = From(start);
            if (plan.Success && plan.ExposedVisits == 0) return plan.Steps.ToList();

            // In a cramped shop the carrier waiting for our goods can occupy
            // the only cardinal exit. Look for a free corner beside them.
            foreach (var d in TravelGround.Directions)
            foreach (int side in new[] { -1, 1 })
            {
                var via = new TravelPoint(start.ZoneID, start.X + d.x, start.Y + d.y);
                var corner = new TravelPoint(start.ZoneID, via.X - d.y * side, via.Y + d.x * side);
                if (!CanPass(map, worker, start, via, corner, null)) continue;
                plan = From(corner);
                if (plan.Success && plan.ExposedVisits == 0)
                    return new[] { start, via }.Concat(plan.Steps).ToList();
            }
            return null;
        }

        bool ILocalFootwork.CanPass(OverworldZoneManager map, TravelPoint from, TravelPoint via, TravelPoint to, WalkRules rules) =>
            CanPass(map, ParentEntity, from, via, to, rules);

        static bool CanPass(OverworldZoneManager map, Entity actor, TravelPoint from, TravelPoint via, TravelPoint to, WalkRules rules)
        {
            if (from.ZoneID != via.ZoneID || to.ZoneID != via.ZoneID
                || Math.Abs(from.X - to.X) != 1 || Math.Abs(from.Y - to.Y) != 1
                || !TravelPlanner.TryDirection(from, via, out var first) || !TravelPlanner.TryDirection(via, to, out var second)
                || !map.CachedZones.TryGetValue(from.ZoneID, out var zone)) return false;
            var aisle = zone.GetCell(via.X, via.Y);
            var porter = aisle.Objects.FirstOrDefault(e => e != actor && e.HasTag("Creature"));
            if (porter == null || !CommercialExchange.Willing(actor, porter) || !TravelGround.Eligible(actor, rules)
                || !TurnManager.World.Parts.OfType<TradeServicePart>().Any(s => s.Worker == porter)
                || !TravelPassage.Individual(actor, from, to, zone)
                || !TravelPassage.Individual(actor, from, via, zone)
                || !TravelPassage.Individual(actor, via, to, zone)) return false;
            var ground = new TravelGround(map, from.ZoneID, actor, rules);
            var floor = ground.Read(via, false, porter);
            var landing = ground.Read(to, false);
            return floor.Risk == WalkRisk.Clear && landing.Risk == WalkRisk.Clear
                && TravelGround.Permitted(from, ground.Read(from, false), via, floor, first, rules)
                && TravelGround.Permitted(via, floor, to, landing, second, rules)
                && rules?.MayTraverse?.Invoke(from, to) != false;
        }

        TravelPoint ILocalReturn.ReturnPoint(JourneyPart trip)
        {
            // If the gate closed during a retreat, approach from outside
            // again. Opening it still takes its own action.
            if (Source?.SpatialZone?.GetEntityCell(Source) is { } gate && Source.GetPart<DoorPart>()?.IsClosed == true
                && Source.GetPart<TendedPenPart>() is { } pen && trip.Current.Equals(CargoRoutePlanner.Point(gate)))
                return pen.Approach(gate);
            return trip.Current;
        }

        // Opening and closing each spend a turn. A gate left open by someone
        // else stays open. An obstructed threshold never moves its occupant.
        bool IDoorVisit.Allows(Entity actor, Zone zone, DoorPart door, bool open) =>
            actor == ParentEntity && Source?.SpatialZone == zone && door.ParentEntity == Source
            && actor.GetPart<JourneyPart>()?.WorkID == WorkID && (open || Opened);

        bool IJourneyReaction.TryReact(Entity actor, OverworldZoneManager map, TurnManager turns)
        {
            var trip = actor.GetPart<JourneyPart>();
            var zone = actor.SpatialZone;
            if (trip?.WorkID != WorkID || Source?.SpatialZone != zone
                || Source.GetPart<DoorPart>() is not { } door || zone.GetEntityCell(Source) is not { } cell
                || actor.GetPart<BrainPart>()?.Target != null) return false;
            var gate = new TravelPoint(zone.ZoneID, cell.X, cell.Y);
            var actual = CargoRoutePlanner.Point(zone.GetEntityCell(actor));
            if (!actual.Equals(trip.Current) && (!trip.Current.Equals(gate)
                || Source.GetPart<TendedPenPart>() is not { } pen || !actual.Equals(pen.Approach(cell)))) return false;
            if ((trip.Next?.Equals(gate) == true || trip.Current.Equals(gate)) && door.IsClosed)
            {
                if (door.TryVisit(actor, zone, true, this)) Opened = true;
                return true;
            }
            if (Opened && trip.Cursor > trip.RequiredVisits[0])
            {
                bool closed = !door.IsClosed && door.TryVisit(actor, zone, false, this);
                Opened = false;
                return closed;
            }
            return false;
        }

        bool IJourneyVisit.TryVisit(JourneyPart trip, int occurrence, InventoryTransaction tx)
        {
            if (trip.WorkID != WorkID || trip.ParentEntity != ParentEntity) return false;
            var crop = Source?.Parts.OfType<LocalYieldPart>().FirstOrDefault(c => c.Keeper == ParentEntity && c.Goods == Goods);
            // A missed harvest is an empty walk home. Never create a substitute
            // load, and never consume a new crop early after a faster walk.
            var shift = TurnManager.World.Parts.OfType<GatheringShiftPart>().FirstOrDefault(s => s.Source == Source
                && s.Worker == ParentEntity && s.Goods == Goods && s.NeedsInput());
            if (crop == null || crop.Closed || !LocalLabor.Sound(Source) || crop.Room(Limit) <= 0 || shift == null
                || Source.SpatialZone != ParentEntity.SpatialZone
                || TurnManager.World.GetPart<JourneySchedulePart>().StopNewDepartures) return true;
            if (!string.IsNullOrEmpty(shift.Delivery)) tx.BeforeCommit(shift.NeedsInput);
            return crop.TryGather(ParentEntity, Limit, WorldClock.CurrentTick, tx, trip);
        }

        bool IJourneyCompletion.TryFinish(JourneySchedulePart schedule)
        {
            var actor = ParentEntity;
            var trip = actor.GetPart<JourneyPart>();
            return trip?.WorkID == WorkID && BusinessAction.Try(tx =>
            {
                if (!JourneyPart.TryRelease(actor, WorkID, trip.OwnerID, tx)) return false;
                schedule.Withdraw(actor, tx);
                tx.ApplyAtCommit(() => actor.RemovePart(this), () => actor.AddPart(this));
                return true;
            });
        }

        int IWalkAuthority.ReviewAfter { get => NextSurvey; set => NextSurvey = value; }
        int IWalkAuthority.Refuge { get => RefugeStep; set => RefugeStep = value; }
        string IWalkAuthority.CheckedReport { get => LastOpening; set => LastOpening = value; }
        WalkResponse IWalkAuthority.Decision { get => Response; set => Response = value; }
        bool IWalkAuthority.AllowsChange(JourneyPart trip) => trip.WorkID == WorkID;
        IReadOnlyList<TravelPoint> IWalkAuthority.Alternate(JourneyPart trip, OverworldZoneManager world) => null;
        bool IWalkAuthority.TryShiftVisit(JourneyPart trip, int before, int after, InventoryTransaction tx) => after > trip.Cursor;
    }
}
