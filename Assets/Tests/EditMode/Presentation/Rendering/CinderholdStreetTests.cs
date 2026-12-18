using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;
using Paint = CavesOfOoo.Tests.FlatPixelBeatingWallShadowTests.Paint;

namespace CavesOfOoo.Tests
{
    public sealed class CinderholdStreetTests
    {
        const string Town = CinderholdCompositionPlan.ZoneID;
        DensityLootTestScope content;
        OverworldZoneManager manager;
        Zone zone;
        FlatPixelGreyboxCatalog world;

        [SetUp] public void SetUp()
        {
            content = new DensityLootTestScope();
            manager = OverworldZoneManager.CreateDetached(content.Factory,65,true);
            zone = manager.GetZone(Town);
            manager.SetActiveZone(zone);
            foreach (var c in zone.Cells) c.IsVisible = c.Explored = true;
            world = new FlatPixelGreyboxCatalog();
        }

        [TearDown] public void Dispose() { world?.Dispose(); content?.Dispose(); }

        static bool LocalArt(Tile t) => t && t.sprite && t.sprite.texture.name == "Peat Works relief";

        [TestCase("MinePump")]
        [TestCase("CinderholdWorkshopPorter")]
        [TestCase("CinderholdFireMossPatch")]
        [TestCase("TinkersForge")]
        public void VisibleWorkshopObjectsYieldToActualContents(string name)
        {
            var owner = zone.GetAllEntities().Single(e => e.BlueprintName == name);
            var (x,y) = zone.GetEntityPosition(owner);
            using var paint = new Paint(world,zone);
            paint.Step();
            var frame = paint.At(x,y);
            Assert.True(LocalArt(frame), name);
            var appearance = owner.GetPart<RenderPart>();
            appearance.VisualID = "custom";
            paint.Dirty(x,y); paint.Step();
            Assert.AreNotSame(frame,paint.At(x,y));
            appearance.VisualID = null;
            paint.Dirty(x,y); paint.Step();
            Assert.AreSame(frame,paint.At(x,y));
            zone.GetCell(x,y).IsVisible = false;
            paint.Dirty(x,y); paint.Step();
            Assert.AreNotSame(frame,paint.At(x,y));
            zone.GetCell(x,y).IsVisible = true;
            Assert.True(zone.RemoveEntity(owner));
            paint.Dirty(x,y); paint.Step();
            Assert.AreNotSame(frame,paint.At(x,y));
            Assert.True(LocalArt(paint.GroundAt(x,y)), name+" floor restored");
        }

        [Test] public void OnlyTheCurrentNamedSiteHasTheseStreets()
        {
            bool HasYard()
            {
                using var paint = new Paint(world,zone);
                paint.Step();
                return LocalArt(paint.GroundAt(41,12));
            }
            Assert.True(HasYard());
            var location = manager.WorldMap.GetPOI(6,6);
            string name = location.Name;
            try
            {
                location.Name = "elsewhere";
                Assert.False(HasYard());
            }
            finally { location.Name=name; }
            manager.SetActiveZone(new Zone(Town));
            Assert.False(HasYard());
        }

        [Test] public void TheStreetAndShopFloorHaveDistinctMaterialsAndWallsJoin()
        {
            var room = CinderholdCompositionPlan.Create(Town,65).Rooms[1];
            int x=room.X+2, y=room.Y;
            using var paint = new Paint(world,zone);
            paint.Step();
            var street=paint.GroundAt(41,12);
            var workshop=paint.GroundAt(room.DoorX,room.DoorY-1);
            Assert.True(LocalArt(street) && LocalArt(workshop));
            Assert.AreNotSame(street,workshop);
            var full = paint.At(x,y);
            Assert.True(LocalArt(full));
            zone.GetCell(x+1,y).IsVisible=false;
            paint.Dirty(x+1,y); paint.Step();
            var end=paint.At(x,y);
            Assert.AreNotSame(full,end);
            zone.GetCell(x+1,y).IsVisible=true;
            paint.Dirty(x+1,y); paint.Step();
            Assert.AreSame(full,paint.At(x,y));
            Assert.True(zone.RemoveEntity(zone.GetCell(x+1,y).Objects.Single(e=>e.BlueprintName=="SandstoneWall")));
            paint.Dirty(x+1,y); paint.Step();
            Assert.AreSame(end,paint.At(x,y));
        }

