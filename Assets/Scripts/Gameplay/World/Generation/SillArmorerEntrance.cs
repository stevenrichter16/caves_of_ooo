namespace CavesOfOoo.Core
{
    /// <summary>Recognize the old Bulwark pinned against an unbroken inn wall on Continue.
    /// Reuse one original stone from the north wall to close the dead east opening.</summary>
    internal static class SillArmorerEntrance
    {
        // The old stamp created physical owners in reading order. Stock was rolled
        // between K and m, so that is the only legitimate gap in its creation sequence.
        static readonly string[] OriginalShop = { "#####", "#K.m#", "#...+", "#####" };

        internal static void Restore(OverworldZoneManager manager, Zone zone)
        {
            if (!SillCourtComposition.MatchesSite(manager, zone.ZoneID)) return;
            foreach (var keeper in zone.GetReadOnlyEntitiesWithPart<TraderPart>())
            {
                if (keeper.BlueprintName != "Armorer"
                    || keeper.GetProperty(TraderRestockSystem.ShopStockTableProp) != "ArmorerStock") continue;
                var home = zone.GetEntityCell(keeper);
                if (home != null && TryRestore(zone, keeper, home.X - 1, home.Y - 1)) return;
            }
        }

        static bool TryRestore(Zone zone, Entity keeper, int ax, int ay)
        {
            if (!OriginalInnWall(zone, ax + 5, ay + 2, out long innId)) return false;
            long previous = 0;
            Entity northStone = null;
            for (int y = 0; y < OriginalShop.Length; y++)
            for (int x = 0; x < OriginalShop[y].Length; x++)
            {
                int wx = ax + x, wy = ay + y;
                char marker = OriginalShop[y][x];
                if (marker == '.' || marker == '+')
                {
                    if (!Bare(zone, wx, wy)) return false;
                    continue;
                }
                string blueprint = marker == '#' ? "StoneWall" : marker == 'K' ? "Armorer" : "MarketStall";
                var owner = SoleOwner(zone, wx, wy, blueprint);
                if (owner == null || !long.TryParse(owner.ID, out long id) || id <= innId
                    || previous != 0 && (marker == 'm' ? id <= previous : id != previous + 1)) return false;
                if (marker == '#' && !OriginalWall(owner) || marker == 'K' && owner != keeper) return false;
                if (x == 2 && y == 0) northStone = owner;
                previous = id;
            }

            int doorX = ax + 2;
            if (northStone == null || !Bare(zone, doorX, ay - 1)
                || !LandmarkBuilder.HasPublicApproach(zone, doorX, ay - 1, ax, ay, 5, 4)) return false;
            return zone.MoveEntity(northStone, ax + 4, ay + 2);
        }

        // All three approaches to the old gap, including the diagonals, must
        // still be the untouched side of the older house. A closed door, a
        // later wall, a partial demolition or a camp fitting never qualifies.
        static bool OriginalInnWall(Zone zone, int x, int y, out long lastId)
        {
            lastId = 0;
            for (int row = y - 1; row <= y + 1; row++)
            {
                var wall = SoleOwner(zone, x, row, "VineWall");
                if (wall == null || !OriginalWall(wall) || !long.TryParse(wall.ID, out long id)
                    || id <= 0 || lastId != 0 && id != lastId + 1) return false;
                lastId = id;
            }
            return true;
        }

        static bool OriginalWall(Entity wall)
        {
            var durability = wall.GetPart<DestructiblePart>();
            if (!wall.HasTag("Wall") || wall.GetPart<PhysicsPart>()?.Solid != true
                || durability == null || durability.Gone || durability.HP != durability.MaxHP
                || wall.Properties.Count != 0 || wall.IntProperties.Count != 0) return false;
            // Older saves have no stamp-owner field. Fail closed on modified
            // walls, including a lock, an item label, a fitting, or active effects.
            foreach (var part in wall.Parts)
                if (!(part is RenderPart || part is PhysicsPart || part is ExaminablePart
                    || part is DestructiblePart || part is MaterialPart || part is ThermalPart)) return false;
            var thermal = wall.GetPart<ThermalPart>();
            return thermal == null || thermal.Temperature == thermal.AmbientTemperature;
        }

        static Entity SoleOwner(Zone zone, int x, int y, string blueprint)
        {
            var cell = zone.GetCell(x, y);
            if (cell == null || zone.TileState.Has(x, y)) return null;
            Entity found = null;
            foreach (var owner in cell.Occupants)
            {
                if (DoorPart.IsBareGround(owner)) continue;
                if (found != null || owner.BlueprintName != blueprint || zone.GetEntityCell(owner) != cell) return null;
                found = owner;
            }
            return found;
        }

        static bool Bare(Zone zone, int x, int y)
        {
            var cell = zone.GetCell(x, y);
            if (cell == null || cell.IsInterior || cell.BlocksMovement() || zone.TileState.Has(x, y)) return false;
            foreach (var owner in cell.Occupants)
                if (!DoorPart.IsBareGround(owner)) return false;
            return true;
        }
    }
}
