namespace CavesOfOoo.Core
{
    internal static class BeatingWildGround
    {
        internal static bool Wild(OverworldZoneManager world,Zone zone)
        {
            if(!BeatingCompositionPlan.IsWildernessZone(zone?.ZoneID) || world?.WorldMap==null
                || !world.CachedZones.TryGetValue(zone.ZoneID,out var current) || current!=zone)return false;
            var p=WorldMap.FromZoneID(zone.ZoneID);
            return world.WorldMap.GetBiome(p.x,p.y)==BiomeType.Beating && world.WorldMap.GetPOI(p.x,p.y)==null
                && !LairStacks.HasSavedColumn(world,zone.ZoneID);
        }

        // Check both seasonal uses of the same sand in one eviction pass.
        // A removed source no longer belongs to the zone's Part index.
        internal static bool Retain(OverworldZoneManager world,string id)
        {
            if(!BeatingCompositionPlan.IsWildernessZone(id) || !world.CachedZones.TryGetValue(id,out var zone))return false;
            // Keep old unmarked floors and depleted pools alike. Reloading
            // a visited hollow must never refill it or add an oasis.
            if(BeatingOasis.Site(id)!=0 && Wild(world,zone))return true;
            foreach(var patch in zone.GetReadOnlyEntitiesWithPart<SandPrintPart>())
                if(patch.GetPart<SandPrintPart>().At(zone,WorldClock.CurrentTick)!=SandPrintPart.Depth.None)return true;
            foreach(var item in zone.GetReadOnlyEntities())
            {
                if(item.BlueprintName!="Sand")continue;
                if(RainShootPart.ChangedRoot(zone,item) || ScouredCampPart.ChangedDrift(zone,item))return true;
            }
            foreach(var jar in zone.GetReadOnlyEntitiesWithPart<ScouredCampPart>())
            {
                var cell=zone.GetEntityCell(jar);
                if(!jar.GetPart<ScouredCampPart>().AtHome(zone,cell) || !ScouredCampPart.OriginalSand(cell))return true;
            }
            return false;
        }

        internal static Entity Bed(Cell at)
        {
            if(at==null || at.IsInterior)return null;
            Entity floor=null;
            foreach(var e in at.Objects)
            {
                if(e.HasPart<CultivatedSoilPart>() || e.HasPart<CropPart>() || e.HasPart<LiquidPoolPart>())return null;
                if(e.BlueprintName!="Sand")continue;
                if(floor!=null || SecondExplorationActions.Special(e)
                    || e.GetIntProperty(BeatingPassageBuilder.Surface)==(int)BeatingSurface.Track)return null;
                floor=e;
            }
            return floor;
        }
    }
}
