namespace CavesOfOoo.Core
{
    /// <summary>
    /// Readability for edgeless zone travel. Zones have no border walls, so a
    /// single step can carry a traveler out of a recognizable place into the open
    /// country with no cue — which disorients players (the place they were in
    /// scrolls off-screen) and lets them cross a boundary by accident. This names
    /// the departure in the world log so that step is legible and recoverable.
    /// Wild-to-wild travel still produces no message, and nothing is ever blocked.
    /// </summary>
    public static class ZoneDeparture
    {
        /// <summary>
        /// The authored name of the recognizable place whose surface is
        /// <paramref name="zone"/>, or null for open country. A place is a named
        /// Village on the world map, or the starting glade — which has no map site
        /// by design and carries its own name. Read-only: nothing is created, and
        /// sub-levels (z != 0) are not the place's surface.
        /// </summary>
        public static string PlaceName(WorldMap map, Zone zone)
        {
            if (map == null || zone == null) return null;
            var (x, y, z) = WorldMap.FromZoneID(zone.ZoneID);
            if (z != 0) return null;
            PointOfInterest poi = map.GetPOI(x, y);
            if (poi != null)
                return poi.Type == POIType.Village && !string.IsNullOrEmpty(poi.Name) ? poi.Name : null;
            // The glade exists only on its own site-less Spread cell, under its own authority.
            return ReferenceGladePlan.IsActive(zone) && map.GetBiome(x, y) == BiomeType.Spread
                ? ReferenceGladePlan.PlaceName : null;
        }

        /// <summary>"You leave &lt;name&gt;." for a recognizable place, else null.</summary>
        public static string LeaveMessage(WorldMap map, Zone zone)
        {
            string name = PlaceName(map, zone);
            return name == null ? null : "You leave " + name + ".";
        }
    }
}
