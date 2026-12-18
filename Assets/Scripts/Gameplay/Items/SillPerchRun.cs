using System;

namespace CavesOfOoo.Core
{
    // The spawning gravel lies along the north bank of Sill's river. The
    // existing clay pocket fixes the identity of this one connected reach.
    // Water level and season affect access, never the owner of the fish.
    internal static class SillPerchRun
    {
        const int Radius = 6;
        const int Span = RegionalWeather.WindowsPerSeason * RegionalWeather.WindowTicks;
        const int Year = RegionalWeather.CycleWindows * RegionalWeather.WindowTicks;

        internal static bool Open(int tick) => tick >= 0 && tick % Year < Span;
        internal static int Remaining(int tick) => Open(tick) ? Span - tick % Year : 0;

        // A trap left behind can cross arbitrarily many seasons. Count only
        // the part of each year spent in Flourishing, with no catch-up loop.
        static int FishingTime(int tick) => tick / Year * Span + Math.Min(tick % Year, Span);
        internal static int Elapsed(int from, int now) => FishingTime(now) - FishingTime(from);

        internal static bool Member(Zone zone, int x, int y, Entity water)
        {
            if (y != RiverClayShelfPart.BankY || zone.ZoneID != WorldMap.StartingZoneID
                || !water.HasTag("FlowsEast") || !water.HasTag("Water") || !water.HasTag("Terrain")
                || water.GetPart<PhysicsPart>() is not { Takeable:false, Solid:false }) return false;
            var world = WorldLocationContext.For(zone);
            if (world == null || Math.Abs(x - RiverClayShelfPart.BankX(world.WorldSeed)) > Radius
                || !world.CachedZones.TryGetValue(zone.ZoneID, out var live) || live != zone
                || !SillCourtComposition.MatchesSite(world, zone.ZoneID)) return false;
            var pockets = zone.GetReadOnlyEntitiesWithPart<RiverClayShelfPart>();
            return pockets.Count == 1 && zone.GetEntityCell(pockets[0]) == zone.GetCell(RiverClayShelfPart.BankX(world.WorldSeed), y)
                && pockets[0].HasTag("FlowsEast") && pockets[0].BlueprintName == "WaterPuddle";
        }

        internal static bool Owns(Entity holder) => holder?.SpatialZone?.ZoneID == WorldMap.StartingZoneID
            && holder.HasPart<RiverClayShelfPart>();

        internal static bool PermitsTrap(Cell cell, Entity fixture)
        {
            // A narrow shore concession. All the usual placement, access,
            // capacity, ownership and occupancy tests still apply.
            if (cell is not { Y:RiverClayShelfPart.BankY-1, IsInterior:false }
                || cell.ParentZone?.ZoneID != WorldMap.StartingZoneID || !RouteWorkMenu.Visible(cell)
                || fixture?.GetPart<PackableFixturePart>()?.Kind is not (CampKinds.FishTrap or CampKinds.WovenFishTrap)
                || !fixture.HasPart<FishTrapPart>()) return false;
            var zone = cell.ParentZone;
            var source = zone.GetCell(cell.X, cell.Y+1);
            return RouteWorkMenu.Visible(source) && FishPond.PoolAt(zone,source.X,source.Y) is { } water
                && Member(zone,source.X,source.Y,water);
        }
    }
}
