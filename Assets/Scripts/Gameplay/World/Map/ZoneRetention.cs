namespace CavesOfOoo.Core
{
    /// <summary>Consult saved, physical owners at the point of eviction.
    /// No second registry has to survive a save, unload or relocation.</summary>
    public static class ZoneRetention
    {
        public static bool Retains(Zone zone)
        {
            if (zone == null) return false;
            if (CargoCustody.Retains(zone)) return true;
            // A patch expiring elsewhere in Gantry mustn't regenerate the
            // public plot, restore its grain or erase a later planting.
            if (zone.ZoneID == GantryCompositionPlan.ZoneID
                && zone.GetReadOnlyEntitiesWithPart<CultivatedSoilPart>().Count != 0) return true;
            // Older saves can have a named household outside today's assigned towns.
            if (zone.GetReadOnlyEntitiesWithPart<HouseDramaPart>().Count != 0) return true;
            foreach (var worker in zone.GetReadOnlyEntitiesWithPart<WorkerCalendarPart>())
                if (worker.GetPart<WorkerCalendarPart>().Occupied) return true;
            return zone.GetReadOnlyEntitiesWithPart<JourneyPart>().Count != 0;
        }
    }
}
