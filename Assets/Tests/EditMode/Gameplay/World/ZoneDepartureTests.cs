using NUnit.Framework;
using CavesOfOoo.Core;

namespace CavesOfOoo.Tests
{
    // The world-log cue that names a settlement a traveler steps out of, so an
    // accidental edgeless-zone crossing is legible instead of silent. The name
    // comes from the authored map, so it works the moment you stand in a village.
    public class ZoneDepartureTests
    {
        static WorldMap MapWithVillage(int x, int y, string name)
        {
            var map = new WorldMap(144);
            map.SetPOI(x, y, new PointOfInterest(POIType.Village, name));
            return map;
        }

        static string ZoneId(int x, int y, int z = 0) => "Overworld." + x + "." + y + "." + z;

        [Test]
        public void LeaveMessage_NamesTheVillageYouStepOutOf()
        {
            var map = MapWithVillage(3, 6, "Gleaners' Well");
            Assert.AreEqual("You leave Gleaners' Well.", ZoneDeparture.LeaveMessage(map, ZoneId(3, 6)));
        }

        // Counter-check: stepping out of open country (no POI here) is silent.
        [Test]
        public void LeaveMessage_SilentInOpenCountry()
        {
            var map = MapWithVillage(3, 6, "Gleaners' Well");
            Assert.IsNull(ZoneDeparture.LeaveMessage(map, ZoneId(4, 6)));
        }

        // Counter-check: a non-village POI (a lair, a merchant camp) is not a
        // settlement you "leave" with this cue.
        [Test]
        public void LeaveMessage_SilentForNonVillagePOI()
        {
            var map = new WorldMap(144);
            map.SetPOI(5, 5, new PointOfInterest(POIType.Lair, "a prowler's den", "DesertProwler"));
            Assert.IsNull(ZoneDeparture.LeaveMessage(map, ZoneId(5, 5)));
        }

        // A village's sub-levels (z != 0) are not its surface; no departure cue.
        [Test]
        public void LeaveMessage_SilentBelowTheSurface()
        {
            var map = MapWithVillage(3, 6, "Gleaners' Well");
            Assert.IsNull(ZoneDeparture.LeaveMessage(map, ZoneId(3, 6, 1)));
        }

        [Test]
        public void LeaveMessage_SilentWithNoMap()
        {
            Assert.IsNull(ZoneDeparture.LeaveMessage(null, ZoneId(3, 6)));
        }

        // A non-overworld zone id resolves to no cell, so no cue (no crash).
        [Test]
        public void LeaveMessage_SilentForNonOverworldZone()
        {
            var map = MapWithVillage(3, 6, "Gleaners' Well");
            Assert.IsNull(ZoneDeparture.LeaveMessage(map, "fifty-world-tests"));
        }

        [Test]
        public void LeaveMessage_SilentWhenVillageHasNoName()
        {
            var map = MapWithVillage(3, 6, "");
            Assert.IsNull(ZoneDeparture.LeaveMessage(map, ZoneId(3, 6)));
        }
    }
}
