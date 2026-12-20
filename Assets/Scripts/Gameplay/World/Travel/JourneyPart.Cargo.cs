using System;

namespace CavesOfOoo.Core
{
    public sealed partial class JourneyPart
    {
        // Null means the ordinary walking or visit path still owns this action.
        JourneyOutcome? Haul(CargoRoutePart route, OverworldZoneManager world, TurnManager turns,
            WalkRules rules, out int footing)
        {
            footing = 0;
            var worker = ParentEntity;
            var source = worker.SpatialZone;
            var box = route.Box;
            if (route.DutyID != WorkID || box == null || route.Loading < 0 || route.Loading >= route.Counter
                || route.Counter >= steps.Length || worker.GetPart<CargoAssignmentPart>() is { } assignment
                    && (!assignment.Bound || assignment.Box != box || assignment.DutyID != WorkID))
                return JourneyOutcome.Blocked;
            if (Cursor < route.Loading) return null;
            var parked = Cursor == route.Loading ? new TravelPoint(Current.ZoneID, route.InitialX, route.InitialY)
                : steps[Cursor - 1];
            var before = new CargoPose(Current, parked);
            bool Together() => worker.GetPart<CargoRoutePart>() == route && route.Box == box
                && worker.SpatialZone == source && source.GetEntityCell(box) is { } at
                && CargoRoutePlanner.Point(at).Equals(parked)
                && (route.Support == null ? !box.HasPart<SledLoadPart>() : CargoSledSupport.Paired(box, route.Support));
            if (!Together()) return JourneyOutcome.Blocked;

            // Parking and taking hold each cost a normal opportunity. Losing
            // a grip independently must not teleport or reacquire the load.
            if (route.Gripped && (DragSystem.GetDragged(worker) != box || DragSystem.GetDragger(box) != worker))
                return JourneyOutcome.Blocked;
            if (Arrived || PendingVisit >= 0 || Cursor == route.Counter && !route.ParkedAtCounter)
            {
                if (!route.Gripped) return null;
                if (!DragSystem.Release(worker)) return JourneyOutcome.Blocked;
                route.Gripped = false;
                if (Cursor == route.Counter) route.ParkedAtCounter = true;
                return JourneyOutcome.Waiting;
            }
            if (!route.Gripped)
            {
                if (DragSystem.TryGrab(worker, box, source) != DragVerdict.Ok) return JourneyOutcome.Blocked;
                route.Gripped = true;
                return JourneyOutcome.Waiting;
            }

            int tick = turns.TickCount;
            bool crossing = steps[Cursor + 1].ZoneID != Current.ZoneID;
            int to = Cursor + (crossing ? 2 : 1);
            if (to >= steps.Length || crossing && (Array.BinarySearch(visits, Cursor + 1) >= 0
                || Cursor + 1 == route.Counter)) return JourneyOutcome.Blocked;
            var after = new CargoPose(steps[to], steps[to-1]);
            var grip = worker.GetPart<DragPart>();
            var equipment = CargoFittingsPart.Snapshot(box);
            bool CurrentChoice() => Together() && route.Gripped && OwnTurn(worker, turns) && Ready(worker, source)
                && turns.TickCount == tick && turns.OwnsJourneyAction(world, worker, source)
                && worker.GetPart<DragPart>() == grip && grip.Dragged == box && DragSystem.GetDragger(box) == worker
                && world.CachedZones.TryGetValue(after.Worker.ZoneID, out var zone)
                && TravelPassage.Regroup(worker, Current, after.Worker, world)
                && (!crossing || TravelPassage.Individual(worker, Current, after.Box, zone))
                && TravelPassage.Individual(worker, crossing ? after.Box : Current, after.Worker, zone)
                && equipment() && CargoRoutePlanner.Permits(world, worker, box, before, after, rules);
            if (!CurrentChoice()) return JourneyOutcome.Blocked;
            var destination = world.CachedZones[after.Worker.ZoneID];
            var lead = destination.GetCell(after.Worker.X, after.Worker.Y);
            var trailing = destination.GetCell(after.Box.X, after.Box.Y);
            int surcharge = 0;
            bool Authorize()
            {
                if (!CurrentChoice() || world.CachedZones[after.Worker.ZoneID] != destination
                    || lead != destination.GetCell(after.Worker.X, after.Worker.Y)
                    || trailing != destination.GetCell(after.Box.X, after.Box.Y)) return false;
                surcharge = WalkingFootingPart.EntrySurcharge(lead);
                return true;
            }
            if (!crossing)
            {
                if (!MovementSystem.TryMoveChecked(worker, source, lead.X - Current.X, lead.Y - Current.Y, Authorize))
                    return JourneyOutcome.Blocked;
                Cursor = to;
            }
            else
            {
                if (route.EffortAt != Cursor)
                {
                    route.EffortAt = Cursor;
                    return JourneyOutcome.Waiting;
                }
                if (!source.TryCrossCargo(worker, route, lead, trailing, turns, Authorize, () =>
                    { Cursor = to; route.EffortAt = -1; })) return JourneyOutcome.Blocked;
            }
            footing = surcharge;
            return Arrived && At(worker, Current) ? JourneyOutcome.Arrived : JourneyOutcome.Moved;
        }
    }
}
