using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>Conservative preview of the local single-cell ground strike.</summary>
    public static class FieldSiteCoverage
    {
        public const int RequiredStrength = 6;
        private const int Radius = 3;
        private const int Width = 2 * Radius + 1;

        // Same clockwise bearings as MovementSystem.DirectionToDelta.
        private static readonly string[] Directions = { "north", "northeast", "east", "southeast", "south", "southwest", "west", "northwest" };
        private static readonly string[] Initials = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

        public readonly struct Contact
        {
            public int X { get; }
            public int Y { get; }
            public int Strength { get; }
            internal int Bearing { get; }
            internal string ShortDirection => Initials[Bearing];
            public string Direction => Directions[Bearing];
            public bool Known { get; }

            internal Contact(Cell cell, int direction, int strength, bool known)
            {
                X = cell.X;
                Y = cell.Y;
                Bearing = direction;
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

            internal string BoxReachText()
            {
                int seen = Contacts.Count(lane => lane.Known);
                if (seen == 0) return GroundOutOfSight ? "No approach in view to check. Some ground is out of sight." : "No outside approach in sight.";
                string unit = seen == 1 ? "square" : "squares";
                string text = $"Frame can stop ground strikes from {CoveredCount} of {seen} {unit} beside the box.";
                if (CoveredCount > 0 && CoveredCount < seen)
                {
                    bool showGaps = CoveredCount > seen / 2;
                    var directions = Contacts.Where(lane => lane.Known && (lane.Strength < RequiredStrength) == showGaps);
                    text += (showGaps ? " Cannot reach " : " Can reach ") + string.Join(", ", directions.Select(lane => lane.ShortDirection)) + ".";
                }
                return GroundOutOfSight ? text + " Some ground is out of sight." : text;
            }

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

        public static Report Survey(FieldSitePart site, Zone zone) => Survey(site, zone, null);

        internal static string MireOutletHint(Entity actor, Entity intake, Entity source, Zone zone, Cell outlet)
        {
            var site = intake?.GetPart<FieldSitePart>();
            if (site?.SiteOwner != actor || site.MireSource != source || !RouteWorkMenu.Visible(outlet)
                || !site.Current(zone)) return null;
            var before = Survey(site, zone);
            var after = Survey(site, zone, outlet);
            if (before == null || after == null || before.FrameOutOfSight || after.FrameOutOfSight) return null;
            int now = before.Contacts.Count(contact => contact.Known);
            int projected = after.Contacts.Count(contact => contact.Known);
            if (now == projected && before.CoveredCount == after.CoveredCount) return null;
            return projected == 0 ? "No observed dry bite positions remain after pumping."
                : $"The intake guard would cover {after.CoveredCount} of {projected} observed dry bite positions after pumping.";
        }

        private static Report Survey(FieldSitePart site, Zone zone, Cell wetOutlet)
        {
            if (site?.CurrentPlacement(zone) != true) return null;
            var target = site.ParentEntity;
            var frame = site.Defense;
            bool frameOutOfSight = frame != null && (zone.GetEntityCell(frame)?.IsVisible != true
                || frame.GetPart<RenderPart>()?.Visible != true);
            var response = frameOutOfSight ? null : frame?.GetPart<FieldSiteDefensePart>();
            if (response?.ParentEntity != frame || response?.Site != target
                || IsMire(target) && !FieldSiteAssignments.HasFittedFrame(site, zone)) response = null;
            return Observe(target, zone, response, frameOutOfSight, wetOutlet);
        }

        internal static Report PreviewAssignment(Entity target, Zone zone, FieldSiteDefensePart response)
            => Observe(target, zone, response, frameOutOfSight: false);

        internal static bool IsMire(Entity target) => target?.BlueprintName == "CampPumpIntake";

        private static Report Observe(Entity target, Zone zone, FieldSiteDefensePart response, bool frameOutOfSight, Cell wetOutlet = null)
        {
            var center = zone.GetEntityCell(target);
            if (center?.IsVisible != true || target.HasPart<SpatialFootprintPart>()
                || target.GetPart<RenderPart>()?.Visible == false) return null;

            bool mire = IsMire(target);
            bool groundOutOfSight = false;
            var reached = mire ? null : ObserveRoamingApproaches(target, zone, center, out groundOutOfSight);
            var frame = response?.ParentEntity;
            var frameCell = frame == null ? null : zone.GetEntityCell(frame);
            bool ready = frameCell?.IsVisible == true && frameCell != wetOutlet && frame.GetPart<RenderPart>()?.Visible == true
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
                if (mire ? cell == wetOutlet || ObservedPermanentBlocks(cell).destination || PlacementCheck.ObservedGroundHazard(zone, cell)
                    : !reached[Radius + dx, Radius + dy]) continue;

                bool? reaches = ready ? response.ReachesContact(zone, cell, observed: true, wetOutlet: wetOutlet) : false;
                bool known = !frameOutOfSight && reaches.HasValue;
                if (!reaches.HasValue) groundOutOfSight = true;
                int strength = reaches == true
                    ? Math.Min(RequiredStrength, Math.Max(0, response.Strength)) : 0;
                contacts.Add(new Contact(cell, direction, strength, known));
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
