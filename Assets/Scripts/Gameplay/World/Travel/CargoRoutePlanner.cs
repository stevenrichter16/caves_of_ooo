using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    // Orientation is part of the search state. Two arrivals on the same
    // square can have completely different legal departures.
    internal readonly struct CargoPose : IEquatable<CargoPose>
    {
        internal readonly TravelPoint Worker, Box;
        internal CargoPose(TravelPoint worker, TravelPoint box) { Worker = worker; Box = box; }
        internal bool Valid => Worker.ZoneID == Box.ZoneID && TravelPlanner.AreNeighbors(Worker, Box);
        public bool Equals(CargoPose other) => Worker.Equals(other.Worker) && Box.Equals(other.Box);
        public override bool Equals(object other) => other is CargoPose p && Equals(p);
        public override int GetHashCode() => (Worker, Box).GetHashCode();
    }

    internal sealed class CargoRoute
    {
        internal readonly IReadOnlyList<TravelPoint> Steps;
        internal readonly TravelPoint InitialBox;
        internal readonly int Loading, Counter;
        internal CargoRoute(List<TravelPoint> steps, TravelPoint initialBox, int loading, int counter)
        {
            Steps = steps.AsReadOnly();
            InitialBox = initialBox;
            Loading = loading;
            Counter = counter;
        }
    }

    /// <summary>Search actual admitted ground for a particular equipment
    /// arrangement. The two halves of an edge are one placement. Preserve
    /// both addresses so action accounting and required stops remain exact.</summary>
    internal sealed class CargoRoutePlanner
    {
        readonly Entity worker, box, sled;
        readonly WalkRules rules;
        readonly Dictionary<string, TravelGround> terrain = new Dictionary<string, TravelGround>();
        readonly Dictionary<string, Zone> zones = new Dictionary<string, Zone>();
        readonly Dictionary<TravelPoint, WalkSurface> surfaces = new Dictionary<TravelPoint, WalkSurface>();

        CargoRoutePlanner(OverworldZoneManager world, IEnumerable<string> ids, Entity worker, Entity box,
            int extra, WalkRules input)
        {
            this.worker = worker;
            this.box = box;
            sled = box.GetPart<SledLoadPart>()?.Sled;
            var weight = CargoCapacityRules.Measure(box, worker);
            long gross = (long)weight.Gross + extra;
            if (!weight.Fits || !weight.CanHaul || extra < 0 || (long)weight.Used + extra > weight.Limit
                || gross > DragRules.MaxDragWeight(worker) || input?.ExtraWeight < 0
                || !WorldResourceActions.Ground(worker, worker.SpatialZone)
                || !WorldResourceActions.Ground(box, worker.SpatialZone) || worker.HasPart<SpatialFootprintPart>()
                || box.HasPart<SpatialFootprintPart>() || box.GetPart<PhysicsPart>()?.Solid != true
                || DragRules.CanDrag(worker, box) != DragVerdict.Ok
                || DragSystem.GetDragged(worker) is { } held && held != box
                || DragSystem.GetDragger(box) is { } other && other != worker
                || sled != null && !CargoSledSupport.Paired(box, sled)) return;
            long burden = (DragSystem.GetDragged(worker) == box ? extra : gross) + (input?.ExtraWeight ?? 0);
            if (burden > int.MaxValue) return;
            rules = new WalkRules
            {
                ExtraWeight = (int)burden,
                DangerAt = input?.DangerAt,
                MayTraverse = input?.MayTraverse
            };
            foreach (var id in ids)
                if (TravelGround.ValidZone(id) && !zones.ContainsKey(id)
                    && world.CachedZones.TryGetValue(id, out var zone) && zone.ZoneID == id
                    && WorldLocationContext.For(zone) == world)
                {
                    zones.Add(id, zone);
                    terrain.Add(id, new TravelGround(world, id, worker, rules));
                }
        }

        // The caller supplies authorized loading and destination stances.
        // Check the whole round trip before offering one outward movement.
        internal static CargoRoute Plan(OverworldZoneManager world, IEnumerable<string> corridor,
            Entity worker, Entity box, TravelPoint loading, CargoPose counter,
            int outwardPounds = 0, int returnPounds = 0, WalkRules rules = null)
        {
            var zone = worker?.SpatialZone;
            if (world == null || corridor == null || zone == null || box?.SpatialZone != zone
                || !counter.Valid || !TravelGround.Eligible(worker, rules)
                || zone.GetEntityCell(worker) is not { } at || zone.GetEntityCell(box) is not { } parked) return null;
            var home = new CargoPose(loading, Point(parked));
            if (!home.Valid || home.Equals(counter)) return null;
            var ids = corridor.Distinct().ToArray();
            var approach = TravelPlanner.Plan(world, worker, new[] { zone.ZoneID },
                new[] { Point(at) }, new[] { loading }, rules);
            if (!approach.Success) return null;
            var points = approach.Steps.ToList();
            int start = points.Count - 1;
            var outward = new CargoRoutePlanner(world, ids, worker, box, outwardPounds, rules);
            if (!outward.Find(home, counter, points)) return null;
            int stop = points.Count - 1;
            var back = new CargoRoutePlanner(world, ids, worker, box, returnPounds, rules);
            if (!back.Find(counter, home, points)) return null;
            return new CargoRoute(points, home.Box, start, stop);
        }

        internal static TravelPoint Point(Cell cell) => new TravelPoint(cell.ParentZone.ZoneID, cell.X, cell.Y, cell.Level);

        // Recheck the chosen route, including its parking positions, against
        // live terrain after callbacks. A different legal path is a new offer.
        internal static bool Recheck(CargoRoute route, OverworldZoneManager world, Entity worker, Entity box, int pounds)
        {
            if (world == null || worker == null || box == null || pounds < 0 || route == null || route.Loading != 0
                || route.Counter <= 0 || route.Counter >= route.Steps.Count - 1 || !TravelGround.Eligible(worker, null)
                || worker.SpatialZone?.GetEntityCell(worker) is not { } start
                || worker.SpatialZone.GetEntityCell(box) is not { } parked
                || !Point(start).Equals(route.Steps[0]) || !Point(parked).Equals(route.InitialBox)) return false;
            var home = new CargoPose(route.Steps[0], route.InitialBox);
            if (!home.Valid) return false;
            var pose = home;
            var ids = route.Steps.Select(p => p.ZoneID).Distinct().ToArray();
            var path = new CargoRoutePlanner(world, ids, worker, box, pounds, null);
            if (!path.Stand(home)) return false;
            for (int i = 1; i < route.Steps.Count; i++)
            {
                var next = route.Steps[i];
                if (!path.Step(pose, next, out var after)) return false;
                if (pose.Worker.ZoneID != next.ZoneID && (i == route.Counter || ++i >= route.Steps.Count
                    || !after.Box.Equals(next))) return false;
                if (!after.Worker.Equals(route.Steps[i])) return false;
                pose = after;
                if (i == route.Counter) path = new CargoRoutePlanner(world, ids, worker, box, 0, null);
            }
            return pose.Equals(home);
        }

        // Every execution check builds a fresh snapshot after any callback.
        internal static bool Permits(OverworldZoneManager world, Entity worker, Entity box,
            CargoPose start, CargoPose end, WalkRules rules = null)
        {
            if (world == null || box == null || worker == null || !start.Valid || !end.Valid) return false;
            var search = new CargoRoutePlanner(world, new[] { start.Worker.ZoneID, end.Worker.ZoneID },
                worker, box, 0, rules);
            var next = start.Worker.ZoneID == end.Worker.ZoneID ? end.Worker : end.Box;
            return search.Step(start, next, out var actual) && end.Equals(actual);
        }

        bool Find(CargoPose start, CargoPose goal, List<TravelPoint> route)
        {
            if (!Stand(start) || !Stand(goal)) return false;
            var queue = new Queue<CargoPose>();
            var parents = new Dictionary<CargoPose, CargoPose> { [start] = start };
            queue.Enqueue(start);
            while (queue.Count != 0)
            {
                var at = queue.Dequeue();
                foreach (var direction in TravelGround.Directions)
                {
                    var next = TravelPlanner.Next(at.Worker, direction);
                    if (!Step(at, next, out var to) || parents.ContainsKey(to)) continue;
                    parents.Add(to, at);
                    if (!to.Equals(goal)) { queue.Enqueue(to); continue; }
                    var reverse = new List<TravelPoint>();
                    while (!to.Equals(start))
                    {
                        var parent = parents[to];
                        reverse.Add(to.Worker);
                        if (to.Worker.ZoneID != parent.Worker.ZoneID) reverse.Add(to.Box);
                        to = parent;
                    }
                    reverse.Reverse();
                    route.AddRange(reverse);
                    return true;
                }
            }
            return false;
        }

        WalkSurface Read(TravelPoint point)
        {
            if (!TravelGround.ValidCell(point) || !terrain.TryGetValue(point.ZoneID, out var ground)) return default;
            if (!surfaces.TryGetValue(point, out var result))
                surfaces[point] = result = ground.Read(point, false, box);
            return result;
        }

        bool Stand(CargoPose pose)
        {
            if (!Read(pose.Worker).Passable || !Read(pose.Box).Passable) return false;
            var z = zones[pose.Box.ZoneID];
            var p = pose.Box;
            return z.CanPlaceFootprint(box, p.X, p.Y, ignoring: worker)
                && (sled == null || z.CanPlaceFootprint(sled, p.X, p.Y,
                    ignoring: z.GetEntityCell(box) == z.GetCell(p.X, p.Y) ? box : worker));
        }

        bool Walk(TravelPoint from, TravelPoint to, GroundExits exit) =>
            TravelGround.Permitted(from, Read(from), to, Read(to), exit, rules);

        bool Step(CargoPose at, TravelPoint next, out CargoPose to)
        {
            to = default;
            if (next.Equals(at.Box) || !TravelPlanner.TryDirection(at.Worker, next, out var direction)
                || !TravelPlanner.TryDirection(at.Box, at.Worker, out var facing)
                || !Walk(at.Box, at.Worker, facing) || !Walk(at.Worker, next, direction)) return false;
            if (at.Worker.ZoneID == next.ZoneID)
            {
                to = new CargoPose(next, at.Worker);
                return Stand(to);
            }
            if (direction != facing || !Plain(at.Worker) || !Plain(next)
                || !CargoPermitPart.MayEnter(box, worker, next.ZoneID)
                || sled != null && !CargoPermitPart.MayEnter(sled, worker, next.ZoneID)) return false;
            var d = TravelGround.Directions.First(delta => delta.exit == direction);
            var inside = TravelPlanner.Next(next, d);
            to = new CargoPose(inside, next);
            return inside.ZoneID == next.ZoneID && Walk(next, inside, direction) && Stand(to);
        }

        // A participant passes through each edge square without standing
        // there for callbacks. Unknown contact behavior is never skipped.
        bool Plain(TravelPoint point)
        {
            var zone = zones[point.ZoneID];
            var c = zone.GetCell(point.X, point.Y);
            if (zone.TileState.Get(c.X, c.Y)?.IsEmpty == false || !zone.KeepsSurfaceAccess(c, box)
                || sled != null && !zone.KeepsSurfaceAccess(c, sled)) return false;
            foreach (var e in c.Occupants)
            {
                if (e == worker || e == box || e == sled) continue;
                if (!e.HasTag("Terrain") || e.HasTag("ExcludeZoneArrival")
                    || e.BlueprintName is not ("Grass" or "Floor" or "StoneFloor")) return false;
                foreach (var part in e.Parts)
                    if (part is not PhysicsPart && part is not RenderPart && part is not ExaminablePart) return false;
            }
            return true;
        }
    }
}
