using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;
using Paint = CavesOfOoo.Tests.FlatPixelBeatingWallShadowTests.Paint;

namespace CavesOfOoo.Tests
{
    public sealed class MorrowfastMarketTests
    {
        const string Town = MorrowfastSceneRuntime.ZoneID;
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

        [TestCase(29,13)]
        [TestCase(33,13)]
        [TestCase(49,17)]
        public void WallUnderMountedStockIsLit(int x,int y)
        {
            using var paint=new Paint(world,zone);
            paint.Step();
            var layer=paint.Shade.transform.parent.Find("Background").GetComponent<Tilemap>();
            var color=layer.GetColor(Paint.Position(x,y));
            Assert.True(LocalArt(paint.GroundAt(x,y)));
            Assert.Greater(color.r+color.g+color.b,.1f);
        }

        [TestCase(37,3)]
        [TestCase(42,3)]
        [TestCase(16,14)]
        public void WorkersHaveNewArtButNoPaintedStandIns(int x,int y)
        {
            var worker=zone.GetCell(x,y).GetTopVisibleObject();
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.True(LocalArt(paint.At(x,y)));
            Assert.True(zone.RemoveEntity(worker));
            paint.Dirty(x,y);
            paint.Step();
            Assert.False(LocalArt(paint.At(x,y)));
        }

        [Test] public void ArchStaysUpWhenSomeoneWalksThroughAndRetiresWhenHidden()
        {
            using var paint=new Paint(world,zone);
            paint.Step();
            var post=paint.At(38,1);
            Assert.True(LocalArt(post));
            var traveler=content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(traveler,40,2));
            paint.Dirty(40,2);
            paint.Step();
            Assert.AreSame(post,paint.At(38,1));
            Assert.AreSame(traveler,zone.GetCell(40,2).GetTopVisibleObject());
            zone.GetCell(40,2).IsVisible=false;
            paint.Dirty(40,2);
            paint.Step();
            Assert.AreNotSame(post,paint.At(38,1));
        }

        [Test] public void OpenDoorAndClosedDoorAgreeWithMovement()
        {
            var door=MorrowfastSceneRuntime.FindOwner(zone,"guesthouse-door").GetPart<MorrowfastDoorPart>();
            var traveler=content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(traveler,32,14));
            var cell=zone.GetCell(32,13);
            using var paint=new Paint(world,zone);
            paint.Step();
            var closed=paint.At(32,13);
            Assert.True(LocalArt(closed));
            Assert.True(cell.BlocksMovement());
            Assert.True(door.TrySetOpen(traveler,zone,true));
            paint.Dirty(32,13);
            paint.Step();
            Assert.True(LocalArt(paint.At(32,13)));
            Assert.AreNotSame(closed,paint.At(32,13));
            Assert.False(cell.BlocksMovement());
            Assert.True(door.TrySetOpen(traveler,zone,false));
            paint.Dirty(32,13);
            paint.Step();
            Assert.AreSame(closed,paint.At(32,13));
        }

        [TestCase("north-flower-planter",4)]
        [TestCase("southwest-worktable",4)]
        [TestCase("southern-bread-oven",6)]
        [TestCase("western-shop-planter",2)]
        [TestCase("inn-northern-barrel",2)]
        [TestCase("western-shop-crate",2)]
        [TestCase("central-cistern",16)]
        [TestCase("provisioners-stall",16)]
        [TestCase("southern-food-stall",17)]
        [TestCase("southwest-handcart",5)]
        [TestCase("north-oath-arch",2)]
        public void EachBlockingCellHasAVisiblePieceOfItsOwnLandmark(string id,int size)
        {
            var owner=MorrowfastSceneRuntime.FindOwner(zone,id);
            var spec=MorrowfastSceneDefinition.Load().FindOwner(id);
            Assert.AreEqual(size,spec.footprint.Length);
            using var paint=new Paint(world,zone);
            paint.Step();
            var initial=spec.footprint.Select(p=>paint.At(p.x,p.y)).ToArray();
            foreach(var p in spec.footprint)
            {
                var cell=zone.GetCell(p.x,p.y);
                Assert.AreSame(owner,MorrowfastSceneRuntime.BlockingOwner(cell));
                Assert.True(LocalArt(paint.At(p.x,p.y)),p.x+","+p.y);
            }
            Assert.True(zone.RemoveEntity(owner));
            paint.Dirty(spec.anchorX,spec.anchorY);
            paint.Step();
            int i=0;
            foreach(var p in spec.footprint)
            {
                Assert.IsNull(MorrowfastSceneRuntime.BlockingOwner(zone.GetCell(p.x,p.y)));
                var remaining=paint.At(p.x,p.y);
                Assert.AreNotSame(initial[i++],remaining,"stale at "+p.x+","+p.y);
                if(zone.GetCell(p.x,p.y).BlocksMovement()) Assert.True(LocalArt(remaining));
                else Assert.False(LocalArt(remaining));
            }
        }

        [TestCase(22,14)]
        [TestCase(26,15)]
        [TestCase(40,2)]
        [TestCase(40,14)]
        [TestCase(47,14)]
        [TestCase(45,21)]
        public void PublicAnchorsRespectCustomArtAndFog(int x,int y)
        {
            Assert.True(world.TryResolvePresentation(zone,x,y,out var flat));
            var render=flat.Owner.GetPart<RenderPart>();
            using var paint=new Paint(world,zone);
            paint.Step();
            var initial=paint.At(x,y);
            Assert.True(LocalArt(initial));
            render.VisualID="custom";
            paint.Dirty(x,y);
            paint.Step();
            Assert.AreNotSame(initial,paint.At(x,y));
            render.VisualID=null;
            paint.Dirty(x,y);
            paint.Step();
            Assert.AreSame(initial,paint.At(x,y));
            zone.GetCell(x,y).IsVisible=false;
            paint.Dirty(x,y);
            paint.Step();
            Assert.AreNotSame(initial,paint.At(x,y));
        }

        [Test] public void GateAndCartLaneLeadToDifferentSurfacesWithoutChangingTheWorld()
        {
            var resp=zone.GetCell(38,15);
            var actor=MorrowfastSceneRuntime.FindOwner(zone,"western-shopkeeper");
            using var paint=new Paint(world,zone);
            paint.Step();
            var north=paint.GroundAt(40,5);
            var east=paint.GroundAt(38,15);
            Assert.True(LocalArt(north)&&LocalArt(east));
            Assert.AreNotSame(east,north);
            Assert.False(resp.BlocksMovement());
            Assert.True(zone.MoveEntity(actor,38,15));
            paint.Dirty(38,15);
            paint.Step();
            Assert.AreSame(east,paint.GroundAt(38,15));
            Assert.NotNull(paint.At(38,15));
            Assert.AreSame(actor,resp.GetTopVisibleObject());
            paint.Step();
            Assert.AreSame(east,paint.GroundAt(38,15));
        }

        [Test] public void StaleGraphAndForeignSiteKeepOriginalPresentation()
        {
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.True(LocalArt(paint.GroundAt(38,15)));
            var place=manager.WorldMap.GetPOI(3,6);
            var name=place.Name;
            try
            {
                place.Name="Foreign";
                paint.Renderer.MarkDirty("changed site");
                paint.Step();
                Assert.False(LocalArt(paint.GroundAt(38,15)));
            }
            finally { place.Name=name; }
            manager.SetActiveZone(new Zone(Town));
            paint.Renderer.MarkDirty("stale site");
            paint.Step();
            Assert.False(LocalArt(paint.GroundAt(38,15)));
        }
    }
}
