using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// A* pathfinding over the zone grid (80x25).
    /// Pool-based node allocation for zero GC. Chebyshev heuristic for 8-directional movement.
    /// Mirrors Qud's FindPath (simplified: single-zone only, no cross-zone support yet).
    /// </summary>
    public class FindPath
    {
        private const int GridSize = Zone.Width * Zone.Height; // 2000

        // Pre-allocated pools (static, reused across searches)
        private static readonly CellNavigationValue[] Pool = new CellNavigationValue[GridSize*2];
        // Clear only nodes opened during the preceding search. A flat search
        // pays no reset cost for the second level or for unused ground.
        private static readonly int[] Touched = new int[GridSize*2];
        private static int touchedCount;
        private static readonly PathMinHeap OpenSet = new PathMinHeap(GridSize*2);

        // 8-directional neighbor offsets (N, NE, E, SE, S, SW, W, NW)
        private static readonly int[] DX = { 0, 1, 1, 1, 0, -1, -1, -1 };
        private static readonly int[] DY = { -1, -1, 0, 1, 1, 1, 0, -1 };
        // Cost: cardinal=10, diagonal=14 (approximates sqrt(2)*10)
        private static readonly int[] Cost = { 10, 14, 10, 14, 10, 14, 10, 14 };

        /// <summary>Whether a valid path was found.</summary>
        public bool Usable;

        /// <summary>Direction deltas from start to goal (exclusive of start position).</summary>
        public List<(int dx, int dy)> Steps;

        private FindPath() { }

        /// <summary>
        /// Run A* from (startX, startY) to (goalX, goalY) in the given zone.
        /// Returns a FindPath result with Usable and Steps.
        /// </summary>
        /// <param name="zone">The zone to pathfind in.</param>
        /// <param name="startX">Start X coordinate.</param>
        /// <param name="startY">Start Y coordinate.</param>
        /// <param name="goalX">Goal X coordinate.</param>
        /// <param name="goalY">Goal Y coordinate.</param>
        /// <param name="maxNodes">Maximum nodes to expand before giving up.</param>
        /// <summary>
        /// Run A* from (startX, startY) to (goalX, goalY) in the given zone.
        /// </summary>
        /// <param name="zone">The zone to pathfind in.</param>
        /// <param name="startX">Start X coordinate.</param>
        /// <param name="startY">Start Y coordinate.</param>
        /// <param name="goalX">Goal X coordinate.</param>
        /// <param name="goalY">Goal Y coordinate.</param>
        /// <param name="maxNodes">Maximum nodes to expand before giving up.</param>
        /// <param name="ignoreCreatures">If true, the PhysicsPart.Solid check omits
        /// Creature-tagged actors so combat approach can plan through temporary occupants.
        /// Stationary physical props still block. If false (default), all physical owners
        /// block. Solid-tag and door permission checks apply independently.</param>
        /// <param name="actor">When non-null, hazardous gas, liquid pools and
        /// slippery floors add a finite step cost across the prospective body
        /// (<see cref="TerrainNavigationWeight.ForStep"/>). The cost respects
        /// supported actor resistances and permits a sole hazardous route.
        /// null (default) preserves searches without hazard weighting.</param>
        /// <param name="avoidHazards">Reject steps with any actor-specific hazard weight, for optional actions.</param>
        /// <param name="canEnter">Optional read-only filter on candidate anchors, including the destination.</param>
        /// <param name="goalLevel">Destination for coordinate searches. Contact searches use the target's own level.</param>
        /// <param name="canEnterCell">Optional filter that sees the actual prospective floor.</param>
        public static FindPath Search(Zone zone, int startX, int startY, int goalX, int goalY,
            int maxNodes = 2000, bool ignoreCreatures = false, Entity actor = null, Entity contactTarget = null,
            bool avoidHazards = false, Func<Cell, bool> canContact = null, Func<int, int, bool> canEnter = null,
            WalkLevel goalLevel = WalkLevel.Ground, Func<Cell,bool> canEnterCell = null)
            => SearchCore(new FindPath { Steps=new List<(int,int)>() },zone,startX,startY,goalX,goalY,
                maxNodes,ignoreCreatures,actor,contactTarget,avoidHazards,canContact,canEnter,goalLevel,canEnterCell);

        // Like the node pool, this buffer is private to the synchronous search.
        // Only the first delta escapes. The caller may fire movement events
        // (and another search) as soon as we return.
        private static readonly FindPath Pursuit = new FindPath { Steps=new List<(int,int)>(1) };

        internal static bool PursuitStep(Zone zone,Entity actor,Entity observedTarget,
            int lastX,int lastY,WalkLevel lastLevel,out (int dx,int dy) step)
        {
            step=default;
            var start=zone.GetEntityCell(actor);
            if (start==null) return false;
            Pursuit.Steps.Clear();
            Pursuit.Usable=false;
            SearchCore(Pursuit,zone,start.X,start.Y,lastX,lastY,GridSize,false,actor,observedTarget,
                false,null,null,lastLevel,null);
            if (!Pursuit.Usable || Pursuit.Steps.Count==0) return false;
            step=Pursuit.Steps[0];
            return true;
        }

        private static FindPath SearchCore(FindPath result, Zone zone,int startX,int startY,int goalX,int goalY,
            int maxNodes,bool ignoreCreatures,Entity actor,Entity contactTarget,bool avoidHazards,
            Func<Cell,bool> canContact,Func<int,int,bool> canEnter,WalkLevel goalLevel,Func<Cell,bool> canEnterCell)
        {

            if (zone == null) return result;
            if (!zone.InBounds(startX, startY) || !zone.InBounds(goalX, goalY)) return result;

            // Same cell
            var startLevel=zone.LevelOf(actor);
            if (contactTarget!=null) goalLevel=zone.LevelOf(contactTarget);
            var layout=zone.UpperLayout;
            if (layout!=null && (!layout.Exists(startX,startY,startLevel) ||
                !layout.Exists(goalX,goalY,goalLevel))) return result;
            if (layout==null && goalLevel!=WalkLevel.Ground) return result;
            if (contactTarget == null && startLevel==goalLevel && startX == goalX && startY == goalY)
            {
                result.Usable = true;
                return result;
            }

            // Reset pool and open set
            while (touchedCount>0) Pool[Touched[--touchedCount]].Reset();
            OpenSet.Clear();

            int startIdx = CellIndex(startX,startY,startLevel);
            Touched[touchedCount++]=startIdx;
            int goalIdx = CellIndex(goalX,goalY,goalLevel);

            // A synchronous pursuit through open water often tests several
            // hundred wet cells. Without user predicates neither body's
            // shape nor the target can change during this search. Take just
            // the single-cell projection here, never across searches.
            bool fixedCosts = canContact == null && canEnter == null && canEnterCell == null;
            bool single = fixedCosts && actor != null && !actor.HasPart<SpatialFootprintPart>();
            bool vegetation = single && contactTarget != null && BarrenGroundRules.IsVegetation(actor);
            // Overlapping 3x3 contact queries can otherwise revisit a
            // dry square nine times. No state survives this search and
            // searches with user callbacks never share observations.
            Span<byte> noSteam = single ? stackalloc byte[GridSize] : default;
            noSteam.Clear();
            Cell point = null;
            if (single && contactTarget != null)
            {
                var body = zone.GetOccupiedCells(contactTarget);
                if (body.Count == 1) point = body[0];
            }

            // Initialize start node
            Pool[startIdx].X = startX;
            Pool[startIdx].Y = startY;
            Pool[startIdx].G = 0;
            Pool[startIdx].H = GoalHeuristic(zone,actor,contactTarget,startX,startY,goalX,goalY,startLevel,point);
            Pool[startIdx].F = Pool[startIdx].H;
            Pool[startIdx].ParentIndex = -1;
            Pool[startIdx].InOpen = true;
            Pool[startIdx].InClosed = false;

            OpenSet.Push(startIdx, Pool[startIdx].F);

            int expanded = 0;

            while (OpenSet.Count > 0 && expanded < maxNodes)
            {
                int currentIdx = OpenSet.Pop();

                // Already processed (can happen with duplicate pushes)
                if (Pool[currentIdx].InClosed) continue;

                Pool[currentIdx].InClosed = true;
                Pool[currentIdx].InOpen = false;
                expanded++;

                int cx = Pool[currentIdx].X;
                int cy = Pool[currentIdx].Y;

                // Goal reached
                var level=currentIdx<GridSize ? WalkLevel.Ground : WalkLevel.Upper;
                if (contactTarget == null ? currentIdx == goalIdx : level==goalLevel
                    && ContactDistance(zone,actor,cx,cy,level,contactTarget,point)==1
                    && (canContact == null || canContact(zone.GetCell(cx,cy,level))))
                {
                    result.Usable = true;
                    ReconstructPath(result, startIdx, currentIdx);
                    return result;
                }

                // Expand neighbors
                for (int dir = 0; dir < 8; dir++)
                {
                    int nx = cx + DX[dir];
                    int ny = cy + DY[dir];

                    if (!zone.InBounds(nx, ny)) continue;

                    var nextLevel=level;
                    if (layout!=null)
                    {
                        if (!layout.TryStep((cx,cy,level),DX[dir],DY[dir],out var step)) continue;
                        nextLevel=step.level;
                        // Terrain-only callers certify the original ground routes.
                        if (actor==null && nextLevel!=WalkLevel.Ground) continue;
                    }
                    int neighborIdx = CellIndex(nx,ny,nextLevel);

                    if (Pool[neighborIdx].InClosed) continue;

                    // Another edge often reaches an already-open pool. The
                    // charge for its door and terrain depends only on the
                    // destination and this actor, not the incoming direction.
                    // Reject a losing or tied price before querying the whole
                    // body again. Still test every possible improvement and
                    // every user filter, including the diagonal corner rule.
                    if (fixedCosts && Pool[neighborIdx].InOpen &&
                        Pool[currentIdx].G + Cost[dir] + Pool[neighborIdx].EntryCost >= Pool[neighborIdx].G)
                        continue;

                    // Fetch the neighbor cell once — reused for the
                    // passability check and the terrain/gas hazard penalty.
                    var neighborCell = zone.GetCell(nx,ny,nextLevel);

                    // Doors never inherit the legacy goal-cell shortcut. A capable
                    // actor may plan one paid opening action, without changing it.
                    int doorCost = DoorStepCost(zone, neighborCell, actor, single);
                    if (doorCost < 0) continue;
                    bool wideActor = !single && actor?.HasPart<SpatialFootprintPart>() == true;
                    if (single && contactTarget != null)
                    {
                        if (!zone.CanPlanSingleFoot(neighborCell, actor, vegetation, ignoreCreatures)) continue;
                    }
                    else if (wideActor || contactTarget != null)
                    {
                        if (!zone.CanPlanFootprint(actor,nx,ny,nextLevel,ignoreCreatures,true)) continue;
                    }
                    else if (neighborIdx != goalIdx)
                    {
                        if (neighborCell == null) continue;
                        if (!neighborCell.IsPassable()
                            && !(doorCost > 0 && zone.CanPlanFootprint(actor,nx,ny,nextLevel,ignoreCreatures,true))) continue;

                        // Physics-only props block even when temporary actors are
                        // omitted. Cell.IsPassable() does not include those props.
                        if (IsCellBlockedByPhysics(neighborCell, ignoreCreatures))
                            continue;
                    }

                    // Check diagonal movement isn't cutting through walls
                    if (DX[dir] != 0 && DY[dir] != 0)
                    {
                        var adjX = zone.GetCell(cx + DX[dir],cy,level);
                        var adjY = zone.GetCell(cx,cy + DY[dir],level);
                        if (wideActor)
                        {
                            if (!zone.CanPlanFootprint(actor,cx+DX[dir],cy,level,ignoreCreatures)
                                && !zone.CanPlanFootprint(actor,cx,cy+DY[dir],level,ignoreCreatures)) continue;
                        }
                        else if ((adjX == null || adjX.IsSolid()) && (adjY == null || adjY.IsSolid()))
                            continue; // Can't squeeze diagonally between two walls
                    }

                    if (canEnter != null && !canEnter(nx, ny)) continue;

                    // Ordinary movement may use a hazardous route at a cost.
                    // Optional trips can restrict this same search to safer steps.
                    if (canEnterCell!=null && !canEnterCell(neighborCell)) continue;
                    int hazardWeight = actor == null ? 0 : single
                        ? TerrainNavigationWeight.OnCell(neighborCell,actor,noSteam:noSteam)
                        : TerrainNavigationWeight.ForStepOn(zone,nx,ny,actor,nextLevel);
                    if (avoidHazards && hazardWeight > 0) continue;
                    int tentativeG = Pool[currentIdx].G + Cost[dir] + doorCost + hazardWeight;

                    if (!Pool[neighborIdx].InOpen)
                    {
                        // First visit
                        Touched[touchedCount++]=neighborIdx;
                        Pool[neighborIdx].X = nx;
                        Pool[neighborIdx].Y = ny;
                        Pool[neighborIdx].G = tentativeG;
                        Pool[neighborIdx].EntryCost = doorCost + hazardWeight;
                        Pool[neighborIdx].H = GoalHeuristic(zone,actor,contactTarget,nx,ny,goalX,goalY,nextLevel,point);
                        Pool[neighborIdx].F = tentativeG + Pool[neighborIdx].H;
                        Pool[neighborIdx].ParentIndex = currentIdx;
                        Pool[neighborIdx].InOpen = true;
                        OpenSet.Push(neighborIdx, Pool[neighborIdx].F);
                    }
                    else if (tentativeG < Pool[neighborIdx].G)
                    {
                        // Better path found — update and re-push (lazy deletion)
                        Pool[neighborIdx].G = tentativeG;
                        Pool[neighborIdx].F = tentativeG + Pool[neighborIdx].H;
                        Pool[neighborIdx].ParentIndex = currentIdx;
                        OpenSet.Push(neighborIdx, Pool[neighborIdx].F);
                    }
                }
            }

            // No path found
            return result;
        }

        private static int DoorStepCost(Zone zone, Cell target, Entity actor, bool single)
        {
            if (target == null) return -1;
            var cells = single ? new OccupiedCells(zone,target.X,target.Y,null,target.Level)
                : zone.GetOccupiedCells(actor,target.X,target.Y,target.Level);
            HashSet<Entity> seen = null;
            int cost = 0;
            if (actor == null)
            {
                foreach (var owner in target.Occupants)
                    if (owner.GetPart<DoorPart>()?.IsClosed == true) return -1;
                return 0;
            }
            foreach (var cell in cells)
            {
                if (cell == null) return -1;
                foreach (var owner in cell.Occupants)
                {
                    var door = owner.GetPart<DoorPart>();
                    if (door?.IsClosed != true) continue;
                    if (seen == null) seen = new HashSet<Entity>();
                    if (!seen.Add(owner)) continue;
                    if (!door.CanOperate(actor, zone)) return -1;
                    cost += 10;
                }
            }
            return cost;
        }

        /// <summary>Finds any reachable, non-overlapping body contact. One A*
        /// search considers all edges, including when the nearest edge is enclosed.</summary>
        public static FindPath ToContact(Zone zone, Entity actor, Entity target, int maxNodes = 2000, bool avoidHazards = false,
            Func<Cell, bool> canContact = null)
        {
            var from=actor==null ? null : zone?.GetEntityCell(actor);
            var to=target==null ? null : zone?.GetEntityCell(target);
            if(from==null || to==null) return new FindPath {Usable=false,Steps=new List<(int,int)>()};
            return Search(zone, from.X, from.Y, to.X, to.Y, maxNodes, false, actor, target, avoidHazards, canContact);
        }

        private static int ContactDistance(Zone zone, Entity actor, int x, int y, WalkLevel level,
            Entity target, Cell point) => point != null
                ? Math.Max(Math.Abs(point.X-x), Math.Abs(point.Y-y))
                : SpatialQuery.ProjectedDistance(zone,actor,x,y,level,target);

        private static int GoalHeuristic(Zone zone,Entity actor,Entity target,int x,int y,int goalX,int goalY,
            WalkLevel level,Cell point)
        {
            if(target==null) return Heuristic(x,y,goalX,goalY);
            int distance=ContactDistance(zone,actor,x,y,level,target,point);
            return distance==int.MaxValue ? 0 : Math.Max(0,distance-1)*10;
        }

        /// <summary>Chebyshev distance scaled by 10 (matching cardinal cost).</summary>
        private static int Heuristic(int x1, int y1, int x2, int y2)
        {
            int dx = Math.Abs(x2 - x1);
            int dy = Math.Abs(y2 - y1);
            // Chebyshev with diagonal cost: 10 * max(dx,dy) + 4 * min(dx,dy)
            // This gives exact cost for obstacle-free 8-directional movement
            return dx > dy ? 10 * dx + 4 * dy : 10 * dy + 4 * dx;
        }

        private static int CellIndex(int x,int y,WalkLevel level)
        {
            return (int)level * GridSize + y * Zone.Width + x;
        }

        /// <summary>
        /// Check physical occupancy, optionally omitting actual creatures.
        /// Noncreature props may be Physics.Solid without carrying a Solid tag.
        /// </summary>
        private static bool IsCellBlockedByPhysics(Cell cell, bool ignoreCreatures)
        {
            for (int i = 0; i < cell.Occupants.Count; i++)
            {
                var owner = cell.Occupants[i];
                if (ignoreCreatures && owner.HasTag("Creature")) continue;
                var physics = owner.GetPart<PhysicsPart>();
                if (physics != null && physics.Solid)
                    return true;
            }
            return false;
        }

        private static void ReconstructPath(FindPath result, int startIdx, int goalIdx)
        {
            // Walk backwards from goal to start, collecting direction deltas
            bool firstOnly=ReferenceEquals(result,Pursuit);
            int current = goalIdx;

            while (current != startIdx)
            {
                int parent = Pool[current].ParentIndex;
                int dx = Pool[current].X - Pool[parent].X;
                int dy = Pool[current].Y - Pool[parent].Y;
                if (!firstOnly || parent==startIdx) result.Steps.Add((dx,dy));
                current = parent;
            }

            // Reverse to get start→goal order
            if (!firstOnly) result.Steps.Reverse();
        }
    }
}
