using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    internal enum FreightWalkResult { Blocked, Stepped, LegComplete }

    /// <summary>The selected walk as agreed at booking, with progress by visit occurrence.</summary>
    [Serializable]
    public sealed class BookedFreightWalk
    {
        private const int DetourLimit = 4;
        private const int TravelerRow = WestBankFieldRun.TravelerRow;

        public RecordedRoute Route;
        public int Next;
        public int DetourTarget = -1;
        public int DetourRemaining;

        internal bool WaitingForCrossing => PointAt(Next)?.Kind == RouteFootfallKind.Crossing;

        internal bool CanStart(Entity courier, Zone zone)
        {
            var origin = PointAt(0);
            if (origin == null || origin.ZoneId != zone?.ZoneID || !CurrentCell(courier, zone, out var here)) return false;
            var target = zone.GetCell(origin.X, origin.Y);
            return target != null && (target == here
                ? LocalPorterPart.ClearStep(courier, zone, here)
                : LocalPorterPart.RouteToExactCell(courier, target, zone, DetourLimit) != null);
        }

        internal static BookedFreightWalk FromRecorded(RecordedRoute route)
        {
            if (route?.Points is not { Count: >= 4 and <= RouteRecording.MaxPoints } points || route.Truncated)
                return null;
            var first = points[0];
            var last = points[points.Count - 1];
            if (first?.ZoneId != RepairCultivationSite.ZoneID || first.Kind != RouteFootfallKind.Start
                || last?.ZoneId != MorrowfastSceneRuntime.ZoneID || last.Kind != RouteFootfallKind.Walk
                || (last.X, last.Y) != (WestBankProduceOrderPart.ArrivalX, WestBankProduceOrderPart.ArrivalY)) return null;

            int crossing = -1;
            var copy = new RecordedRoute { Name = route.Name };
            for (int i = 0; i < points.Count; i++)
            {
                var point = points[i];
                if (point == null || point.X < 0 || point.X >= Zone.Width || point.Y < 0 || point.Y >= Zone.Height)
                    return null;
                if (i > 0)
                {
                    var prior = points[i - 1];
                    if (point.Kind == RouteFootfallKind.Crossing)
                    {
                        if (crossing >= 0 || prior.ZoneId != RepairCultivationSite.ZoneID
                            || point.ZoneId != MorrowfastSceneRuntime.ZoneID || prior.Required || point.Required
                            || (prior.X, prior.Y) != (Zone.Width - 1, TravelerRow) || (point.X, point.Y) != (0, TravelerRow))
                            return null;
                        crossing = i;
                    }
                    else if (point.Kind != RouteFootfallKind.Walk || point.ZoneId != prior.ZoneId
                        || Math.Max(Math.Abs(point.X - prior.X), Math.Abs(point.Y - prior.Y)) != 1)
                        return null;
                }
                copy.Points.Add(new RecordedRoutePoint
                {
                    ZoneId = point.ZoneId, X = point.X, Y = point.Y, Kind = point.Kind, Required = point.Required
                });
            }
            if (crossing < 0) return null;
            copy.Points[crossing - 1].Y = WestBankFieldRun.CarrierRow;
            copy.Points[crossing].Y = WestBankFieldRun.CarrierRow;
            return new BookedFreightWalk { Route = copy };
        }

        internal static BookedFreightWalk FromLocal(RecordedRoute route, Entity courier, Entity shelf, Zone zone,
            out List<Cell> quotedSteps, Cell plannedStart = null, int maximumSteps = LocalPorterPart.MaximumSteps)
            => FromLocal(route, courier, zone, zone?.GetEntityCell(shelf), exact: false, out quotedSteps, plannedStart, maximumSteps);

        internal static BookedFreightWalk FromLocalToLanding(RecordedRoute route, Entity courier, Zone zone, Cell landing,
            out List<Cell> quotedSteps)
            => FromLocal(route, courier, zone, landing, exact: true, out quotedSteps);

        // A saved walk can be recognized from its recorded squares even when its first square
        // is occupied. Never inspect the terrain or other occupants to explain the seller's position.
        internal static void AddOccupiedStartRows(InventoryActionList rows, string actionName, Entity seller,
            Entity carrier, Cell destination, Cell loadedFrom = null, int maximumSteps = LocalPorterPart.MaximumSteps)
        {
            var zone = destination?.ParentZone;
            if (RouteRecording.Get(seller)?.Saved is not { Count: > 0 } routes || zone == null
                || zone.GetEntityCell(seller) is not { } here || zone.GetEntityCell(carrier) is not { } worker
                || !(seller.HasTag("Creature") || seller.HasTag("Solid") || seller.GetPart<PhysicsPart>()?.Solid == true)) return;
            // Ressa joins the first point from the rig. Merchant walks start beside the load.
            bool savedApproach = loadedFrom == null;
            int toStart = Math.Abs(here.X - worker.X) + Math.Abs(here.Y - worker.Y);
            if (toStart > (savedApproach ? DetourLimit : LocalPorterPart.MaximumSteps)) return;
            if (!savedApproach && (loadedFrom.ParentZone != zone
                || Math.Max(Math.Abs(here.X - loadedFrom.X), Math.Abs(here.Y - loadedFrom.Y)) != 1)) return;
            int remaining = maximumSteps - (savedApproach ? toStart : 0);
            for (int i = 0; i < Math.Min(routes.Count, RouteRecording.MaxRoutes); i++)
            {
                var route = routes[i];
                if (string.IsNullOrWhiteSpace(route?.Name) || route.Name.Length > RouteRecording.MaxNameLength
                    || route.Points is not { Count: > 0 } || !Matches(route.Points[0], here)
                    || !FitsLocalWalk(route, destination, savedApproach, remaining)) continue;
                string code = "occupied-route-start-" + route.Name;
                if (rows.Actions.Exists(row => row.DisabledCode == code)) continue;
                rows.AddDisabled(actionName, $"saved route: {route.Name}", code,
                    "You're standing on the first square of this route. Step aside and check again.", priority: 54);
            }
        }

        private static bool FitsLocalWalk(RecordedRoute route, Cell destination, bool exact, int maximumSteps)
        {
            if (route?.Points is not { Count: >= 2 } points || points.Count > maximumSteps + 1 || route.Truncated)
                return false;
            var zone = destination.ParentZone;
            int length = 0;
            for (int i = 0; i < points.Count; i++)
            {
                var point = points[i];
                if (point == null || point.ZoneId != zone.ZoneID || point.Kind != (i == 0 ? RouteFootfallKind.Start : RouteFootfallKind.Walk)
                    || !zone.InBounds(point.X, point.Y) || (!exact && Matches(point, destination))) return false;
                if (i == 0) continue;
                int dx = Math.Abs(point.X - points[i - 1].X), dy = Math.Abs(point.Y - points[i - 1].Y);
                if (Math.Max(dx, dy) != 1) return false;
                length += dx + dy; // The porter walks cardinally, even when the traveler walked diagonally.
            }
            var finish = points[points.Count - 1];
            return length <= maximumSteps
                && Math.Max(Math.Abs(finish.X - destination.X), Math.Abs(finish.Y - destination.Y)) == (exact ? 0 : 1);
        }

        private static BookedFreightWalk FromLocal(RecordedRoute route, Entity courier, Zone zone, Cell destination,
            bool exact, out List<Cell> quotedSteps, Cell plannedStart = null, int maximumSteps = LocalPorterPart.MaximumSteps)
        {
            quotedSteps = null;
            if (destination == null || destination.ParentZone != zone || !FitsLocalWalk(route, destination, exact, maximumSteps)
                || !CurrentCell(courier, zone, out var start))
                return null;
            if (plannedStart != null)
            {
                if (plannedStart.ParentZone != zone || !LocalPorterPart.ClearStep(courier, zone, plannedStart)) return null;
                start = plannedStart;
            }
            var copy = new RecordedRoute { Name = route.Name };
            var steps = new List<Cell>();
            var prior = start;
            foreach (var point in route.Points)
            {
                var target = zone.GetCell(point.X, point.Y);
                if (target == null || !LocalPorterPart.ClearStep(courier, zone, target)) return null;
                var leg = LocalPorterPart.RouteToExactCell(courier, target, zone, DetourLimit, plannedStart: prior);
                if (leg == null || steps.Count + leg.Count > maximumSteps) return null;
                steps.AddRange(leg);
                copy.Points.Add(new RecordedRoutePoint
                    { ZoneId = point.ZoneId, X = point.X, Y = point.Y, Kind = point.Kind, Required = point.Required });
                prior = target;
            }
            if (steps.Count == 0) return null;
            quotedSteps = steps;
            return new BookedFreightWalk { Route = copy };
        }

        internal FreightWalkResult Advance(Entity courier, Zone zone, Func<Cell, bool> step)
        {
            if (step == null || !CurrentCell(courier, zone, out var here) || Route?.Points == null
                || Next < 0 || Next > Route.Points.Count) return FreightWalkResult.Blocked;

            var point = PointAt(Next);
            if (point?.Kind == RouteFootfallKind.Crossing)
            {
                var departure = PointAt(Next - 1);
                if (zone.ZoneID == departure?.ZoneId)
                {
                    if (Matches(departure, here) && LocalPorterPart.ClearStep(courier, zone, here))
                        return FreightWalkResult.LegComplete;
                    return TryReach(courier, zone, here, Next - 1, step, recoveringEndpoint: true);
                }
                if (!Matches(point, here) || !LocalPorterPart.ClearStep(courier, zone, here))
                    return FreightWalkResult.Blocked;
                Next++;
                ClearDetour();
                point = PointAt(Next);
            }
            if (point == null)
            {
                if (Next != Route.Points.Count) return FreightWalkResult.Blocked;
                if (Matches(PointAt(Next - 1), here) && LocalPorterPart.ClearStep(courier, zone, here))
                    return FreightWalkResult.LegComplete;
                return TryReach(courier, zone, here, Next - 1, step, recoveringEndpoint: true);
            }
            if (point.ZoneId != zone.ZoneID) return FreightWalkResult.Blocked;

            // A booking can start on its first point. The paired departure can
            // also coincide with the immediately preceding recorded occurrence.
            if (Matches(point, here) && (Next == 0 || (!point.Required && PointAt(Next + 1)?.Kind == RouteFootfallKind.Crossing
                && Matches(PointAt(Next - 1), here))))
            {
                if (!LocalPorterPart.ClearStep(courier, zone, here)) return FreightWalkResult.Blocked;
                Next++;
                ClearDetour();
                return Advance(courier, zone, step);
            }

            if (DetourTarget >= Next)
                return CanRejoin(DetourTarget, zone) && DetourRemaining is > 0 and < DetourLimit
                    ? TryReach(courier, zone, here, DetourTarget, step) : FreightWalkResult.Blocked;

            for (int index = Next; CanRejoin(index, zone); index++)
            {
                var path = PathTo(courier, zone, here, index, DetourLimit, requireDeparture: index == Next && Next > 0);
                if (path is { Count: > 0 })
                    return TakeStep(courier, zone, path[0], index, DetourLimit, step, false);
            }
            return FreightWalkResult.Blocked;
        }

        /// <summary>The next square this walk would take now, without taking it.</summary>
        internal Cell NextStep(Entity courier, Zone zone)
        {
            Cell next = null;
            Advance(courier, zone, cell => { next = cell; return false; });
            return next;
        }

        internal bool IsNextPoint(Cell cell) => cell != null && Matches(PointAt(Next), cell);

        private bool CanRejoin(int index, Zone zone)
        {
            if (index - Next > DetourLimit || (Next == 0 && index != 0)) return false;
            for (int i = Next; i <= index; i++)
            {
                var point = PointAt(i);
                if (point == null || point.ZoneId != zone.ZoneID || point.Kind == RouteFootfallKind.Crossing
                    || (i < index && point.Required))
                    return false;
            }
            return true;
        }

        private FreightWalkResult TryReach(Entity courier, Zone zone, Cell here, int index,
            Func<Cell, bool> step, bool recoveringEndpoint = false)
        {
            int budget = DetourTarget == index ? Math.Min(DetourRemaining, DetourLimit) : DetourLimit;
            var path = PathTo(courier, zone, here, index, budget, requireDeparture: !recoveringEndpoint);
            return path is { Count: > 0 }
                ? TakeStep(courier, zone, path[0], index, budget, step, recoveringEndpoint)
                : FreightWalkResult.Blocked;
        }

        private List<Cell> PathTo(Entity courier, Zone zone, Cell here, int index, int budget, bool requireDeparture)
        {
            var point = PointAt(index);
            if (point?.ZoneId != zone.ZoneID || budget <= 0) return null;
            var target = zone.GetCell(point.X, point.Y);
            if (target != here) return LocalPorterPart.RouteToExactCell(courier, target, zone, budget);
            if (!requireDeparture || budget < 2) return null;
            foreach (var (dx, dy) in LocalPorterPart.ApproachDirections)
            {
                var nearby = zone.GetCell(here.X + dx, here.Y + dy);
                if (nearby != null && LocalPorterPart.ClearStep(courier, zone, nearby))
                    return new List<Cell> { nearby, here };
            }
            return null;
        }

        private FreightWalkResult TakeStep(Entity courier, Zone zone, Cell nextCell, int index, int budget,
            Func<Cell, bool> step, bool recoveringEndpoint)
        {
            int priorNext = Next;
            if (!step(nextCell)) return FreightWalkResult.Blocked;
            if (Next != priorNext) return FreightWalkResult.Stepped;
            if (CurrentCell(courier, zone, out var actual) && actual == nextCell && Matches(PointAt(index), actual))
            {
                if (!recoveringEndpoint) Next = index + 1;
                ClearDetour();
            }
            else
            {
                DetourTarget = index;
                DetourRemaining = budget - 1;
            }
            return FreightWalkResult.Stepped;
        }

        private void ClearDetour() { DetourTarget = -1; DetourRemaining = 0; }

        private RecordedRoutePoint PointAt(int index) => Route?.Points is { } points && index >= 0 && index < points.Count
            ? points[index] : null;

        private static bool Matches(RecordedRoutePoint point, Cell cell) => point != null
            && point.ZoneId == cell.ParentZone.ZoneID && (point.X, point.Y) == (cell.X, cell.Y);

        private static bool CurrentCell(Entity courier, Zone zone, out Cell cell)
        {
            cell = null;
            if (zone == null || courier?.SpatialZone != zone || !LocalGatheringClaims.Alive(courier)) return false;
            var world = WorldLocationContext.For(zone);
            if (world != null && (world.ActiveZone != zone || !world.CachedZones.TryGetValue(zone.ZoneID, out var current)
                || current != zone)) return false;
            cell = zone.GetEntityCell(courier);
            return cell?.ParentZone == zone && zone.GetCell(cell.X, cell.Y) == cell && cell.Objects.Contains(courier);
        }
    }
}
