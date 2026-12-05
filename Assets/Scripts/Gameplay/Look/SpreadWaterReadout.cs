namespace CavesOfOoo.Core
{
    /// <summary>Read the visible water at a particular spot in the pilot countryside.</summary>
    internal static class SpreadWaterReadout
    {
        internal const string RiverName = "river water";

        private static SpreadRegionCell Wilderness(Zone zone, Cell cell)
        {
            if (!CellStatusReadout.IsDisclosedCell(zone, cell)) return null;
            var manager = WorldLocationContext.For(zone);
            var map = manager?.WorldMap;
            if (map?.SpreadGeography == null) return null;
            var (x, y, z) = WorldMap.FromZoneID(zone.ZoneID);
            // Towns, ponds in authored sites and underground water have their own descriptions.
            return z == 0 && map.InBounds(x, y) && map.GetPOI(x, y) == null
                && SpreadMapReadout.CachedSurface(manager, x, y) == zone
                ? map.SpreadGeography.At(x, y) : null;
        }

        internal static Entity RiverWater(Zone zone, Cell cell)
        {
            if (!cell.HasObjectWithPart<LiquidPoolPart>()) return null;
            var region = Wilderness(zone, cell);
            if (region == null) return null;
            var water = ChannelPool(region, zone, cell);
            if (water == null) return null;
            // A lone surviving pool, or a channel beyond sight, cannot establish a stream.
            return ChannelPool(region, zone, zone.GetCell(cell.X - 1, cell.Y)) != null
                || ChannelPool(region, zone, zone.GetCell(cell.X + 1, cell.Y)) != null
                || ChannelPool(region, zone, zone.GetCell(cell.X, cell.Y - 1)) != null
                || ChannelPool(region, zone, zone.GetCell(cell.X, cell.Y + 1)) != null ? water : null;
        }

        private static Entity ChannelPool(SpreadRegionCell region, Zone zone, Cell cell)
        {
            if (cell?.IsVisible != true || !cell.Explored || cell.IsInterior
                || zone.TileState.Get(cell.X, cell.Y)?.Coatings.Exists(layer => layer.Id == "water"
                    && layer.Turns == ZoneTileState.Permanent && string.IsNullOrEmpty(layer.ProjectionOwnerId)) != true
                || (region.TileAt(cell.X, cell.Y) & (SpreadTerrainFeature.River | SpreadTerrainFeature.Road)) != SpreadTerrainFeature.River)
                return null;
            Entity water = null;
            foreach (var owner in cell.Occupants)
            {
                var pool = owner.GetPart<LiquidPoolPart>();
                if (pool == null) continue;
                if (water != null || owner.BlueprintName != "WaterPuddle" || pool.ParentEntity != owner
                    || pool.LiquidId != "water" || pool.Volume <= 0 || owner.HasTag(FishPond.FishTag)
                    || owner.GetPart<RenderPart>()?.DisplayName != "puddle of water"
                    || !WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)
                    || !LiquidSourcePhase.CanDrawWater(zone, owner) || !LiquidSourceSafety.IsUnmixedPool(zone, owner)) return null;
                water = owner;
            }
            return water;
        }

        internal static bool IsWaterloggedGround(Zone zone, Cell cell, ZoneTileState.Layer layer)
        {
            if (layer.Id != "water" || layer.Turns != ZoneTileState.Permanent || !string.IsNullOrEmpty(layer.ProjectionOwnerId)
                || cell.IsInterior || cell.HasObjectWithPart<LiquidPoolPart>() || zone.TileState.HasCoating(cell.X, cell.Y, "ice")) return false;
            var region = Wilderness(zone, cell);
            if (region == null || (region.TileAt(cell.X, cell.Y) & SpreadTerrainFeature.Wetland) == 0) return false;
            foreach (var floor in cell.Objects)
                if (floor.BlueprintName == "Grass" && WorldResourceActions.DisclosedGroundOccupant(floor, zone, cell)) return true;
            return false;
        }
    }
}
