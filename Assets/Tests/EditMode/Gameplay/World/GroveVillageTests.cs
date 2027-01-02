using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class GroveVillageTests
    {
        [TestCase(65)][TestCase(777)][TestCase(4)][TestCase(42)]
        [TestCase(7)][TestCase(-123)][TestCase(41)][TestCase(456)]
        public void EachSettlementInOrderOnlyReplacesItsOwnCropSlot(int seed)
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            var map = world.WorldMap;
            var places = GroveVillage.InOrder.Select(v=>map.GetPOI(v.X,v.Y)).ToArray();
            foreach (var site in GroveVillage.InOrder) map.SetPOI(site.X,site.Y,null);
            for (int i=0;i<places.Length;i++)
            {
                var site = GroveVillage.InOrder[i];
                var before = BiomeCropPlan.SurfaceSites(world);
                map.SetPOI(site.X,site.Y,places[i]);
                var after = BiomeCropPlan.SurfaceSites(world);
                Assert.True(site.Present(map));
                Assert.False(after.Any(s=>s.ZoneID==site.Id));
                Assert.AreEqual(before.Count,after.Count);
                foreach (var stayed in before.Where(s=>s.ZoneID!=site.Id))
                    Assert.True(after.Any(s=>s.Key==stayed.Key),stayed.Key);
            }
        }
    }
}