        [Test]
        public void PumpTracksOnlyThePublicRepairStage()
        {
            var pump=zone.GetAllEntities().Single(o=>o.BlueprintName=="MinePump");
            var (x,y)=zone.GetEntityPosition(pump);
            var data=manager.SettlementManager.GetSite(Town,"Pump");
            Assert.NotNull(data);
            var initial=data.Stage;
            try
            {
                using var paint=new Paint(world,zone);
                Tile Stage(RepairStage stage)
                {
                    data.Stage=stage;
                    paint.Dirty(x,y);
                    paint.Step();
                    Assert.AreEqual(stage,data.Stage);
                    var tile=paint.At(x,y);
                    Assert.True(LocalArt(tile));
                    return tile;
                }
                var broken=Stage(RepairStage.Fouled);
                var bound=Stage(RepairStage.TemporarilyPurified);
                var moving=Stage(RepairStage.StableRepair);
                Assert.AreNotSame(broken,bound);
                Assert.AreNotSame(bound,moving);
                Assert.AreNotSame(moving,broken);
                Assert.AreSame(moving,Stage(RepairStage.ImprovedWithCaretaker));
                Assert.AreSame(broken,Stage(RepairStage.Fouled));
            }
            finally { data.Stage=initial; }
        }

        [TestCase(Town,34,15)]
        [TestCase("Overworld.3.6.0",21,15)]
        public void LoadingMarkYieldsToDeliveriesHazardsAndFog(string id,int x,int y)
        {
            zone=manager.GetZone(id);
            manager.SetActiveZone(zone);
            var cell=zone.GetCell(x,y);
            cell.Explored=cell.IsVisible=true;
            using var paint=new Paint(world,zone);
            var layer=(Tilemap)typeof(ZoneRenderer).GetField("_tileStateTilemap",
                System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(paint.Renderer);
            Tile Mark()
            {
                paint.Dirty(x,y);
                paint.Step();
                return layer.GetTile<Tile>(Paint.Position(x,y));
            }
            var mark=Mark();
            Assert.NotNull(mark);
            Assert.AreEqual("Loading stencil",mark.sprite.texture.name);
            Assert.AreSame(mark,Mark());
            zone.TileState.AddCharge(x,y,3);
            Assert.AreNotSame(mark,Mark());
            zone.TileState.Clear(x,y);
            Assert.AreSame(mark,Mark());
            var box=content.Factory.CreateEntity("CampBox");
            zone.AddEntity(box,x,y);
            Assert.AreNotSame(mark,Mark());
            Assert.True(zone.RemoveEntity(box));
            Assert.AreSame(mark,Mark());
            cell.IsVisible=false;
            Assert.AreNotSame(mark,Mark());
            cell.IsVisible=true;
            Assert.AreSame(mark,Mark());
        }

        [Test] public void OreScreensLeaveAnOpenWalkOnBothSides()
        {
            int north=0,south=0;
            for(int seed=-20;seed<80;seed++)
            {
                var p=CinderholdCompositionPlan.Create(Town,seed,true,true,true,true);
                bool high=p.ObjectAt(46,8)=="SandstoneWall";
                if (high) north++; else south++;
                int row=high?8:15, start=high?45:47;
                for(int x=start;x<start+3;x++)
                {
                    Assert.AreEqual("SandstoneWall",p.ObjectAt(x,row));
                    Assert.False(p.IsApproach(x,row));
                    Assert.Null(p.ObjectAt(x,row-1));
                    Assert.Null(p.ObjectAt(x,row+1));
                }
                for(int x=high?42:44;x<=(high?48:53);x++)
                    Assert.AreEqual("RoadStone",p.GroundAt(x,high?6:16));
                Assert.True(p.IsApproach(high?48:53,high?9:15));
                Assert.True(p.IsApproach(42,11));
                Assert.True(p.IsApproach(51,12));
            }
            Assert.Positive(north); Assert.Positive(south);
        }
    }
}
