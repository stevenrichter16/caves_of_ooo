using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using Paint = CavesOfOoo.Tests.FlatPixelBeatingWallShadowTests.Paint;

namespace CavesOfOoo.Tests
{
    public sealed class TownRecallTests
    {
        [TestCase("Overworld.10.10.0")]
        [TestCase("Overworld.7.8.0")]
        [TestCase("Overworld.13.7.0")]
        [TestCase("Overworld.6.6.0")]
        [TestCase("Overworld.5.9.0")]
        [TestCase("Overworld.12.12.0")]
        [TestCase("Overworld.14.9.0")]
        [TestCase("Overworld.10.14.0")]
        [TestCase("Overworld.8.16.0")]
        [TestCase("Overworld.5.17.0")]
        [TestCase("Overworld.15.15.0")]
        [TestCase("Overworld.15.6.0")]
        [TestCase("Overworld.17.5.0")]
        [TestCase("Overworld.16.11.0")]
        public void SavedTerrainKeepsEveryObservedMaterialAndRejectsUnseenAndInvalidCells(string address)
        {
            using var scope=new DensityLootTestScope();
            var map=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var zone=map.GetZone(address);
            map.SetActiveZone(zone);
            foreach(var c in zone.Cells)c.Explored=c.IsVisible=true;
            using var catalog=new FlatPixelGreyboxCatalog();
            using(var draw=new Paint(catalog,zone))draw.Step();

            var memory=zone.LastSeenTerrain;
            Assert.NotNull(memory,address);
            var expected=memory.ToArray();
            Assert.Greater(expected.Distinct().Count(),2,address);
            zone.GetCell(1,0).Explored=false;
            memory[2]=(SeenTerrain)255;
            var snapshot=PeatWorksMap.BindForSave(map,null);
            Assert.NotNull(snapshot);
            zone.GetCell(1,0).Explored=true;
            zone.GetCell(3,0).Explored=false;
            expected[1]=expected[2]=expected[3]=SeenTerrain.Unknown;
            zone.LastSeenTerrain=null;
            PeatWorksMap.Restore(map,snapshot);
            Assert.NotNull(zone.LastSeenTerrain);
            CollectionAssert.AreEqual(expected,zone.LastSeenTerrain,address);
        }
    }
}
