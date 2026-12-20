using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>Bounded ground travel for a single pedestrian. Reads only
    /// already-attached zones and explicitly supplied terrain summaries.
    /// No actor, job, post, zone, reservation or turn is created here.</summary>
    public static class TravelPlanner
    {
        const int W = Zone.Width, H = Zone.Height, Area = W * H;

        internal static int StepCost(TravelPoint from, TravelPoint to, WalkRisk risk) =>
            1 + (risk == WalkRisk.Exposed ? 40 : 0) + (from.ZoneID != to.ZoneID ? 6 : 0)
            + (to.X == 0 || to.Y == 0 || to.X == W-1 || to.Y == H-1 ? 1 : 0);

        /// <summary>Fresh wilderness stamps can claim unique residents. Suppressing
        /// duplicates changes obstacles before the upper floor is fitted. Those
        /// cells require a canonical world owner, even for an unoccupied route.</summary>
        public static bool CanSurveyTerrain(WorldMap map, string zoneID)
        {
            if (map == null || !TravelGround.ValidZone(zoneID)) return false;
            var p = WorldMap.FromZoneID(zoneID);
            if (map.GetPOI(p.x,p.y) != null) return true;
            int tier = WorldMapAuthoring.TierAt(p.x,p.y);
            return !StampCatalog.For(map.GetBiome(p.x,p.y)).Any(stamp =>
                stamp.MinTier <= tier && stamp.Chance > 0 && stamp.Legend.Values.Any(marker =>
                    marker?.StartsWith("spawn:",StringComparison.Ordinal) == true &&
                    LocalPeople.UniqueBlueprints.Contains(marker.Substring(6))));
        }

        public static WalkPlan Plan(OverworldZoneManager world, Entity traveler,
            IEnumerable<string> candidateZoneIDs, IEnumerable<TravelPoint> starts,
            IEnumerable<TravelPoint> goals, WalkRules rules = null)
        {
            if (!TravelGround.Eligible(traveler, rules)) return new WalkPlan(WalkRefusal.InvalidTraveler);
            if (world == null || candidateZoneIDs == null) return new WalkPlan(WalkRefusal.MissingTerrain);
            var ground = candidateZoneIDs.Distinct(StringComparer.Ordinal)
                .Where(id => TravelGround.ValidZone(id) && (world.CachedZones.ContainsKey(id) ||
                    rules?.Survey != null && CanSurveyTerrain(world.WorldMap,id)))
                .OrderBy(id => id, StringComparer.Ordinal)
                .Select(id => new TravelGround(world, id, traveler, rules)).ToArray();
            if (ground.Length == 0) return new WalkPlan(WalkRefusal.MissingTerrain);
            return new Search(ground, rules).Find(starts, goals);
        }

        // Preview only. CanStep and movement still require a physically empty
        // cell, even if the other walker has agreed to clear it.
        internal static WalkPlan AfterDeparture(OverworldZoneManager world, Entity traveler,
            TravelPoint start, TravelPoint goal, Entity departing)
        {
            var ground = new TravelGround(world, start.ZoneID, traveler, null);
            return new Search(new[] { ground }, null, departing).Find(new[] { start }, new[] { goal });
        }

        /// <summary>Recheck one edge against actual terrain. This is a pure
        /// preflight. Commit still owns movement vetoes, cost and effects.</summary>
        public static bool CanStep(OverworldZoneManager world, Entity traveler, TravelPoint from,
            TravelPoint to, WalkRules rules = null)
        {
            if (world == null || !TravelGround.Eligible(traveler, rules)
                || !TryDirection(from, to, out var exit)
                || !world.CachedZones.ContainsKey(from.ZoneID) || !world.CachedZones.TryGetValue(to.ZoneID, out var target)
                || !TravelPassage.Individual(traveler, from, to, target))
                return false;
            var a = new TravelGround(world, from.ZoneID, traveler, rules);
            var b = from.ZoneID == to.ZoneID ? a : new TravelGround(world, to.ZoneID, traveler, rules);
            return TravelGround.Permitted(from, a.Read(from,false), to, b.Read(to,false), exit, rules);
        }

        /// <summary>Address continuity only. Useful when reading a saved walk
        /// whose intermediate zones are unavailable. Does not grant passage.</summary>
        public static bool AreNeighbors(TravelPoint from, TravelPoint to) => TryDirection(from, to, out _);

        internal static bool TryDirection(TravelPoint from, TravelPoint to, out GroundExits exit)
        {
            exit = GroundExits.None;
            if (!TravelGround.ValidCell(from) || !TravelGround.ValidCell(to)
                || !TravelGround.ValidZone(from.ZoneID) || !TravelGround.ValidZone(to.ZoneID)) return false;
            foreach (var d in TravelGround.Directions)
            {
                if (!Next(from,d).Equals(to)) continue;
                exit = d.exit;
                return true;
            }
            return false;
        }

        internal static TravelPoint Next(TravelPoint at, (int x, int y, GroundExits exit, TransitionDirection direction) d)
        {
            if (!ZoneTransitionSystem.IsEdgeTransition(at.X, at.Y, d.x, d.y))
                return new TravelPoint(at.ZoneID, at.X + d.x, at.Y + d.y);
            string adjacent = WorldMap.GetAdjacentZoneID(at.ZoneID, d.x, d.y);
            var p = ZoneTransitionSystem.GetArrivalPosition(d.direction, at.X, at.Y);
            return new TravelPoint(adjacent, p.x, p.y);
        }

        struct Node
        {
            internal WalkSurface Surface;
            internal bool Sampled, Goal, Closed;
            internal int Cost, Parent; // 0 unseen, -1 start, otherwise predecessor index + 1
            internal int Priority, Slot;
        }

        sealed class Search
        {
            readonly WalkRules rules;
            readonly TravelGround[] ground;
            readonly Dictionary<string,int> offsets = new Dictionary<string,int>(StringComparer.Ordinal);
            readonly Node[] nodes;
            readonly int[] open;
            int count;
            int west = int.MaxValue, east = int.MinValue, north = int.MaxValue, south = int.MinValue;

            readonly Entity departing;
            internal Search(TravelGround[] ground, WalkRules rules, Entity departing = null)
            {
                this.departing = departing;
                this.rules = rules;
                this.ground = ground;
                for (int i = 0; i < ground.Length; i++) offsets.Add(ground[i].ID, i * Area);
                nodes = new Node[ground.Length * Area];
                open = new int[nodes.Length + 1];
            }

            // A partial survey may explore extra dead ends. Break equal costs
            // by address, independent of the heap shape or insertion order.
            // A decrease in cost moves the existing entry instead of allocating
            // another entry for every incoming edge.
            bool Before(int a, int b) => nodes[a].Priority < nodes[b].Priority ||
                nodes[a].Priority == nodes[b].Priority && a < b;

            void Place(int slot, int i)
            {
                open[slot] = i;
                nodes[i].Slot = slot;
            }

            void Offer(int index)
            {
                ref var node = ref nodes[index];
                node.Priority = node.Cost + Estimate(index);
                int slot = node.Slot == 0 ? ++count : node.Slot;
                while (slot > 1 && Before(index, open[slot / 2]))
                {
                    Place(slot,open[slot / 2]);
                    slot /= 2;
                }
                Place(slot,index);
            }

            int Take()
            {
                int first = open[1];
                nodes[first].Slot = 0;
                int last = open[count--];
                if (count == 0) return first;
                int slot = 1;
                while (2 * slot <= count)
                {
                    int child = 2 * slot;
                    if (child < count && Before(open[child+1],open[child])) child++;
                    if (!Before(open[child],last)) break;
                    Place(slot,open[child]);
                    slot = child;
                }
                Place(slot,last);
                return first;
            }

            int Index(TravelPoint p) => TravelGround.ValidCell(p) && offsets.TryGetValue(p.ZoneID, out int offset)
                ? offset + p.Y * W + p.X : -1;

            TravelPoint Point(int index) => new TravelPoint(ground[index / Area].ID,index % W,index % Area / W);

            WalkSurface Surface(int index, TravelPoint point)
            {
                ref var n = ref nodes[index];
                if (!n.Sampled)
                {
                    n.Surface = ground[index / Area].Read(point, true, departing);
                    n.Sampled = true;
                }
                return n.Surface;
            }

            // Manhattan distance to the bounding rectangle of legal goals is
            // consistent across exact opposite-edge crossings. Every step costs
            // at least one, and all exposure and border penalties are positive.
            int Estimate(int index)
            {
                var g = ground[index / Area];
                int x = g.Left + index % W, y = g.Top + index % Area / W;
                return Math.Max(0, Math.Max(west-x, x-east)) + Math.Max(0, Math.Max(north-y, y-south));
            }

            WalkRefusal Seed(IEnumerable<TravelPoint> candidates, bool goal)
            {
                var failure = goal ? WalkRefusal.NoGoal : WalkRefusal.NoStart;
                if (candidates == null) return failure;
                var valid = new SortedSet<int>();
                bool danger = false, unsupported = false;
                foreach (var p in candidates)
                {
                    if (p.Level != WalkLevel.Ground) { unsupported = true; continue; }
                    int i = Index(p);
                    if (i < 0) continue;
                    var tile = Surface(i,p);
                    if (!tile.Passable) continue;
                    if (tile.Risk >= WalkRisk.Immediate || (!goal && tile.Risk != WalkRisk.Clear))
                    {
                        danger = true;
                        continue;
                    }
                    valid.Add(i);
                }
                if (valid.Count == 0)
                    return danger ? WalkRefusal.Danger : unsupported ? WalkRefusal.UnsupportedFloor : failure;
                foreach (int i in valid)
                {
                    if (!goal)
                    {
                        nodes[i].Parent = -1;
                        Offer(i);
                        continue;
                    }
                    nodes[i].Goal = true;
                    int x = ground[i / Area].Left + i % W, y = ground[i / Area].Top + i % Area / W;
                    west = Math.Min(west, x);
                    east = Math.Max(east, x);
                    north = Math.Min(north, y);
                    south = Math.Max(south, y);
                }
                return WalkRefusal.None;
            }

            internal WalkPlan Find(IEnumerable<TravelPoint> starts, IEnumerable<TravelPoint> goals)
            {
                var refusal = Seed(goals, true);
                if (refusal == WalkRefusal.None) refusal = Seed(starts, false);
                if (refusal != WalkRefusal.None) return new WalkPlan(refusal);
                while (count != 0)
                {
                    int i = Take();
                    ref var current = ref nodes[i];
                    current.Closed = true;
                    if (current.Goal) return Reconstruct(i);
                    var from = Point(i);
                    foreach (var d in TravelGround.Directions)
                    {
                        var to = Next(from,d);
                        int j = Index(to);
                        if (j < 0 || nodes[j].Closed) continue;
                        ref var next = ref nodes[j];
                        int cost = current.Cost + 1;
                        if (next.Parent != 0 && cost >= next.Cost) continue;
                        var tile = Surface(j,to);
                        if (!TravelGround.Permitted(from,current.Surface,to,tile,d.exit,rules)) continue;
                        cost = current.Cost + StepCost(from, to, tile.Risk);
                        if (next.Parent != 0 && cost >= next.Cost) continue;
                        next.Parent = i + 1;
                        next.Cost = cost;
                        Offer(j);
                    }
                }
                return new WalkPlan(WalkRefusal.NoPath);
            }

            WalkPlan Reconstruct(int end)
            {
                var result = new List<TravelPoint>();
                int crossings = 0, exposed = 0;
                for (int i = end; i >= 0; i = nodes[i].Parent - 1)
                {
                    var point = Point(i);
                    if (result.Count > 0 && point.ZoneID != result[result.Count-1].ZoneID) crossings++;
                    if (nodes[i].Surface.Risk == WalkRisk.Exposed) exposed++;
                    result.Add(point);
                }
                result.Reverse();
                return new WalkPlan(result, nodes[end].Cost, crossings, exposed);
            }
        }
    }
}
