using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>Conservative preview of the local single-cell ground strike.</summary>
    public static class FieldSiteCoverage
    {
        public const int RequiredStrength = 6;
        private const int Radius = 3;
        private const int Width = 2 * Radius + 1;

        public readonly struct Contact
        {
            public int X { get; }
            public int Y { get; }
            public int Strength { get; }
            public string Direction { get; }
            public bool Known { get; }

            internal Contact(Cell cell, string direction, int strength, bool known)
            {
                X = cell.X;
                Y = cell.Y;
                Direction = direction;
                Strength = strength;
                Known = known;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Contact> Contacts { get; }
            public int? WeakestStrength { get; }
            public int CoveredCount { get; }
            public bool Mire { get; }
            public bool GroundOutOfSight { get; }
            public bool FrameOutOfSight { get; }
            public bool Incomplete => GroundOutOfSight || FrameOutOfSight;

            internal Report(List<Contact> contacts, int? weakestStrength, int coveredCount, bool mire,
                bool groundOutOfSight, bool frameOutOfSight)
            {
                Contacts = contacts;
                WeakestStrength = weakestStrength;
                CoveredCount = coveredCount;
                Mire = mire;
                GroundOutOfSight = groundOutOfSight;
                FrameOutOfSight = frameOutOfSight;
            }
        }

        public static Report Survey(FieldSitePart site, Zone zone)
        {
            if (site?.CurrentPlacement(zone) != true) return null;
            var target = site.ParentEntity;
            var frame = site.Defense;
            bool frameOutOfSight = frame != null && (zone.GetEntityCell(frame)?.IsVisible != true
                || frame.GetPart<RenderPart>()?.Visible != true);
            var response = frameOutOfSight ? null : frame?.GetPart<FieldSiteDefensePart>();
            if (response?.ParentEntity != frame || response?.Site != target
                || IsMire(target) && !FieldSiteAssignments.HasFittedFrame(site, zone)) response = null;
            return Observe(target, zone, response, frameOutOfSight);
        }

        internal static Report PreviewAssignment(Entity target, Zone zone, FieldSiteDefensePart response)
            => Observe(target, zone, response, frameOutOfSight: false);

        internal static bool IsMire(Entity target) => target?.BlueprintName == "CampPumpIntake";

        private static Report Observe(Entity target, Zone zone, FieldSiteDefensePart response, bool frameOutOfSight)
        {
            var center = zone.GetEntityCell(target);
            if (center?.IsVisible != true || target.HasPart<SpatialFootprintPart>()
                || target.GetPart<RenderPart>()?.Visible == false) return null;

            bool mire = IsMire(target);
            bool groundOutOfSight = false;
            var reached = mire ? null : ObserveRoamingApproaches(target, zone, center, out groundOutOfSight);
            var frame = response?.ParentEntity;
            var frameCell = frame == null ? null : zone.GetEntityCell(frame);
            bool ready = frameCell?.IsVisible == true && frame.GetPart<RenderPart>()?.Visible == true
                && response.Standing(zone) && !frame.HasEffect<BrokenEffect>() && !PlacementCheck.ObservedGroundHazard(zone, frameCell);
            var contacts = new List<Contact>(8);
            int? weakest = null;
            int covered = 0;

            for (int direction = 0; direction < 8; direction++)
            {
                var (dx, dy) = MovementSystem.DirectionToDelta(direction);
                var cell = zone.GetCell(center.X + dx, center.Y + dy);
                if (cell == null) continue;
                if (!cell.IsVisible)
                {
                    groundOutOfSight = true;
                    continue;
                }
                // A mire resident must already stand at a dry contact. Roaming ground
                // threats can instead approach through water, doors or temporary occupants.
                if (mire ? ObservedPermanentBlocks(cell).destination || PlacementCheck.ObservedGroundHazard(zone, cell)
                    : !reached[Radius + dx, Radius + dy]) continue;

                bool? reaches = ready ? response.ReachesContact(zone, cell, observed: true) : false;
                bool known = !frameOutOfSight && reaches.HasValue;
                if (!reaches.HasValue) groundOutOfSight = true;
                int strength = reaches == true
                    ? Math.Min(RequiredStrength, Math.Max(0, response.Strength)) : 0;
                string name = dy < 0 ? "north" : dy > 0 ? "south" : "";
                name += dx < 0 ? "west" : dx > 0 ? "east" : "";
                contacts.Add(new Contact(cell, name, strength, known));
                if (!known) continue;
                if (strength == RequiredStrength) covered++;
                weakest = weakest.HasValue ? Math.Min(weakest.Value, strength) : strength;
            }
            return new Report(contacts, weakest, covered, mire, groundOutOfSight, frameOutOfSight);
        }

        private static bool[,] ObserveRoamingApproaches(Entity target, Zone zone, Cell center, out bool groundOutOfSight)
        {
            int left = center.X - Radius, top = center.Y - Radius;
            var blocked = new bool[Width, Width];
            var corners = new bool[Width, Width];
            var reached = new bool[Width, Width];
            var edge = new Queue<(int x, int y)>(Width * Width);
            groundOutOfSight = false;
            for (int y = 0; y < Width; y++)
                for (int x = 0; x < Width; x++)
                {
                    var cell = zone.GetCell(left + x, top + y);
                    // A hidden cell may connect routes. Its contents cannot influence the reader.
                    groundOutOfSight |= cell != null && !cell.IsVisible;
                    var (destination, corner) = ObservedPermanentBlocks(cell);
                    blocked[x, y] = cell == center || destination;
                    corners[x, y] = corner || cell == center && target.HasTag("Solid");
                    if (!blocked[x, y] && (x == 0 || y == 0 || x == Width - 1 || y == Width - 1))
                    {
                        reached[x, y] = true;
                        edge.Enqueue((x, y));
                    }
                }

            while (edge.Count > 0)
            {
                var from = edge.Dequeue();
                for (int direction = 0; direction < 8; direction++)
                {
                    var (dx, dy) = MovementSystem.DirectionToDelta(direction);
                    int x = from.x + dx, y = from.y + dy;
                    if (x < 0 || x >= Width || y < 0 || y >= Width || blocked[x, y] || reached[x, y]) continue;
                    if (dx != 0 && dy != 0 && corners[x, from.y] && corners[from.x, y]) continue;
                    reached[x, y] = true;
                    edge.Enqueue((x, y));
                }
            }

            return reached;
        }

        // Single-cell pathfinding checks the Solid tag at a diagonal corner, and
        // also checks physics solidity when entering the destination itself.
        private static (bool destination, bool corner) ObservedPermanentBlocks(Cell cell)
        {
            if (cell == null) return (true, true);
            if (!cell.IsVisible) return (false, false);
            bool destination = false;
            foreach (var owner in cell.Occupants)
                if (WorldResourceActions.DisclosedGroundOccupant(owner, cell.ParentZone, cell)
                    && owner.HasTag("Terrain") && !owner.HasTag("Creature") && !owner.HasTag(WorldInteractionSystem.WorldMetadataTag)
                    && !owner.HasPart<DoorPart>() && !owner.HasPart<SealedLibraryBarrierPart>()
                    && owner.GetPart<PhysicsPart>()?.Takeable != true
                    && owner.GetPart<DestructiblePart>() is null or { Indestructible: true, Gone: false })
                {
                    if (owner.HasTag("Solid")) return (true, true);
                    destination |= owner.GetPart<PhysicsPart>()?.Solid == true;
                }
            return (destination, false);
        }
    }
}
