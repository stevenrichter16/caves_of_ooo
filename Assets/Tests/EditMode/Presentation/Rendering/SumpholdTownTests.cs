using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;
using Paint = CavesOfOoo.Tests.FlatPixelBeatingWallShadowTests.Paint;

namespace CavesOfOoo.Tests
{
    public sealed class SumpholdTownTests
    {
        const string Town = "Overworld.15.6.0";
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

        static bool TownTile(Tile t) => t && t.sprite && t.sprite.texture.name=="Town · Sumphold";

        Tile Work(Paint p,int x,int y)=>p.Decoration.GetTile<Tile>(Paint.Position(x,y));

        [TestCase(65)]
        [TestCase(234)]
        [TestCase(3)]
        public void RealOwnersAtBothSlipsAndThreeOpenDoorways(int seed)
        {
            var map=OverworldZoneManager.CreateDetached(content.Factory,seed,true);
            var site=map.GetZone(Town);
            map.SetActiveZone(site);
            foreach(var c in site.Cells)c.IsVisible=c.Explored=true;
            Assert.AreEqual(TownStyle.Sumphold,PeatWorksRelief.TownAt(site));
            using var p=new Paint(world,site);
            p.Step();
            var hulls=site.GetAllEntities().Where(e=>e.BlueprintName=="BoatFrame").ToList();
            Assert.AreEqual(2,hulls.Count);
            var set=new System.Collections.Generic.HashSet<Tile>();
            foreach(var e in hulls)
            {
                var at=site.GetEntityCell(e);
                var art=p.At(at.X,at.Y);
                Assert.True(TownTile(art));
                Assert.True(set.Add(art));
                Assert.AreEqual(UnityEngine.FilterMode.Point,art.sprite.texture.filterMode);
                Assert.True(at.BlocksMovement());
                Assert.False(site.GetCell(at.X,at.Y-1).BlocksMovement());
                Assert.True(TownTile(Work(p,at.X,at.Y-1)));
            }
            var rolls=site.GetAllEntities().Single(e=>e.BlueprintName=="TollRolls");
            var stand=site.GetEntityCell(rolls);
            Assert.True(TownTile(p.At(stand.X,stand.Y)));
            var formation=SumpholdCompositionPlan.Create(Town,seed);
            var rugs=new System.Collections.Generic.HashSet<Tile>();
            foreach(var home in formation.Rooms)
            {
                Assert.True(TownTile(p.At(home.DoorX,home.Y)));
                Assert.True(TownTile(p.At(home.DoorX+2,home.DoorY)));
                Assert.True(TownTile(p.At(home.DoorX-2,home.DoorY)));
                var rug=p.GroundAt(home.DoorX,home.Y+3);
                Assert.True(TownTile(rug));Assert.True(rugs.Add(rug));
                for(int x=home.DoorX-1;x<=home.DoorX+1;x++)
                    Assert.False(site.GetCell(x,home.DoorY).Objects.Any(b=>b.BlueprintName=="SandstoneWall"));
            }
        }

