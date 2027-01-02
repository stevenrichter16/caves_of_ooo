using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;
using Paint = CavesOfOoo.Tests.FlatPixelBeatingWallShadowTests.Paint;

namespace CavesOfOoo.Tests
{
    public sealed class TallyTownTests
    {
        const string Town = "Overworld.10.14.0";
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

        static bool TownTile(Tile t) => t && t.sprite && t.sprite.texture.name=="Town · Tally";

        [Test] public void IndoorLightFollowsSightWithoutExposingTheRoomToWeather()
        {
            const int x=13, y=5;
            var cell=zone.GetCell(x,y);
            Assert.True(cell.IsInterior);
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.True(paint.Environment.HasTown(zone));
            var sky=paint.Renderer.transform.Find("Passing sky").GetComponent<UnityEngine.SpriteRenderer>();
            var material=sky.sharedMaterial;
            Assert.AreEqual(7,material.GetVector("_GroveRoom").w);
            var depth=(UnityEngine.Texture2D)material.GetTexture("_GroveDepth");
            var air=sky.sprite.texture;
            UnityEngine.Color32 At(UnityEngine.Texture2D map)=>map.GetPixel(x,Zone.Height-1-y);
            Assert.AreEqual(255,At(depth).r);
            Assert.Zero(At(air).a);
            var uploads=depth.updateCount;
            paint.Dirty(x,y);paint.Step();
            Assert.AreEqual(uploads,depth.updateCount,"undisturbed room");
            cell.IsVisible=false;
            paint.Dirty(x,y);paint.Step();
            Assert.AreEqual(default(UnityEngine.Color32),At(depth));
            Assert.Zero(At(air).a);
            cell.IsVisible=true;
            paint.Dirty(x,y);paint.Step();
            var current=At(depth);
            Assert.AreEqual(255,current.r);
            paint.Renderer.MarkDirty("room light proof");paint.Step();
            Assert.AreEqual(current,At(depth));
            Assert.Zero(At(air).a);
        }

        [TestCase(65)]
        [TestCase(234)]
        [TestCase(3)]
        public void PostsMeetTheActualCornersAndTheRugsStayInTheirOwnRooms(int seed)
        {
            using var page=new PeatWorksPalette.TownPage(TownStyle.Tally);
            var plan=TallyCompositionPlan.Create(Town,seed);
            page.SetExchange(seed);
            foreach(var room in plan.Rooms)
            {
                Assert.That(page.TallyMaterial(SeenTerrain.GuestWall,room.X,room.Y,6),
                    Is.InRange(PeatWorksPalette.XPost,PeatWorksPalette.XStall-1));
                var seen=new System.Collections.Generic.HashSet<int>();
                for(int v=1;v<room.Height-1;v++)
                for(int u=1;u<room.Width-1;u++)
                {
                    int tile=page.TallyMaterial(SeenTerrain.StoneFloor,u+room.X,v+room.Y,0);
                    if(tile<PeatWorksPalette.XRunner)continue;
                    Assert.Less(tile,PeatWorksPalette.XRut);
                    Assert.True(seen.Add(tile));
                }
                int span=room.Role switch {"GoodsStore"=>16,"RestCourt"=>32,"ExchangeHall"=>48,_=>30};
                Assert.AreEqual(span,seen.Count,room.Role);
            }
            for(int x=0;x<Zone.Width;x++)
            for(int y=0;y<Zone.Height;y++)
            for(int mask=0;mask<16;mask++)
            {
                int tile=page.TallyMaterial(SeenTerrain.GuestWall,x,y,mask);
                if(tile<PeatWorksPalette.XFold || tile>=PeatWorksPalette.XStall)
                    Assert.Fail($"cloth {x} {y} mask {mask} tile {tile}");
                if(tile<PeatWorksPalette.XSide && PeatWorksPalette.TownMotion(TownStyle.Tally,tile,out _)!=3)
                    Assert.Fail("not the first frame of the fold");
            }
        }

        [Test] public void CarriageRoutesStayOpenAcrossTheFullMedallion()
        {
            Assert.AreEqual(TownStyle.Tally,PeatWorksRelief.TownAt(zone));
            var print=UnityEngine.Resources.Load<UnityEngine.Texture2D>("Sprites/Live16x24/tally-dial");
            Assert.True(print && print.isReadable);
            Assert.AreEqual(432,print.width);
            Assert.AreEqual(360,print.height);
            Assert.AreEqual(UnityEngine.TextureFormat.RGBA32,print.format);
            Assert.AreEqual(UnityEngine.FilterMode.Point,print.filterMode);
            Assert.AreEqual(405,Enumerable.Range(5,15).SelectMany(y=>Enumerable.Range(27,27)
                .Select(x=>PeatWorksPalette.TallySoil(x,y))).Distinct().Count());
            using var p=new Paint(world,zone);
            p.Step();
            foreach(int x in Enumerable.Range(29,23))
            {
                Assert.True(TownTile(p.GroundAt(x,13)),"road "+x);
                Assert.False(zone.GetCell(x,13).BlocksMovement(),"block "+x);
                Assert.AreEqual(SeenTerrain.QuayRoad,zone.LastSeenTerrain[13*Zone.Width+x]);
            }
            var center=p.GroundAt(40,13);
            Assert.AreNotSame(center,p.GroundAt(41,13));
            p.Renderer.MarkDirty("dial");p.Step();
            Assert.AreSame(center,p.GroundAt(40,13));
        }

