using NUnit.Framework;
using CavesOfOoo.Core;

namespace CavesOfOoo.Tests
{
    // The world-log cue that names a recognizable place a traveler steps out of,
    // so an accidental edgeless-zone crossing is legible instead of silent. Names
    // come from authored identity: a Village on the world map, or the starting glade.
    public class ZoneDepartureTests
    {
        static WorldMap MapWithVillage(int x, int y, string name)
        {
            var map = new WorldMap(144);
            map.SetPOI(x, y, new PointOfInterest(POIType.Village, name));
            return map;
        }

        static Zone ZoneAt(int x, int y, int z = 0) => new Zone("Overworld." + x + "." + y + "." + z);

        [Test]
        public void LeaveMessage_NamesTheVillageYouStepOutOf()
        {
            var map = MapWithVillage(3, 6, "Morrowfast");
            Assert.AreEqual("You leave Morrowfast.", ZoneDeparture.LeaveMessage(map, ZoneAt(3, 6)));
        }

        // Counter-check: stepping out of open country (no POI here) is silent.
        [Test]
        public void LeaveMessage_SilentInOpenCountry()
        {
            var map = MapWithVillage(3, 6, "Morrowfast");
            Assert.IsNull(ZoneDeparture.LeaveMessage(map, ZoneAt(4, 6)));
        }

        // Counter-check: a lair or camp is not a settlement you "leave" with this cue.
        [Test]
        public void LeaveMessage_SilentForNonVillagePOI()
        {
            var map = new WorldMap(144);
            map.SetPOI(5, 5, new PointOfInterest(POIType.Lair, "a prowler's den", "DesertProwler"));
            Assert.IsNull(ZoneDeparture.LeaveMessage(map, ZoneAt(5, 5)));
        }

        // A village's sub-levels (z != 0) are not its surface; no departure cue.
        [Test]
        public void LeaveMessage_SilentBelowTheSurface()
        {
            var map = MapWithVillage(3, 6, "Morrowfast");
            Assert.IsNull(ZoneDeparture.LeaveMessage(map, ZoneAt(3, 6, 1)));
        }

        [Test]
        public void LeaveMessage_SilentWithNoMapOrZone()
        {
            Assert.IsNull(ZoneDeparture.LeaveMessage(null, ZoneAt(3, 6)));
            Assert.IsNull(ZoneDeparture.LeaveMessage(MapWithVillage(3, 6, "Morrowfast"), null));
        }

        // A non-overworld zone id resolves to no cell, so no cue (no crash).
        [Test]
        public void LeaveMessage_SilentForNonOverworldZone()
        {
            var map = MapWithVillage(3, 6, "Morrowfast");
            Assert.IsNull(ZoneDeparture.LeaveMessage(map, new Zone("fifty-world-tests")));
        }

        [Test]
        public void LeaveMessage_SilentWhenVillageHasNoName()
        {
            var map = MapWithVillage(3, 6, "");
            Assert.IsNull(ZoneDeparture.LeaveMessage(map, ZoneAt(3, 6)));
        }

        // The starting glade has no map POI by design; its identity is its own.
        [Test]
        public void LeaveMessage_NamesTheStartingGlade()
        {
            var map = new WorldMap(144);
            map.Tiles[11, 10] = BiomeType.Spread;
            map.SetPOI(11, 10, null);
            var glade = new Zone(ReferenceGladePlan.ZoneID);
            Assert.AreEqual("Gleaners' Well", ReferenceGladePlan.PlaceName);
            Assert.AreEqual("You leave Gleaners' Well.", ZoneDeparture.LeaveMessage(map, glade));
        }

        // Counter-check: the glade's name belongs to the glade, not its neighbours
        // or its cellar.
        [Test]
        public void LeaveMessage_GladeNameDoesNotLeakToNeighboursOrBelow()
        {
            var map = new WorldMap(144);
            map.Tiles[11, 10] = BiomeType.Spread;
            map.SetPOI(11, 10, null);
            map.SetPOI(11, 11, null);
            map.SetPOI(12, 10, null);
            Assert.IsNull(ZoneDeparture.LeaveMessage(map, ZoneAt(11, 11)));
            Assert.IsNull(ZoneDeparture.LeaveMessage(map, ZoneAt(12, 10)));
            Assert.IsNull(ZoneDeparture.LeaveMessage(map, ZoneAt(11, 10, 1)));
        }

        // Adversarial: any other site at the glade's address (a lair) is not the glade.
        [Test]
        public void LeaveMessage_OtherSiteAtTheGladeAddressIsSilent()
        {
            var map = new WorldMap(144);
            map.Tiles[11, 10] = BiomeType.Spread;
            map.SetPOI(11, 10, new PointOfInterest(POIType.Lair, "a den", "DesertProwler"));
            Assert.IsNull(ZoneDeparture.LeaveMessage(map, new Zone(ReferenceGladePlan.ZoneID)));
        }

        // Adversarial: a world whose (11,10) holds a village is that village, never
        // the glade (the glade only exists on a POI-less cell).
        [Test]
        public void LeaveMessage_VillageAtTheGladeAddressKeepsItsOwnName()
        {
            var map = MapWithVillage(11, 10, "Elsewhere");
            Assert.AreEqual("You leave Elsewhere.", ZoneDeparture.LeaveMessage(map, new Zone(ReferenceGladePlan.ZoneID)));
        }
    }
}
