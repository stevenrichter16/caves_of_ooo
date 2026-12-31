using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [TestCase(777,3)]
        [TestCase(314,11)]
        public void MerchantStopKeepsItsOwnPopulationAndBorrowsOnlyTheDisclosedGround(int seed,int x)
        {
            manager=OverworldZoneManager.CreateDetached(content.Factory,seed,true);
            string id=WorldMap.ToZoneID(x,16);
            zone=manager.GetZone(id);
            manager.SetActiveZone(zone);
            var poi=manager.WorldMap.GetPOI(x,16);
            Assert.AreEqual(POIType.MerchantCamp,poi?.Type);
            Assert.False(Supported(zone));
            Assert.True(BeatingRelief.Supports(zone));
            Assert.False(BeatingRelief.Supports(new Zone(id)));
            Reveal(zone);
            var merchant=zone.GetReadOnlyEntities().First(e=>e.BlueprintName=="Merchant");
            var stall=zone.GetEntityCell(merchant);
            int before=zone.EntityVersion;
            var sand=zone.Cells.Cast<Cell>().First(c=>c.GetTopVisibleObject()?.BlueprintName=="Sand");
            using(var paint=new Paint(world,zone))
            {
                paint.Step();
                Flats(paint.GroundAt(sand.X,sand.Y),0,264);
                Assert.IsNull(paint.At(sand.X,sand.Y));
                Assert.AreSame(stall,zone.GetEntityCell(merchant));
            }
            Assert.AreEqual(before,zone.EntityVersion);
            manager.WorldMap.Tiles[x,16]=BiomeType.Sodden;
            Assert.False(BeatingRelief.Supports(zone));
        }

        [Test]
        public void BeatingLairBorrowsOnlyDisclosedEntranceMaterials()
        {
            const string id="Overworld.15.19.0";
            zone=manager.GetZone(id);
            manager.SetActiveZone(zone);
            Reveal(zone);
            var map=manager.WorldMap;
            var label=map.GetPOI(15,19);
            Assert.AreEqual(POIType.Lair,label?.Type);
            Assert.True(BeatingRelief.Supports(zone));
            Assert.False(Supported(zone),"A lair must stay outside wilderness composition.");
            Assert.False(BeatingRelief.Supports(new Zone(id)));
            int version=zone.EntityVersion, count=manager.CachedZoneCount;
            int generated=LairStacks.Inspect(manager,id).GeneratedMask;
            string terrain=zone.TileState.ToSaveString();
            Cell Find(string type) => zone.GetReadOnlyEntities()
                .Where(e=>e.BlueprintName==type).Select(e=>zone.GetEntityCell(e))
                .First(c=>c.GetTopVisibleObject()?.BlueprintName==type);
            var wall=Find("SandstoneWall");
            var floor=Find("Sand");
            var down=Find("StairsDown");
            using(var paint=new Paint(world,zone))
            {
                paint.Step();
                Flats(paint.At(wall.X,wall.Y),456,64);
                Flats(paint.GroundAt(floor.X,floor.Y),0,264);
                Assert.IsNull(paint.At(floor.X,floor.Y));
                Assert.AreEqual("The Beating",paint.At(down.X,down.Y).sprite.texture.name);
                var old=paint.At(wall.X,wall.Y);
                wall.IsVisible=wall.Explored=false;
                paint.Dirty(wall.X,wall.Y);
                paint.Step();
                Assert.AreNotSame(old,paint.At(wall.X,wall.Y));
            }
            Assert.AreEqual(version,zone.EntityVersion);
            Assert.AreEqual(terrain,zone.TileState.ToSaveString());
            Assert.AreEqual(count,manager.CachedZoneCount);
            Assert.AreEqual(generated,LairStacks.Inspect(manager,id).GeneratedMask);
            map.SetPOI(15,19,null);
            Assert.False(BeatingRelief.Supports(zone));
            map.SetPOI(15,19,label);
            map.Tiles[15,19]=BiomeType.Sodden;
            Assert.False(BeatingRelief.Supports(zone));
            map.Tiles[15,19]=BiomeType.Beating;
            Assert.True(BeatingRelief.Supports(zone));
            Assert.False(BeatingRelief.Supports(manager.GetZone("Overworld.15.19.1")));
        }

        [Test]
        public void BeatingLairRejectsLabelsAndLegacyGraphs()
        {
            var label=new PointOfInterest(POIType.Lair,"saved claim",null,1,"DesertProwler");
            manager.WorldMap.SetPOI(16,13,label);
            Assert.False(BeatingRelief.Supports(zone));
            Assert.False(HasLedger(manager));
            manager=OverworldZoneManager.CreateDetached(content.Factory,65,true);
            manager.WorldMap.SetPOI(16,13,label);
            LairStacks.Restore(manager,null);
            zone=manager.GetZone(Home);
            manager.SetActiveZone(zone);
            Assert.True(LairStacks.Inspect(manager,Home).Legacy);
            Assert.False(BeatingRelief.Supports(zone));
        }
    }
}