        [Test] public void TheStemDisappearsWithItsFrameAndCannotObscureAnApproach()
        {
            var frame=zone.GetCell(17,19);
            var boat=frame.GetTopVisibleObject();
            var stem=zone.GetCell(17,18);
            var visitor=content.Factory.CreateEntity("Player");
            using var p=new Paint(world,zone);
            p.Step();
            Assert.False(stem.BlocksMovement());
            var high=Work(p,17,18);
            Assert.True(TownTile(high));
            var ground=p.GroundAt(17,18);
            Assert.True(zone.AddEntity(visitor,17,18));
            p.Dirty(17,18);p.Step();
            Assert.AreSame(visitor,stem.GetTopVisibleObject());
            Assert.AreSame(high,Work(p,17,18));
            Assert.AreSame(ground,p.GroundAt(17,18));
            Assert.True(NearbyInteractionCues.TryContact(zone,stem,visitor,17,19,out var cue));
            Assert.AreSame(boat,cue.Owner);
            frame.IsVisible=false;p.Dirty(17,19);p.Step();
            Assert.AreNotSame(high,Work(p,17,18));
            Assert.False(NearbyInteractionCues.TryContact(zone,stem,visitor,17,19,out _));
            frame.IsVisible=true;p.Dirty(17,19);p.Step();
            Assert.AreSame(high,Work(p,17,18));
            var mark=boat.GetPart<RenderPart>();
            mark.VisualVariant="foreign";p.Dirty(17,19);p.Step();
            Assert.AreNotSame(high,Work(p,17,18));
            mark.VisualVariant=null;p.Dirty(17,19);p.Step();
            Assert.AreSame(high,Work(p,17,18));
            Assert.True(zone.RemoveEntity(boat));p.Dirty(17,19);p.Step();
            Assert.AreNotSame(high,Work(p,17,18));
            Assert.True(zone.GetCell(17,19).GetTopVisibleObject().BlueprintName=="Floor");
            p.Renderer.MarkDirty("force no stem");p.Step();
            Assert.AreNotSame(high,Work(p,17,18));
        }

        [Test] public void TimberJoinsAndTheirMemoryFollowTheWalkingSurface()
        {
            using var p=new Paint(world,zone);
            p.Step();
            var boards=zone.GetAllEntities().Where(e=>e.BlueprintName=="Duckboard").ToArray();
            Assert.Greater(boards.Length,27);
            foreach(var b in boards)
            {
                var cell=zone.GetEntityCell(b);
                Assert.False(cell.Objects.Any(o=>o.BlueprintName=="WaterPuddle"));
                if(cell.GetTopVisibleObject()!=b)continue;
                Assert.True(TownTile(p.At(cell.X,cell.Y)));
                Assert.AreEqual(SeenTerrain.Duckboard,zone.LastSeenTerrain[cell.X+80*cell.Y]);
            }
            var upper=p.At(18,18);
            var visitor=content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(visitor,18,18));p.Dirty(18,18);p.Step();
            Assert.AreSame(upper,Work(p,18,18));
            Assert.False(p.Environment.ShowsWater(zone,18+80*(24-18)));
            var plank=zone.GetCell(18,19).GetTopVisibleObject();
            Assert.AreEqual("Duckboard",plank.BlueprintName);
            Assert.True(zone.RemoveEntity(plank));p.Dirty(18,19);p.Step();
            Assert.AreNotSame(upper,Work(p,18,18));
            var cut=Work(p,18,18);
            Assert.True(TownTile(cut));
            Assert.AreNotEqual(SeenTerrain.Duckboard,zone.LastSeenTerrain[18+80*19]);
            p.Renderer.MarkDirty("force removed board");p.Step();
            Assert.AreSame(cut,Work(p,18,18));
        }

        [Test] public void TheBankAndReflectedLightFollowOnlyRealWater()
        {
            using var p=new Paint(world,zone);
            p.Step();
            var face=zone.GetAllEntities().First(e=>e.BlueprintName=="PeatBank" &&
                zone.GetCell(zone.GetEntityCell(e).X,zone.GetEntityCell(e).Y+1).Objects.Any(q=>q.BlueprintName=="WaterPuddle"));
            var foot=zone.GetEntityCell(face);
            int x=foot.X,y=foot.Y+1;
            var pool=zone.GetCell(x,y);
            var water=pool.Objects.Single(e=>e.BlueprintName=="WaterPuddle");
            var sky=p.Renderer.transform.Find("Passing sky").GetComponent<UnityEngine.SpriteRenderer>();
            var mat=sky.sharedMaterial;
            Assert.AreEqual(8,mat.GetVector("_GroveRoom").w);
            var depth=(UnityEngine.Texture2D)mat.GetTexture("_GroveDepth");
            bool Shines() => depth.GetPixel(x,24-y).b>.99f;
            Assert.True(TownTile(p.At(x,y-1)));
            Assert.AreEqual(SeenTerrain.PeatBank,zone.LastSeenTerrain[x+(y-1)*80]);
            var painted=p.GroundAt(x,y);
            Assert.True(TownTile(painted));
            Assert.True(Shines());
            pool.IsVisible=false;p.Dirty(x,y);p.Step();
            Assert.False(Shines());
            pool.IsVisible=true;p.Dirty(x,y);p.Step();
            Assert.True(Shines());
            Assert.AreSame(painted,p.GroundAt(x,y));
            zone.TileState.WriteCoating(x,y,"oil",5);p.Dirty(x,y);p.Step();
            Assert.False(Shines());
            zone.TileState.RemoveCoating(x,y,"oil");p.Dirty(x,y);p.Step();
            Assert.True(Shines());
            Assert.True(zone.RemoveEntity(face));p.Dirty(x,y-1);p.Step();
            Assert.AreNotEqual(SeenTerrain.PeatBank,zone.LastSeenTerrain[x+(y-1)*80]);
            water.GetPart<LiquidPoolPart>().Volume=0;
            p.Dirty(x,y);p.Step();
            Assert.AreNotSame(painted,p.GroundAt(x,y));
            Assert.False(Shines());
        }