        [Test] public void TheFreeCounterTheBaleAndTheCabinetAreNotRawGlyphs()
        {
            using var p=new Paint(world,zone);
            p.Step();
            foreach(var (x,y) in new[]{(32,11),(63,15),(49,18),(14,8),(52,19),(53,3),(75,6),(40,12)})
                Assert.True(TownTile(p.At(x,y)),$"missing {x},{y}");
            Assert.False(zone.GetCell(16,8).BlocksMovement());
            Assert.False(zone.GetCell(20,17).BlocksMovement());
            Assert.True(zone.GetCell(14,8).BlocksMovement());
            Assert.AreNotSame(p.At(32,11),p.At(63,15));
            Assert.AreNotSame(p.At(52,19),p.At(53,3));
        }

        [Test] public void TentCutChangesTheAdjacentJoinAndItsMemoryOnlyAfterSight()
        {
            var wall=zone.GetCell(11,1);
            var panel=wall.Objects.First(e=>e.BlueprintName=="TentWall");
            using var p=new Paint(world,zone);
            p.Step();
            var first=p.At(10,1);
            Assert.True(TownTile(first));
            Assert.True(TownTile(p.At(11,1)));
            Assert.AreEqual(SeenTerrain.GuestWall,zone.LastSeenTerrain[Zone.Width+11]);
            wall.IsVisible=false;
            p.Dirty(11,1);p.Step();
            var blind=p.At(10,1);
            Assert.True(zone.RemoveEntity(panel));
            p.Dirty(11,1);p.Step();
            Assert.AreSame(blind,p.At(10,1));
            Assert.AreEqual(SeenTerrain.GuestWall,zone.LastSeenTerrain[Zone.Width+11]);
            wall.IsVisible=true;
            p.Dirty(11,1);p.Step();
            Assert.AreNotEqual(SeenTerrain.GuestWall,zone.LastSeenTerrain[Zone.Width+11]);
            var cut=p.At(10,1);
            Assert.AreNotSame(first,cut);
            Assert.False(wall.BlocksMovement());
            p.Renderer.MarkDirty("torn");p.Step();
            Assert.AreSame(cut,p.At(10,1));
        }

        [Test] public void WaterShowsOnlyInTheRealSupply()
        {
            var well=zone.GetCell(40,12).Objects.Single(o=>o.BlueprintName=="Well");
            var w=well.GetPart<WellPart>();
            using var p=new Paint(world,zone);
            p.Step();
            var full=p.At(40,12);
            Assert.True(TownTile(full));
            w.Stock=0;
            p.Dirty(40,12);p.Step();
            var empty=p.At(40,12);
            Assert.True(TownTile(empty));
            Assert.AreNotSame(full,empty);
            p.Renderer.MarkDirty("dry");p.Step();
            Assert.AreSame(empty,p.At(40,12));
            w.Stock=1;
            p.Dirty(40,12);p.Step();
            Assert.AreSame(full,p.At(40,12));
        }

        [Test] public void SleepingCourtLosesItsWarmthWithTheFire()
        {
            var cell=zone.GetCell(64,21);
            var fire=cell.Objects.Single(o=>o.BlueprintName=="Campfire");
            using var p=new Paint(world,zone);
            p.Step();
            var sky=p.Renderer.transform.Find("Passing sky").GetComponent<UnityEngine.SpriteRenderer>();
            var material=sky.sharedMaterial;
            float X()=>material.GetVector("_WritingLight").x;
            Assert.AreEqual(64*16+8,X());
            cell.IsVisible=false;
            p.Dirty(64,21);p.Step();Assert.Less(X(),0);
            cell.IsVisible=true;
            p.Dirty(64,21);p.Step();Assert.AreEqual(64*16+8,X());
            Assert.True(zone.RemoveEntity(fire));
            p.Dirty(64,21);p.Step();Assert.Less(X(),0);
            p.Renderer.MarkDirty("gone");p.Step();Assert.Less(X(),0);
        }

        [Test] public void AVisitingPorterKeepsTheRollOnlyAtTheExchange()
        {
            // The freight network supplies this visitor in a full new game.
            // A detached map by itself includes only the settled residents.
            var porter=content.Factory.CreateEntity("GleanersPorter");
            porter.AddPart(new RoadsideVisitorPart());
            Assert.True(zone.AddEntity(porter,63,3));
            int roll=PeatWorksFigures.LocalBody(zone,porter);
            Assert.AreNotEqual(0,roll);
            using var figures=new PeatWorksFigures();
            Assert.NotNull(figures.LocalAsset(roll).GetFrame(EntityVisualState.Walk,EntityVisualFacing.East,0));
            Assert.True(zone.RemoveEntity(porter));
            Assert.Zero(PeatWorksFigures.LocalBody(zone,porter));
            var other=manager.GetZone("Overworld.14.9.0");
            Assert.True(other.AddEntity(porter,40,11));
            Assert.AreNotEqual(roll,PeatWorksFigures.LocalBody(other,porter));
        }

        [TestCase("Quartermaster")]
        [TestCase("Merchant")]
        public void SilhouettesLeaveWithTheRealBody(string blueprint)
        {
            var worker=zone.GetAllEntities().First(e=>e.BlueprintName==blueprint);
            int body=PeatWorksFigures.LocalBody(zone,worker);
            Assert.AreNotEqual(0,body);
            using var figures=new PeatWorksFigures();
            Assert.NotNull(figures.LocalAsset(body)?.Definition);
            Assert.NotNull(figures.LocalAsset(body).GetFrame(EntityVisualState.Walk,EntityVisualFacing.East,0));
            Assert.True(zone.RemoveEntity(worker));
            Assert.AreEqual(0,PeatWorksFigures.LocalBody(zone,worker));
        }
    }
}
