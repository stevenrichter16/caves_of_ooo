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
        [TestCase(48,9)]
        [TestCase(35,13)]
        [TestCase(32,21)]
        [TestCase(47,20)]
        [TestCase(37,14)]
        [TestCase(38,22)]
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

        [Test] public void MorrowfastPeopleUseEightMovingPosesAndRetireWithTheirOwners()
        {
            using var figures=new PeatWorksFigures();
            var poses=new System.Collections.Generic.HashSet<UnityEngine.Rect>();
            foreach(string id in MorrowfastContent.ResidentIds)
            {
                var worker=MorrowfastSceneRuntime.FindOwner(zone,id);
                var cell=zone.GetEntityCell(worker);
                Assert.NotNull(cell,id);
                int body=PeatWorksFigures.LocalBody(zone,worker);
                Assert.AreNotEqual(0,body,id);
                var art=figures.LocalAsset(body);
                var idle=art.GetFrame(EntityVisualState.Idle,EntityVisualFacing.East,0);
                Assert.AreNotSame(idle,art.GetFrame(EntityVisualState.Walk,EntityVisualFacing.East,0));
                Assert.AreNotSame(idle,art.GetFrame(EntityVisualState.Hurt,EntityVisualFacing.East,0));
                Assert.AreEqual(new UnityEngine.Vector2(16,24),idle.rect.size);
                Assert.True(poses.Add(idle.rect),id);
                var r=worker.GetPart<RenderPart>();
                string previous=r.VisualID;
                r.VisualID="custom";
                Assert.AreEqual(0,PeatWorksFigures.LocalBody(zone,worker));
                r.VisualID=previous;
                var person=worker.GetPart<MorrowfastResidentPart>();
                person.ResidentId="unknown";
                Assert.AreEqual(0,PeatWorksFigures.LocalBody(zone,worker));
                person.ResidentId=id;
                Assert.AreEqual(body,PeatWorksFigures.LocalBody(zone,worker));
                Assert.True(zone.RemoveEntity(worker));
                Assert.AreEqual(0,PeatWorksFigures.LocalBody(zone,worker));
            }
        }

        [Test] public void MorrowfastFootingStopsAtFogWallsAndTheBridge()
        {
            var person=MorrowfastSceneRuntime.FindOwner(zone,"north-guard-east");
            Assert.True(AnimatedEntityRenderer.OnStillcordFloor(zone,42,3,person));
            var stone=zone.GetCell(42,3);
            stone.IsVisible=false;
            Assert.False(AnimatedEntityRenderer.OnStillcordFloor(zone,42,3,person));
            stone.IsVisible=true;
            Assert.False(AnimatedEntityRenderer.OnStillcordFloor(zone,37,3,person));
            Assert.False(AnimatedEntityRenderer.OnStillcordFloor(zone,24,14,person));
            Assert.False(AnimatedEntityRenderer.OnStillcordFloor(zone,33,13,person));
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

        [Test] public void CounterKeepsItsBadgeAboveAReaderAndReleasesItWithTheRealPost()
        {
            using var paint=new Paint(world,zone);
            var bank=zone.GetCell(22,14);
            var post=bank.GetTopVisibleObject();
            Assert.AreEqual(WestBankProduceOrderPart.PostID,post.ID);
            paint.Step();
            var sign=paint.At(22,13);
            Assert.True(LocalArt(sign),"No carved bulb");
            Assert.False(zone.GetCell(22,13).BlocksMovement());
            var traveler=content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(traveler,22,14));
            paint.Dirty(22,14);
            paint.Step();
            Assert.AreSame(traveler,bank.GetTopVisibleObject());
            Assert.AreSame(sign,paint.At(22,13));
            Assert.True(zone.MoveEntity(traveler,22,13));
            paint.Dirty(22,14); paint.Dirty(22,13); paint.Step();
            Assert.AreNotSame(sign,paint.At(22,13));
            Assert.True(zone.RemoveEntity(traveler));
            paint.Dirty(22,13); paint.Step();
            Assert.AreSame(sign,paint.At(22,13));
            bank.IsVisible=false;
            paint.Dirty(22,14); paint.Step();
            Assert.AreNotSame(sign,paint.At(22,13));
            bank.IsVisible=true;
            paint.Dirty(22,14); paint.Step();
            Assert.AreSame(sign,paint.At(22,13));
            Assert.True(zone.RemoveEntity(post));
            paint.Dirty(22,14); paint.Step();
            Assert.AreNotSame(sign,paint.At(22,13));
        }

        [Test] public void CellarBarrelPaintsBothRowsOfASingleColumn()
        {
            // A one-column prop used to wrap back into the previous atlas row.
            using var art=new PeatWorksPalette();
            var vat=PeatWorksPalette.CourtVat;
            for(int i=0;i<2;i++)
            {
                var point=art.MemoryPixel(vat+i,1,10);
                Assert.AreNotEqual(art.MemoryPixel(0,1,10),point,"barrel "+i);
            }
            Assert.LessOrEqual(art.Get(vat).sprite.texture.height,16384);
        }

        [Test] public void ShadeFollowsTheVisibleStallThroughRemovalAndForcedRepaint()
        {
            using var paint=new Paint(world,zone);
            var stall=MorrowfastSceneRuntime.FindOwner(zone,"provisioners-stall");
            var src=zone.GetEntityCell(stall);
            int key=src.Y*Zone.Width+src.X, slot=(Zone.Height-1-src.Y)*Zone.Width+src.X;
            paint.Step();
            Assert.True(paint.Environment.HasMarket(zone));
            Assert.AreEqual(GroveSurface.Building,paint.Environment.GroveAt(zone,key,slot));
            Assert.True(zone.RemoveEntity(stall));
            paint.Dirty(src.X,src.Y);
            paint.Step();
            var result=paint.Environment.GroveAt(zone,key,slot);
            Assert.AreNotEqual(GroveSurface.Building,result);
            paint.Renderer.MarkDirty("market wall control");
            paint.Step();
            Assert.AreEqual(result,paint.Environment.GroveAt(zone,key,slot));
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
