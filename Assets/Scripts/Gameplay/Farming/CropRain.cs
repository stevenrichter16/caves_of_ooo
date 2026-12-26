using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>One natural dose per prepared bed during an active regional rain window.</summary>
    internal static class CropRain
    {
        private const int MoistureTopUp = 10;

        internal static void Water(CropPart crop, Zone zone, int tick, int window)
        {
            if (WorldClock.CurrentTick != tick || WorldLocationContext.For(zone)?.ActiveZone != zone
                || crop.GrowthStage >= 2 || crop.MoistureTicks >= MoistureTopUp
                || !CropTime.IsCurrentOwner(crop, zone) || crop.LastGrowthWorldTick != tick) return;
            var owner = crop.ParentEntity;
            var cell = zone.GetEntityCell(owner);
            if (cell.IsInterior || ShadePart.CanopyFromAbove(zone, cell)) return;
            var bed = CultivatedSoilPart.ExactBed(zone, cell);
            if (bed == null || bed.LastNaturalRainWindow < -1 || bed.LastNaturalRainWindow >= window) return;
            foreach (var other in cell.Objects)
                if (other != owner && other.HasPart<CropPart>()) return;

            bed.LastNaturalRainWindow = window;
            crop.LastNaturalRainWorldTick = tick;
            crop.ApplyWater(MoistureTopUp);
            if (Diag.IsRecordEnabled("crop", "NaturalRainWatered"))
                Diag.Record("crop", "NaturalRainWatered", target: owner,
                    payload: new { bed = bed.ParentEntity.ID, window, tick, moisture = crop.MoistureTicks });
        }

        internal static string Examine(CropPart crop, Zone zone, Cell cell, int moisture)
        {
            int tick = WorldClock.CurrentTick;
            var weather = RegionalWeather.Current(zone, tick, RegionalWeather.PolicyVersion);
            if (!weather.Valid || !weather.Raining) return "";
            if (CultivatedSoilPart.ExactBed(zone, cell) is not { } bed)
            {
                // A missing bed may also mean flooding or damaged soil.
                // Describe runoff only where the player can see bare grass.
                if (cell.IsInterior || ShadePart.CanopyFromAbove(zone, cell) || cell.HasObjectWithPart<CultivatedSoilPart>()
                    || cell.HasObjectWithPart<LiquidPoolPart>() || BarrenGroundRules.IsBarren(cell)) return "";
                foreach (var ground in cell.Objects)
                    if (ground.BlueprintName == "Grass" && ground.HasTag("Plantable")
                        && WorldResourceActions.DisclosedGroundOccupant(ground, zone, cell))
                        return " Ordinary rain runs off this untilled ground.";
                return "";
            }
            if (cell.IsInterior) return " The roof keeps rain off this bed.";
            if (ShadePart.CanopyFromAbove(zone, cell)) return " Cover overhead keeps rain off this bed.";

            // A bed can spend its rain on an earlier crop. A crop's receipt
            // from an earlier shower says nothing about the current one.
            if (bed.LastNaturalRainWindow == weather.Window)
            {
                int received = crop.LastNaturalRainWorldTick;
                if (moisture > 0 && received >= 0 && received <= tick
                    && received / RegionalWeather.WindowTicks == weather.Window)
                    return " Rain reached this crop.";
                return " This bed has caught all the rain it can for now.";
            }
            if (bed.LastNaturalRainWindow < -1 || bed.LastNaturalRainWindow > weather.Window) return "";
            return " This bed is open to the shower.";
        }

        internal static bool Retain(OverworldZoneManager manager, string zoneId)
        {
            if (!manager.CachedZones.TryGetValue(zoneId, out var zone)) return false;
            foreach (var terrain in zone.GetReadOnlyEntitiesWithPart<CultivatedSoilPart>())
            {
                var bed = terrain.GetPart<CultivatedSoilPart>();
                // Temporary flooding or a barren state must not erase a
                // previous draw by causing this physical bed to regenerate.
                if (bed is { LastNaturalRainWindow: >= 0 } && bed.ParentEntity == terrain
                    && WorldResourceActions.Ground(terrain, zone))
                    return true;
            }
            return false;
        }
    }
}
