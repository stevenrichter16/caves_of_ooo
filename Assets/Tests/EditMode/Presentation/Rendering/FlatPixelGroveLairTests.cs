using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class FlatPixelGroveLairTests
    {
        [TestCase(1)]
        [TestCase(7)]
        public void NaturalEntranceKeepsSurfaceArtworkButNotOnAReplacement(int x)
        {
            using (var scope = new DensityLootTestScope())
            {
                var m = OverworldZoneManager.CreateDetached(scope.Factory, 65, true);
                var id = WorldMap.ToZoneID(x, 0);
                var at = m.WorldMap.GetPOI(x, 0);
                Assert.AreEqual(POIType.Lair, at?.Type);
                var surface = m.GetZone(id);
                Assert.False(LairStacks.Inspect(m, id).Legacy);
                Assert.True(FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(surface));
                Assert.AreEqual(1, m.CachedZoneCount);
                m.WorldMap.SetPOI(x, 0, null);
                Assert.False(FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(surface));
                m.WorldMap.SetPOI(x, 0, at);
                Assert.True(FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(surface));
                Assert.False(FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(m.GetZone(WorldMap.ToZoneID(x, 0, 1))));
                var replacement = new Zone(id);
                m.SetActiveZone(replacement);
                Assert.False(FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(replacement));
                Assert.False(FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(surface));
            }
        }

        [Test]
        public void AMapLabelAloneCannotRepaintAnUnknownEntrance()
        {
            using (var scope = new DensityLootTestScope())
            {
                var m = OverworldZoneManager.CreateDetached(scope.Factory, 65, true);
                var z = new Zone(WorldMap.ToZoneID(1, 0));
                m.SetActiveZone(z);
                Assert.False(FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(z));
                m.GetZone(z.ZoneID);
                Assert.True(LairStacks.Inspect(m, z.ZoneID).Legacy);
                Assert.False(FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(z));
            }
        }
    }
}
