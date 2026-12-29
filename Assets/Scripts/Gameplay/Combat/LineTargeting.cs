using System.Collections.Generic;
using System;

namespace CavesOfOoo.Core
{
    public class LineTraceResult
    {
        public List<Point> Path = new List<Point>();
        public Cell ImpactCell;
        public Cell LastTraversableCell;
        public Entity HitEntity;
        public bool BlockedBySolid;

        public bool HasImpactCell => ImpactCell != null;

        public Point GetImpactPoint()
        {
            if (ImpactCell != null)
                return new Point(ImpactCell.X, ImpactCell.Y);

            if (Path.Count > 0)
                return Path[Path.Count - 1];

            return new Point(-1, -1);
        }
    }

    /// <summary>
    /// Shared straight-line targeting helper for projectile-style abilities.
    /// </summary>
    public static class LineTargeting
    {
        public static LineTraceResult TraceFirstImpact(
            Zone zone,
            Entity caster,
            int startX,
            int startY,
            int dx,
            int dy,
            int maxRange) => TraceDirection(zone, caster, startX, startY, dx, dy, maxRange, false);

        public static LineTraceResult TraceMeleeReach(Zone zone, Entity attacker, int startX, int startY,
            int dx, int dy, int reach) => TraceDirection(zone, attacker, startX, startY, dx, dy, reach, true);

        // The sight line can extend beyond the swing. As in StepTrace, a
        // creature intercepts before solid cover, and loose goods do not.
        // Never trace the physical line and try to redact its endpoint.
        internal static Entity FirstVisibleMeleeContact(Cell source, Entity actor, int dx, int dy, out int distance)
        {
            var zone = source.ParentZone;
            distance = 0;
            if (dx == 0 && dy == 0) return null;
            while (++distance <= Math.Max(Zone.Width, Zone.Height))
            {
                var cell = zone.GetCell(source.X + dx * distance, source.Y + dy * distance, source.Level);
                if (cell == null || !cell.IsVisible || !cell.Explored) return null;
                foreach (var body in cell.Occupants)
                    if (body != actor && body.HasTag("Creature")
                        && WorldResourceActions.DisclosedGroundOccupant(body, zone, cell)
                        && Skills.SkillCombatHelpers.IsPlacedSkillOwner(body, zone))
                        return body;
                if (cell.VisiblyBlocksMovement(actor)) return null;
            }
            return null;
        }

        private static LineTraceResult TraceDirection(Zone zone, Entity caster, int startX, int startY,
            int dx, int dy, int maxRange, bool melee)
        {
            var result = new LineTraceResult();

            if (zone == null || maxRange <= 0)
                return result;

            if (dx == 0 && dy == 0)
                return result;

            int x = startX;
            int y = startY;

            for (int step = 0; step < maxRange; step++)
            {
                x += dx;
                y += dy;
                if (StepTrace(zone, caster, x, y, result, melee))
                    return result;
            }

            return result;
        }

        public static LineTraceResult TraceFirstImpactToTarget(
            Zone zone,
            Entity caster,
            int startX,
            int startY,
            int targetX,
            int targetY,
            int maxRange)
        {
            var result = new LineTraceResult();

            if (zone == null || maxRange < 0 || !zone.InBounds(startX, startY) || !zone.InBounds(targetX, targetY))
                return result;

            int distance = AIHelpers.ChebyshevDistance(startX, startY, targetX, targetY);
            if (distance > maxRange)
                return result;

            if (startX == targetX && startY == targetY)
            {
                result.ImpactCell = zone.GetCell(startX, startY, zone.LevelOf(caster));
                result.LastTraversableCell = result.ImpactCell;
                return result;
            }

            int x = startX;
            int y = startY;
            int dx = Math.Abs(targetX - startX);
            int dy = Math.Abs(targetY - startY);
            int sx = startX < targetX ? 1 : -1;
            int sy = startY < targetY ? 1 : -1;
            int err = dx - dy;
            int steps = 0;

            while ((x != targetX || y != targetY) && steps < maxRange)
            {
                int e2 = 2 * err;
                if (e2 > -dy)
                {
                    err -= dy;
                    x += sx;
                }
                if (e2 < dx)
                {
                    err += dx;
                    y += sy;
                }

                steps++;
                if (StepTrace(zone, caster, x, y, result))
                    return result;
            }

            return result;
        }

        /// <summary>
        /// Records a single trace step at (x, y) into result.
        /// Returns true if tracing should stop (out-of-bounds, null cell, hit entity, or solid wall).
        /// </summary>
        private static bool StepTrace(Zone zone, Entity caster, int x, int y, LineTraceResult result, bool melee = false)
        {
            if (!zone.InBounds(x, y))
                return true;

            Cell cell = zone.GetCell(x, y, zone.LevelOf(caster));
            if (cell == null)
                return true;

            result.Path.Add(new Point(x, y));
            result.ImpactCell = cell;
            bool blocked = melee ? cell.BlocksMovement(caster) : cell.IsSolid();
            if (!blocked)
                result.LastTraversableCell = cell;

            Entity hitCreature = GetFirstCreature(cell, caster);
            if (hitCreature != null)
            {
                result.HitEntity = hitCreature;
                return true;
            }

            // A loose item can be struck by a thrown projectile. A reaching blade passes over it.
            Entity hitObject = melee ? null : GetFirstTargetableObject(cell, caster);
            if (hitObject != null)
            {
                result.HitEntity = hitObject;
                return true;
            }

            if (blocked)
            {
                result.BlockedBySolid = true;
                return true;
            }

            return false;
        }

        private static Entity GetFirstTargetableObject(Cell cell, Entity caster)
        {
            if (cell == null)
                return null;

            for (int i = 0; i < cell.Occupants.Count; i++)
            {
                Entity entity = cell.Occupants[i];
                if (entity == caster)
                    continue;
                if (entity.HasTag("Creature"))
                    continue;
                // Real gas clouds carry Physics for placement, but are a medium
                // a projectile crosses, not physical impact objects. Keep loose
                // nonsolid items and ordinary scenery as existing interceptors.
                if (entity.HasTag("Gas") && entity.HasPart<GasPoolPart>())
                    continue;
                // Authored multi-cell scenery has one destructible owner at
                // every occupied surface. Ordinary terrain retains its
                // established geometry-only projectile behavior.
                // The frame is still an entity when open. Only the closed leaf intercepts a shot.
                if (entity.GetPart<DoorPart>() is { IsClosed: false }) continue;
                if (entity.HasTag("Wall") || entity.HasTag("Terrain"))
                {
                    if (entity.HasPart<SpatialFootprintPart>()
                        && entity.GetPart<DestructiblePart>()?.Gone == false)
                        return entity;
                    continue;
                }

                if (entity.GetStat("Hitpoints") != null
                    || entity.GetPart<ThermalPart>() != null
                    || entity.GetPart<MaterialPart>() != null
                    || entity.GetPart<PhysicsPart>() != null)
                {
                    return entity;
                }
            }

            return null;
        }

        private static Entity GetFirstCreature(Cell cell, Entity caster)
        {
            if (cell == null)
                return null;

            for (int i = 0; i < cell.Occupants.Count; i++)
            {
                Entity entity = cell.Occupants[i];
                if (entity == caster)
                    continue;
                if (entity.HasTag("Creature"))
                    return entity;
            }

            return null;
        }
    }
}