        [Test] public void TheUncommonCabinetKeepsItsRealContainerAndPosition()
        {
            var map=OverworldZoneManager.CreateDetached(content.Factory,234,true);
            var site=map.GetZone(Town);
            map.SetActiveZone(site);
            foreach(var c in site.Cells)c.IsVisible=c.Explored=true;
            var shelf=site.GetAllEntities().Single(e=>e.BlueprintName=="AlchemyShelf");
            var anchor=site.GetEntityCell(shelf);
            var container=shelf.GetPart<ContainerPart>();
            Assert.AreSame(shelf,container.ParentEntity);
            using var p=new Paint(world,site);
            p.Step();
            var tile=p.At(anchor.X,anchor.Y);
            Assert.True(TownTile(tile),tile?.name);
            var face=shelf.GetPart<RenderPart>();
            face.VisualVariant="foreign";p.Dirty(anchor.X,anchor.Y);p.Step();
            Assert.AreNotSame(tile,p.At(anchor.X,anchor.Y));
            face.VisualVariant=null;p.Dirty(anchor.X,anchor.Y);p.Step();
            Assert.AreSame(tile,p.At(anchor.X,anchor.Y));
            Assert.True(anchor.BlocksMovement());
            Assert.AreSame(container,shelf.GetPart<ContainerPart>());
            Assert.True(site.RemoveEntity(shelf));p.Dirty(anchor.X,anchor.Y);p.Step();
            Assert.AreNotSame(tile,p.At(anchor.X,anchor.Y));
        }

        [TestCase("PeatCutter")]
        [TestCase("Merchant")]
        [TestCase("Warden")]
        [TestCase("Scribe")]
        [TestCase("Innkeeper")]
        [TestCase("Elder")]
        [TestCase("VillageChild")]
        [TestCase("Villager")]
        public void SilhouettesLeaveWithTheRealBody(string blueprint)
        {
            var worker=zone.GetAllEntities().First(e=>e.BlueprintName==blueprint);
            int body=PeatWorksFigures.LocalBody(zone,worker);
            Assert.AreNotEqual(0,body);
            using var figures=new PeatWorksFigures();
            Assert.NotNull(figures.LocalAsset(body)?.Definition);
            Assert.NotNull(figures.LocalAsset(body).GetFrame(EntityVisualState.Walk,EntityVisualFacing.East,0));
            var render=worker.GetPart<RenderPart>();
            render.VisualVariant="another coat";
            Assert.AreEqual(0,PeatWorksFigures.LocalBody(zone,worker));
            render.VisualVariant=null;
            Assert.AreEqual(body,PeatWorksFigures.LocalBody(zone,worker));
            Assert.True(zone.RemoveEntity(worker));
            Assert.AreEqual(0,PeatWorksFigures.LocalBody(zone,worker));
        }
    }
}
