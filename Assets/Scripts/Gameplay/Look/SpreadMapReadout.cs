using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>Strategic terrain is public. Landmark memory belongs to the
    /// observer and can only be earned while physically on that surface.</summary>
    public static class SpreadMapReadout
    {
        private static readonly string[,] surfaceIds = new string[WorldMap.Width, WorldMap.Height];

        internal static Zone CachedSurface(OverworldZoneManager manager, int x, int y)
        {
            string id = surfaceIds[x, y] ??= WorldMap.ToZoneID(x, y, 0);
            return manager.CachedZones.TryGetValue(id, out var surface) ? surface : null;
        }

        // Both chart views draw a surface if even one local cell has been seen.
        // Arriving across a local edge need not mark the world-map cell visited.
        internal static bool HasExploredGround(Zone surface)
        {
            if (surface == null) return false;
            foreach (var cell in surface.Cells)
                if (cell.Explored) return true;
            return false;
        }

        public static void Append(Entity player, Zone mapZone, Cell cell, List<string> lines)
        {
            if (mapZone?.ZoneID != WorldMap.WorldMapZoneID || cell?.IsVisible != true
                || !cell.Explored || cell.ParentZone != mapZone) return;
            var manager = WorldLocationContext.For(mapZone);
            var (x, y) = WorldMap.ZoneCellToWorldCell(cell.X, cell.Y);
            if (manager?.WorldMap == null || x < 0) return;
            var plan = manager.WorldMap.SpreadGeography?.At(x, y);
            if (plan != null)
                AppendTerrainAndLandmarks(player, mapZone, x, y, plan, lines);
            if (player?.SpatialZone != mapZone) return;
            lines.Add(HasExploredGround(CachedSurface(manager, x, y)) ? "Ground: charted on foot" : "Ground: uncharted");
        }

        private static void AppendTerrainAndLandmarks(Entity player, Zone mapZone, int x, int y, SpreadRegionCell plan, List<string> lines)
        {
            var names = new List<string>(6);
            var factors = plan.MapFeatures;
            if ((factors & SpreadTerrainFeature.River) != 0) names.Add("river");
            if ((factors & SpreadTerrainFeature.Wetland) != 0) names.Add("wetland");
            if ((factors & SpreadTerrainFeature.Woodland) != 0) names.Add("woodland");
            if ((factors & SpreadTerrainFeature.Fields) != 0) names.Add("fields");
            if ((factors & SpreadTerrainFeature.Road) != 0) names.Add("road");
            if ((factors & SpreadTerrainFeature.Crossing) != 0) names.Add("stone ford");
            if (names.Count > 0) lines.Add("Terrain: " + string.Join(", ", names));

            if (player?.SpatialZone != mapZone) return;
            int seen = player.GetIntProperty(MemoryKey(x, y));
            if (seen == 0) return;
            names.Clear();
            if ((seen & 1) != 0) names.Add("oven");
            if ((seen & 2) != 0) names.Add("well");
            if ((seen & 4) != 0) names.Add("stairs down");
            if (names.Count > 0) lines.Add("Seen here: " + string.Join(", ", names));
        }

        public static void Observe(Entity player, Zone zone, Cell cell)
        {
            if (player == null || zone == null || player.SpatialZone != zone || cell?.ParentZone != zone
                || !cell.IsVisible || !cell.Explored || !player.HasTag("Player")) return;
            int seen = 0;
            foreach (var entity in cell.Objects)
            {
                int landmark = entity.HasPart<OvenSitePart>() ? 1 : entity.HasPart<WellPart>() ? 2
                    : entity.HasPart<StairsDownPart>() ? 4 : 0;
                if (landmark != 0 && WorldResourceActions.DisclosedGroundOccupant(entity, zone, cell)) seen |= landmark;
            }
            if (seen == 0) return;
            var (x, y, depth) = WorldMap.FromZoneID(zone.ZoneID);
            if (depth != 0 || WorldLocationContext.For(zone)?.WorldMap?.SpreadGeography?.At(x, y) == null) return;
            string key = MemoryKey(x, y);
            int previous = player.GetIntProperty(key);
            if ((seen | previous) != previous) player.SetIntProperty(key, seen | previous);
        }

        private static string MemoryKey(int x, int y) => "SpreadMap.Seen." + x + "." + y;
    }
}
