using System;
using System.Collections.Generic;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Raw iron for the forge: a rust-red seam beside water in the Sodden, and against rock on the Stump and in
    /// ordinary caves. Runs after everything else and draws from its own generator, so no other content moves.
    /// Seams are never solid, so they cannot close a route.
    /// </summary>
    public sealed class IronSeepBuilder : IZoneBuilder
    {
        public const string Blueprint = "IronSeep";
        public string Name => "IronSeepBuilder";
        public int Priority => 9000;

        readonly int worldSeed, percent;
        readonly bool byWater;

        public IronSeepBuilder(int worldSeed, int percent, bool byWater)
        { this.worldSeed = worldSeed; this.percent = percent; this.byWater = byWater; }

        public bool BuildZone(Zone zone, EntityFactory factory, Random rng)
        {
            if (zone == null || factory?.Blueprints.ContainsKey(Blueprint) != true) return true;
            uint rank = WaysitePlan.Rank(worldSeed, zone.ZoneID, "iron-seep");
            if (rank % 100 >= percent) return true;
            var places = new List<(int x, int y)>();
            for (int x = 2; x < Zone.Width - 2; x++)
                for (int y = 2; y < Zone.Height - 2; y++)
                    if (Bare(zone, x, y) && Beside(zone, x, y)) places.Add((x, y));
            if (places.Count == 0) return true;
            var place = places[(int)(rank / 100 % (uint)places.Count)];
            if (BuilderSpawn.TryPlace(zone, factory, Blueprint, place.x, place.y) != null && Diag.IsChannelEnabled("worldgen"))
                Diag.Record("worldgen", "IronSeepPlaced", payload: new { zone = zone.ZoneID, place.x, place.y });
            return true;
        }

        static bool Bare(Zone zone, int x, int y)
        {
            var cell = zone.GetCell(x, y);
            return cell != null && !zone.GenReservedCells.Contains((x, y)) && cell.IsPassable()
                && cell.Objects.Count == 1 && cell.Objects[0].HasTag("Terrain");
        }

        bool Beside(Zone zone, int x, int y)
        {
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var cell = zone.GetCell(x + dx, y + dy);
                    if (cell == null) continue;
                    if (!byWater) { if (cell.IsWall()) return true; continue; }
                    foreach (var thing in cell.Objects) if (thing.HasPart<LiquidPoolPart>()) return true;
                }
            return false;
        }
    }
}
