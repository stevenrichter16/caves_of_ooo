using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    public enum RouteFootfallKind
    {
        Start = 0,
        Walk = 1,
        Crossing = 2,
        Gap = 3
    }

    [Serializable]
    public sealed class RecordedRoutePoint
    {
        public string ZoneId;
        public int X;
        public int Y;
        public RouteFootfallKind Kind;
        public bool Required;
    }

    [Serializable]
    public sealed class RecordedRoute
    {
        public string Name;
        public List<RecordedRoutePoint> Points = new List<RecordedRoutePoint>();
        public bool Truncated;
    }

    /// <summary>The player's surveyed walks and the draft being recorded.</summary>
    public sealed class RecordedRoutesPart : Part
    {
        public override string Name => "RecordedRoutes";
        public RecordedRoute Draft;
        public List<RecordedRoute> Saved = new List<RecordedRoute>();
    }

    /// <summary>Remembers committed player movement. A point's kind describes how the player reached it.</summary>
    public static class RouteRecording
    {
        public const int MaxNameLength = 40;
        public const int MaxPoints = 2048;
        public const int MaxRoutes = 32;

        public static RecordedRoutesPart Get(Entity actor) => actor?.HasTag("Player") == true
            ? actor.GetPart<RecordedRoutesPart>() : null;

        public static bool Start(Entity actor, Zone zone)
        {
            var here = PlayerCell(actor, zone);
            if (here == null || WorldMap.IsWorldMapZoneID(zone.ZoneID)) return false;
            var state = Get(actor);
            if (state?.Draft != null || state?.Saved?.Count >= MaxRoutes) return false;
            if (state == null)
            {
                state = new RecordedRoutesPart();
                actor.AddPart(state);
            }
            state.Draft = new RecordedRoute();
            state.Draft.Points.Add(Point(zone, here, RouteFootfallKind.Start));
            return true;
        }

        public static bool MarkRequired(Entity actor, Zone zone)
        {
            var draft = Get(actor)?.Draft;
            var here = PlayerCell(actor, zone);
            if (here == null || WorldMap.IsWorldMapZoneID(zone.ZoneID) || Last(draft?.Points) == null) return false;
            AppendGap(draft, zone, here);
            if (draft.Truncated) return false;
            var last = Last(draft.Points);
            last.Required = true;
            return true;
        }

        public static bool Save(Entity actor, Zone zone, string name)
        {
            var state = Get(actor);
            var draft = state?.Draft;
            var points = draft?.Points;
            var here = PlayerCell(actor, zone);
            if (here == null || WorldMap.IsWorldMapZoneID(zone.ZoneID) || Last(points) == null) return false;
            name = name?.Trim();
            if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength || name.Any(char.IsControl)
                || state.Saved?.Count >= MaxRoutes || state.Saved?.Any(route =>
                    string.Equals(route?.Name, name, StringComparison.OrdinalIgnoreCase)) == true) return false;

            AppendGap(draft, zone, here);
            if (points.Count < 2 || points.Any(point => point == null)) return false;
            var saved = new RecordedRoute { Name = name, Truncated = draft.Truncated };
            foreach (var point in points)
                saved.Points.Add(new RecordedRoutePoint
                {
                    ZoneId = point.ZoneId, X = point.X, Y = point.Y, Kind = point.Kind, Required = point.Required
                });
            (state.Saved ??= new List<RecordedRoute>()).Add(saved);
            state.Draft = null;
            return true;
        }

        public static bool Cancel(Entity actor)
        {
            var state = Get(actor);
            if (state?.Draft == null || !LocalGatheringClaims.Alive(actor)) return false;
            state.Draft = null;
            return true;
        }

        public static bool Delete(Entity actor, RecordedRoute route)
            => route != null && LocalGatheringClaims.Alive(actor) && Get(actor)?.Saved?.Remove(route) == true;

        public static void RecordWalk(Entity actor, Zone zone, Cell origin, int dx, int dy)
        {
            var draft = Get(actor)?.Draft;
            if (Last(draft?.Points) == null || draft.Truncated || WorldMap.IsWorldMapZoneID(zone?.ZoneID)) return;
            var here = PlayerCell(actor, zone);
            if (here == null)
            {
                RecordGapIfMoved(actor, actor?.SpatialZone);
                return;
            }
            if (here == origin) return;
            if (origin == null || zone.GetCell(origin.X, origin.Y) != origin)
            {
                AppendGap(draft, zone, here);
                return;
            }

            bool ordinaryStep = dx >= -1 && dx <= 1 && dy >= -1 && dy <= 1
                && here.X == origin.X + dx && here.Y == origin.Y + dy;
            AppendConnection(draft, zone, origin, zone, here, ordinaryStep ? RouteFootfallKind.Walk : RouteFootfallKind.Gap);
        }

        public static void RecordCrossing(Entity actor, Zone source, Cell departure, TransitionDirection direction, ZoneTransitionResult result)
        {
            var draft = Get(actor)?.Draft;
            if (Last(draft?.Points) == null || draft.Truncated || !result.Success) return;
            var destination = result.NewZone;
            var here = PlayerCell(actor, destination);
            if (here == null)
            {
                RecordGapIfMoved(actor, actor?.SpatialZone);
                return;
            }
            if (source == null || string.IsNullOrEmpty(source.ZoneID) || source == destination
                || departure == null || source.GetCell(departure.X, departure.Y) != departure)
            {
                AppendGap(draft, destination, here);
                return;
            }

            var arrival = ZoneTransitionSystem.GetArrivalPosition(direction, departure.X, departure.Y);
            bool matched = IsMatchingEdge(source, departure, direction, destination)
                && arrival.x == here.X && arrival.y == here.Y && result.NewPlayerX == here.X && result.NewPlayerY == here.Y;
            AppendConnection(draft, source, departure, destination, here, matched ? RouteFootfallKind.Crossing : RouteFootfallKind.Gap);
        }

        public static void RecordGapIfMoved(Entity actor, Zone zone)
        {
            var draft = Get(actor)?.Draft;
            var previous = Last(draft?.Points);
            if (previous == null || draft.Truncated) return;
            if (previous.ZoneId == zone?.ZoneID && WorldMap.IsWorldMapZoneID(previous.ZoneId)) return;
            var here = PlayerCell(actor, zone);
            if (here != null) AppendGap(draft, zone, here);
        }

        private static Cell PlayerCell(Entity actor, Zone zone)
        {
            if (zone == null || string.IsNullOrEmpty(zone.ZoneID) || actor?.HasTag("Player") != true
                || actor.SpatialZone != zone || !LocalGatheringClaims.Alive(actor)) return null;
            var here = zone.GetEntityCell(actor);
            return here?.ParentZone == zone && here.Objects.Contains(actor) ? here : null;
        }

        private static bool IsMatchingEdge(Zone source, Cell from, TransitionDirection direction, Zone destination)
        {
            if (WorldMap.IsWorldMapZoneID(source.ZoneID) || WorldMap.IsWorldMapZoneID(destination.ZoneID)) return false;
            var (dx, dy) = direction switch
            {
                TransitionDirection.North when from.Y == 0 => (0, -1),
                TransitionDirection.South when from.Y == Zone.Height - 1 => (0, 1),
                TransitionDirection.East when from.X == Zone.Width - 1 => (1, 0),
                TransitionDirection.West when from.X == 0 => (-1, 0),
                _ => (0, 0)
            };
            return (dx != 0 || dy != 0) && WorldMap.GetAdjacentZoneID(source.ZoneID, dx, dy) == destination.ZoneID;
        }

        private static void AppendConnection(RecordedRoute draft, Zone source, Cell departure,
            Zone destination, Cell arrival, RouteFootfallKind kind)
        {
            var points = draft.Points;
            var last = Last(points);
            if (At(last, destination, arrival)) return;
            bool missingDeparture = !At(last, source, departure);
            if (!CanAppend(draft, missingDeparture ? 2 : 1)) return;
            if (missingDeparture) points.Add(Point(source, departure, RouteFootfallKind.Gap));
            points.Add(Point(destination, arrival, kind));
        }

        private static void AppendGap(RecordedRoute draft, Zone zone, Cell here)
        {
            if (!At(Last(draft.Points), zone, here) && CanAppend(draft, 1))
                draft.Points.Add(Point(zone, here, RouteFootfallKind.Gap));
        }

        private static bool CanAppend(RecordedRoute draft, int count)
        {
            if (draft.Truncated) return false;
            if (draft.Points.Count <= MaxPoints - count) return true;
            draft.Truncated = true;
            return false;
        }

        private static RecordedRoutePoint Last(List<RecordedRoutePoint> points)
            => points is { Count: > 0 } ? points[points.Count - 1] : null;

        private static bool At(RecordedRoutePoint point, Zone zone, Cell here)
            => point != null && point.ZoneId == zone.ZoneID && point.X == here.X && point.Y == here.Y;

        private static RecordedRoutePoint Point(Zone zone, Cell here, RouteFootfallKind kind)
            => new RecordedRoutePoint { ZoneId = zone.ZoneID, X = here.X, Y = here.Y, Kind = kind };
    }
}
