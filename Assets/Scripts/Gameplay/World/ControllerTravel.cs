using System;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Read-only, one-zone suggestions for controller travel. Every suggested
    /// body cell is known and safe; no movement, events, turns, door operation,
    /// target disclosure or cross-zone state is performed here. Callers re-query
    /// before executing each step and own cancellation and movement vetoes.
    /// </summary>
    public static class ControllerTravel
    {
        private const int CellCount = Zone.Width * Zone.Height;
        private static readonly int[] DX = { 0, 1, 1, 1, 0, -1, -1, -1 };
        private static readonly int[] DY = { -1, -1, 0, 1, 1, 1, 0, -1 };
        private static readonly int[] DirectionOrder = { 0, 1, -1, 2, -2, 3, -3, 4 };
        private enum Goal { Point, Edge, Frontier, Reachability }

        // Only a rendered hostile in view earns a specific explanation.
        public enum BlockReason { None, Unsafe, EnemyInSight }

        /// <summary>
        /// Detached results for one synchronous POI-menu construction. CanReach
        /// never reads the live world. Discard after any actor, world or visibility
        /// mutation; actual movement must use a fresh per-step query. The starting
        /// cell is reachable even though it requires no movement step.
        /// </summary>
        public sealed class ReachabilityMap
        {
            private readonly bool[] reached;
            internal ReachabilityMap(bool[] ownedResults) { reached = ownedResults; }

            public bool CanReach(int x,int y,WalkLevel level=WalkLevel.Ground)
            {
                if (reached==null || (uint)x>=Zone.Width || (uint)y>=Zone.Height) return false;
                int index=Index(x,y,level);
                return (uint)index<reached.Length && reached[index];
            }
        }

        private static int Index(int x,int y,WalkLevel level) => y*Zone.Width+x+(int)level*CellCount;

        private static readonly ReachabilityMap EmptyReachability = new ReachabilityMap(null);

        /// <summary>
        /// Build one bounded reachability snapshot for all candidate destinations
        /// in a POI menu. Invalid or dangerous contexts return an empty nonnull map.
        /// This uses the same admission rules as the step planners and performs no
        /// gameplay actions. Never retain the map as authority for later movement.
        /// </summary>
        public static ReachabilityMap BuildReachable(Zone zone, Entity actor)
            => BuildReachable(zone, actor, out _);

        public static ReachabilityMap BuildReachable(Zone zone, Entity actor, out BlockReason reason)
        {
            reason = CheckStart(zone, actor, out var start);
            if (reason != BlockReason.None) return EmptyReachability;
            return new Search(zone, actor, start, 1, 0).BuildReachable();
        }

        /// <summary>
        /// Approach the selected boundary without crossing it. Diagonals stop at
        /// either selected boundary. If that edge is not safely reachable through
        /// known cells, approach the furthest reachable known cell in the heading.
        /// Only nonzero unit directions are accepted. False always outputs (0,0).
        /// </summary>
        public static bool TryStepTowardEdge(Zone zone, Entity actor, int dx, int dy,
            out int stepX, out int stepY)
        {
            stepX = stepY = 0;
            if (dx < -1 || dx > 1 || dy < -1 || dy > 1 || (dx == 0 && dy == 0)
                || CheckStart(zone, actor, out var start) != BlockReason.None || AtEdge(zone,actor,start.X,start.Y,dx,dy,start.Level))
                return false;
            return new Search(zone, actor, start, dx, dy).Run(Goal.Edge, 0, 0, out stepX, out stepY);
        }

        /// <summary>
        /// Approach the nearest reachable known safe cell adjoining unknown space.
        /// Unknown neighbors are inspected only for visibility/exploration flags.
        /// Already standing at a frontier stops; this never steps blindly beyond it.
        /// </summary>
        public static bool TryStepTowardFrontier(Zone zone, Entity actor, out int stepX, out int stepY)
        {
            stepX = stepY = 0;
            if (CheckStart(zone, actor, out var start) != BlockReason.None || IsFrontier(zone,actor,start.X,start.Y,start.Level)) return false;
            return new Search(zone, actor, start, 1, 0).Run(Goal.Frontier, 0, 0, out stepX, out stepY);
        }

        /// <summary>
        /// Suggest one step toward a known local destination. A blocked, dangerous,
        /// unknown, out-of-bounds or already reached destination returns false and
        /// zero outputs. The returned step is a suggestion, not an executed action.
        /// </summary>
        public static bool TryStepTowardPoint(Zone zone, Entity actor, int x, int y,
            out int stepX, out int stepY,WalkLevel destination=WalkLevel.Ground)
        {
            stepX = stepY = 0;
            if (CheckStart(zone,actor,out var start)!=BlockReason.None || !Known(zone.GetCell(x,y,destination))
                || (start.X==x && start.Y==y && start.Level==destination)) return false;
            return new Search(zone, actor, start, Math.Sign(x - start.X), Math.Sign(y - start.Y))
                .Run(Goal.Point,x,y,out stepX,out stepY,destination);
        }

        /// <summary>
        /// Invalid local context, hazardous current contact or a currently visible
        /// living hostile stops convenience travel. Hidden enemies do not reveal
        /// themselves through this query. The shared steam contact safety query
        /// can conservatively reject unseen adjacent hot steam without revealing it.
        /// </summary>
        public static bool HasDanger(Zone zone, Entity actor) => CheckStart(zone, actor) != BlockReason.None;

        public static BlockReason CheckStart(Zone zone, Entity actor) => CheckStart(zone, actor, out _);

        private static BlockReason CheckStart(Zone zone, Entity actor, out Cell start)
        {
            start = null;
            if (zone == null || actor == null || WorldMap.IsWorldMapZoneID(zone.ZoneID)
                || actor.SpatialZone != zone || CombatSystem.IsDeathHandled(actor)
                || actor.GetStatValue("Hitpoints", 1) <= 0) return BlockReason.Unsafe;
            var physics = actor.GetPart<PhysicsPart>();
            if (physics?.InInventory != null || physics?.Equipped != null) return BlockReason.Unsafe;
            if (actor.HasPart<SpatialFootprintPart>() && !zone.IsFootprintCurrent(actor)) return BlockReason.Unsafe;
            start = zone.GetEntityCell(actor);
            if (start == null) return BlockReason.Unsafe;
            // An unseen hazard must not change the cue for an enemy already in view.
            bool unsafeHere = !SafePlacement(zone,actor,start.X,start.Y,start.Level);

            // Scan visible cells rather than hidden entity metadata. Occupants
            // includes a wide enemy's visible feet even when its anchor is hidden.
            bool Threat(Cell cell)
            {
                if (cell?.IsVisible!=true) return false;
                foreach (var other in cell.Occupants)
                {
                    if (other==null || other==actor || !other.HasTag("Creature")
                        || CombatSystem.IsDeathHandled(other) || other.GetStatValue("Hitpoints",1)<=0
                        || other.GetPart<RenderPart>()?.Visible==false) continue;
                    var brain=other.GetPart<BrainPart>();
                    if (brain?.Passive==true && !brain.IsPersonallyHostileTo(actor)) continue;
                    if (!FactionManager.IsHostile(other,actor)) continue;
                    if (other.HasPart<RenderPart>()) return true;
                    unsafeHere=true;
                }
                return false;
            }
            for (int y=0;y<Zone.Height;y++)
                for (int x=0;x<Zone.Width;x++)
                    if (Threat(zone.GetCell(x,y))) return BlockReason.EnemyInSight;
            if (zone.UpperLayout!=null)
                foreach (var deck in zone.UpperCells)
                    if (deck.Explored && Threat(deck)) return BlockReason.EnemyInSight;
            return unsafeHere ? BlockReason.Unsafe : BlockReason.None;
        }

        private static bool Known(Cell cell) => cell != null && (cell.IsVisible || cell.Explored);

        private static bool SafePlacement(Zone zone, Entity actor, int x, int y,WalkLevel level)
        {
            if (!Known(zone.GetCell(x,y,level))) return false;
            var cells = zone.GetOccupiedCells(actor,x,y,level);
            if (cells.Count == 0) return false;
            // Complete this pass before collision or hazard reads, including when
            // the physical body omits its own canonical anchor.
            foreach (var cell in cells) if (!Known(cell)) return false;
            if (!zone.CanPlanFootprint(actor,x,y,level,false)) return false;
            if (TerrainNavigationWeight.ForStepOn(zone,x,y,actor,level) > 0) return false;
            foreach (var cell in cells)
            {
                foreach (var other in cell.Occupants)
                {
                    if (other == null) continue;
                    if (other != actor && other.HasTag("Creature")) return false;
                    if (TriggerOnStepPart.PosesRisk(other, actor, cell, avoidUnknown: true)) return false;
                }
                // Actual fire emits heat to its perimeter. Known neighboring fire
                // is unsafe too; raw tile energy alone is not invented damage.
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        var nearby = zone.GetCell(cell.X+dx,cell.Y+dy,level);
                        if (!Known(nearby)) continue;
                        foreach (var other in nearby.Occupants)
                            if (IsFire(other)) return false;
                    }
            }
            return true;
        }

        private static bool IsFire(Entity owner)
        {
            if (owner == null) return false;
            if (owner.GetPart<ThermalPart>()?.IsAflame == true) return true;
            var effects = owner.GetPart<StatusEffectsPart>()?.GetAllEffects();
            if (effects != null)
                for (int i = 0; i < effects.Count; i++)
                    if (effects[i] is BurningEffect fire && fire.Owner == owner
                        && (fire.Duration > 0 || fire.Duration == Effect.DURATION_INDEFINITE)) return true;
            return false;
        }

        private static bool AtEdge(Zone zone,Entity actor,int x,int y,int dx,int dy,WalkLevel level)
        {
            foreach (var cell in zone.GetOccupiedCells(actor,x,y,level))
                if (cell != null && ((dx < 0 && cell.X == 0) || (dx > 0 && cell.X == Zone.Width - 1)
                    || (dy < 0 && cell.Y == 0) || (dy > 0 && cell.Y == Zone.Height - 1))) return true;
            return false;
        }

        private static bool IsFrontier(Zone zone,Entity actor,int x,int y,WalkLevel level)
        {
            foreach (var cell in zone.GetOccupiedCells(actor,x,y,level))
            {
                if (cell == null) continue;
                for (int d = 0; d < 8; d++)
                {
                    var next = zone.StepDestination(cell,cell.X+DX[d],cell.Y+DY[d]);
                    if (next != null && !Known(next)) return true;
                }
            }
            return false;
        }

        // Scratch is private to one query: one queue slot per potential surface cell and one
        // admission computation per anchor. No mutable-world cache survives a call.
        private sealed class Search
        {
            private readonly Zone zone;
            private readonly Entity actor;
            private readonly Cell start;
            private readonly int headingX, headingY, headingIndex;
            private readonly int[] queue;
            private readonly byte[] safety;
            private readonly bool[] visited;
            private readonly sbyte[] firstX,firstY;

            internal Search(Zone zone, Entity actor, Cell start, int dx, int dy)
            {
                this.zone = zone; this.actor = actor; this.start = start;
                int capacity=zone.UpperLayout==null ? CellCount : CellCount*2;
                queue=new int[capacity];
                safety=new byte[capacity];
                visited=new bool[capacity];
                firstX=new sbyte[capacity];
                firstY=new sbyte[capacity];
                headingX = dx; headingY = dy;
                for (int d = 0; d < 8; d++) if (DX[d] == dx && DY[d] == dy) { headingIndex = d; break; }
            }

            private bool Safe(int x,int y,WalkLevel level)
            {
                if (!zone.InBounds(x, y)) return false;
                int index=Index(x,y,level);
                if (safety[index] == 0) safety[index] = (byte)(SafePlacement(zone,actor,x,y,level) ? 1 : 2);
                return safety[index] == 1;
            }

            internal ReachabilityMap BuildReachable()
            {
                Run(Goal.Reachability, 0, 0, out _, out _);
                // Transfer the query-owned bits; no search or caller mutates them
                // afterward, and no zone/entity reference enters the public map.
                return new ReachabilityMap(visited);
            }

            internal bool Run(Goal goal,int targetX,int targetY,out int dx,out int dy,WalkLevel destination=WalkLevel.Ground)
            {
                dx = dy = 0;
                if (goal == Goal.Point && !Safe(targetX,targetY,destination)) return false;
                int initial=Index(start.X,start.Y,start.Level);
                int read = 0, count = 1, best = -1, bestProgress = 0, bestCross = int.MaxValue;
                queue[0] = initial; visited[initial] = true; safety[initial] = 1;
                while (read < count)
                {
                    int current = queue[read++], x = current % Zone.Width, y = current % CellCount / Zone.Width;
                    var level=current<CellCount ? WalkLevel.Ground : WalkLevel.Upper;
                    if (current != initial)
                    {
                        bool reached = goal == Goal.Point ? x == targetX && y == targetY && level==destination
                            : goal == Goal.Frontier ? IsFrontier(zone,actor,x,y,level)
                            : goal == Goal.Edge && AtEdge(zone,actor,x,y,headingX,headingY,level);
                        if (reached) { dx = firstX[current]; dy = firstY[current]; return true; }
                        if (goal == Goal.Edge)
                        {
                            int mx = x - start.X, my = y - start.Y;
                            int progress = mx * headingX + my * headingY;
                            int cross = Math.Abs(mx * headingY - my * headingX);
                            if ((headingX == 0 || mx * headingX >= 0) && (headingY == 0 || my * headingY >= 0)
                                && progress > 0 && (progress > bestProgress || (progress == bestProgress && cross < bestCross)))
                            { best = current; bestProgress = progress; bestCross = cross; }
                        }
                    }
                    for (int order = 0; order < 8; order++)
                    {
                        int d = (headingIndex + DirectionOrder[order] + 8) % 8;
                        int nx = x + DX[d], ny = y + DY[d];
                        if (!zone.InBounds(nx, ny)) continue;
                        var nextLevel=level;
                        if (zone.UpperLayout!=null)
                        {
                            if (!zone.UpperLayout.TryStep((x,y,level),DX[d],DY[d],out var step)) continue;
                            nextLevel=step.level;
                        }
                        int next=Index(nx,ny,nextLevel);
                        if (visited[next] || !Safe(nx,ny,nextLevel)) continue;
                        if (DX[d]!=0 && DY[d]!=0 && !Safe(nx,y,level) && !Safe(x,ny,level)) continue;
                        visited[next] = true;
                        firstX[next] = current == initial ? (sbyte)DX[d] : firstX[current];
                        firstY[next] = current == initial ? (sbyte)DY[d] : firstY[current];
                        queue[count++] = next;
                    }
                }
                if (best < 0) return false;
                dx = firstX[best]; dy = firstY[best]; return true;
            }
        }
    }
}
