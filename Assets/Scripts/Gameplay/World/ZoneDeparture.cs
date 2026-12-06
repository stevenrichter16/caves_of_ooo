namespace CavesOfOoo.Core
{
    /// <summary>
    /// Readability for edgeless zone travel. Zones have no border walls, so a
    /// single step can carry a traveler out of a named settlement into the open
    /// country with no cue — which disorients players (the place they were in
    /// scrolls off-screen) and lets them cross a town boundary by accident. This
    /// names the departure in the world log so that step is legible and
    /// recoverable. Wild-to-wild travel still produces no message.
    /// </summary>
    public static class ZoneDeparture
    {
        /// <summary>
        /// "You leave &lt;name&gt;." when <paramref name="zoneId"/> is the surface
        /// zone of a named village on <paramref name="map"/>; otherwise null. The
        /// name comes from the authored world map (a Village point of interest),
        /// so it is available the moment a traveler is standing in a settlement,
        /// before any runtime settlement state exists, and nothing is created as a
        /// side effect. Sub-levels (z != 0) and open country produce no message.
        /// </summary>
        public static string LeaveMessage(WorldMap map, string zoneId)
        {
            if (map == null) return null;
            var (x, y, z) = WorldMap.FromZoneID(zoneId);
            if (z != 0) return null;
            PointOfInterest poi = map.GetPOI(x, y);
            if (poi == null || poi.Type != POIType.Village || string.IsNullOrEmpty(poi.Name))
                return null;
            return "You leave " + poi.Name + ".";
        }
    }
}
