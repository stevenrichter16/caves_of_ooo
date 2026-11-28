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

            internal Contact(Cell cell, string direction, int strength)
            {
                X = cell.X;
                Y = cell.Y;
                Direction = direction;
                Strength = strength;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Contact> Contacts { get; }
            public int? WeakestStrength { get; }
            public bool Incomplete { get; }

            internal Report(List<Contact> contacts, int? weakestStrength, bool incomplete)
            {
                Contacts = contacts;
                WeakestStrength = weakestStrength;
                Incomplete = incomplete;
            }
        }

        public static Report Survey(FieldSitePart site, Zone zone)
        {
            if (site?.Current(zone) != true || site.ParentEntity.HasPart<SpatialFootprintPart>()) return null;
            var center = zone.GetEntityCell(site.ParentEntity);
            if (!center.IsVisible) return null;

            int left = center.X - Radius, top = center.Y - Radius;
            var blocked = new bool[Width, Width];
            var corners = new bool[Width, Width];
            var reached = new bool[Width, Width];
            var edge = new Queue<(int x, int y)>(Width * Width);
            bool incomplete = false;
            for (int y = 0; y < Width; y++)
                for (int x = 0; x < Width; x++)
                {
                    var cell = zone.GetCell(left + x, top + y);
                    // A hidden cell may connect routes. Its contents cannot influence the reader.
                    incomplete |= cell?.IsVisible != true;
                    var (destination, corner) = ObservedPermanentBlocks(cell);
                    blocked[x, y] = cell == center || destination;
                    corners[x, y] = corner || cell == center && site.ParentEntity.HasTag("Solid");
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

            var defense = site.ReadyDefense(zone);
            var defenseCell = defense == null ? null : zone.GetEntityCell(defense);
            var contacts = new List<Contact>(8);
            int? weakest = null;
            for (int direction = 0; direction < 8; direction++)
            {
                var (dx, dy) = MovementSystem.DirectionToDelta(direction);
                if (!reached[Radius + dx, Radius + dy]) continue;
                var cell = zone.GetCell(center.X + dx, center.Y + dy);
                if (!cell.IsVisible) continue;
                int strength = defenseCell?.IsVisible == true
                    && AIHelpers.ChebyshevDistance(cell.X, cell.Y, defenseCell.X, defenseCell.Y) == DestructionSystem.StrikeReach
                    ? Math.Min(RequiredStrength, Math.Max(0, defense.GetPart<FieldSiteDefensePart>().Strength)) : 0;
                string name = dy < 0 ? "north" : dy > 0 ? "south" : "";
                name += dx < 0 ? "west" : dx > 0 ? "east" : "";
                contacts.Add(new Contact(cell, name, strength));
                weakest = weakest.HasValue ? Math.Min(weakest.Value, strength) : strength;
            }
            return new Report(contacts, weakest, incomplete);
        }

        // Single-cell pathfinding checks the Solid tag at a diagonal corner, and
        // also checks physics solidity when entering the destination itself.
        private static (bool destination, bool corner) ObservedPermanentBlocks(Cell cell)
        {
            if (cell == null) return (true, true);
            if (!cell.IsVisible) return (false, false);
            bool destination = false;
            foreach (var owner in cell.Occupants)
                if (owner.HasTag("Terrain") && !owner.HasPart<DoorPart>() && !owner.HasPart<SealedLibraryBarrierPart>()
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
