using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;
using Paint = CavesOfOoo.Tests.FlatPixelBeatingWallShadowTests.Paint;

namespace CavesOfOoo.Tests
{
    public sealed class MarrowstyeTownTests
    {
        const string Town = "Overworld.12.12.0";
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

        static bool TownTile(Tile t) => t && t.sprite && t.sprite.texture.name=="Town · Marrowstye";

        [Test] public void IndoorLightFollowsSightWithoutExposingTheRoomToWeather()
        {
            const int x=28, y=8;
            var cell=zone.GetCell(x,y);
            Assert.True(cell.IsInterior);
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.True(paint.Environment.HasTown(zone));
            var sky=paint.Renderer.transform.Find("Passing sky").GetComponent<UnityEngine.SpriteRenderer>();
            var material=sky.sharedMaterial;
            Assert.AreEqual(5,material.GetVector("_GroveRoom").w);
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

        [Test] public void TheSlingFollowsTheRightBodyAcrossBothBays()
        {
            var index=zone.GetAllEntities().Single(e=>e.BlueprintName=="CurationIntakeIndex").GetPart<CurationIntakePart>();
            var body=index.FirstBody;
            Assert.AreEqual((19,6),zone.GetEntityPosition(body));
            using var p=new Paint(world,zone);
            p.Step();
            var west=p.At(19,5);
            var east=p.At(29,5);
            var piece=p.At(19,6);
            Assert.True(TownTile(west) && TownTile(east) && TownTile(piece));
            Assert.AreNotSame(east,west);
            Assert.AreNotSame(piece,p.At(29,6));
            Tile Low(int u)=>p.Decoration.GetTile<Tile>(Paint.Position(u,5));
            // The initial station straight ahead is the other person's.
            int x=19,y=6;
            void MoveTo(int u,Tile station)
            {
                Assert.True(zone.RemoveEntity(body));
                Assert.True(zone.AddEntity(body,u,5));
                p.Dirty(x,y);p.Dirty(u,5);p.Step();
                Assert.AreNotSame(piece,p.At(x,y));
                Assert.AreSame(piece,p.At(u,5),"load at "+u);
                Assert.AreSame(station,Low(u),"tray at "+u);
                p.Renderer.MarkDirty("tray proof");p.Step();
                Assert.AreSame(piece,p.At(u,5));
                Assert.AreSame(station,Low(u));
                x=u;y=5;
            }
            MoveTo(19,west);
            MoveTo(29,east);
            Assert.AreSame(west,p.At(19,5));
            var cell=zone.GetCell(29,5);
            cell.IsVisible=false;
            p.Dirty(29,5);p.Step();
            Assert.AreNotSame(piece,p.At(29,5));
            Assert.AreNotSame(east,Low(29));
            Assert.True(zone.RemoveEntity(body));
            Assert.True(zone.AddEntity(body,19,6));
            cell.IsVisible=true;
            p.Dirty(29,5);p.Dirty(19,6);p.Step();
            Assert.AreSame(east,p.At(29,5));
            Assert.AreSame(piece,p.At(19,6));
        }

        [Test] public void FittingsLeaveTheMasonryAsSoonAsTheWallBreaks()
        {
            Assert.AreEqual(TownStyle.Marrowstye,PeatWorksRelief.TownAt(zone));
            using var p=new Paint(world,zone);
            p.Step();
            var panel=p.At(32,10);
            Assert.True(TownTile(panel));
            Assert.AreNotSame(panel,p.At(33,10));
            Assert.AreNotSame(panel,p.At(30,10));
            var other=zone.GetCell(33,10).Objects.Single(e=>e.BlueprintName=="SandstoneWall");
            Assert.True(zone.RemoveEntity(other));
            p.Dirty(33,10);p.Step();
            Assert.AreNotSame(panel,p.At(32,10));
            var cap=p.At(32,10);
            p.Renderer.MarkDirty("end cap");p.Step();
            Assert.AreSame(cap,p.At(32,10));
        }

        [Test] public void AClosedGateOpensIntoTheGalleryAndLatchesAgain()
        {
            var player=content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(player,26,22));
            var gate=zone.GetCell(26,21).Objects.Single(e=>e.BlueprintName=="CurationGalleryGate");
            var door=gate.GetPart<DoorPart>();
            using var p=new Paint(world,zone);
            p.Step();
            Assert.True(door.IsClosed);
            var closed=p.At(26,21);
            Assert.True(TownTile(closed));
            var damaged=p.At(34,21);
            Assert.True(TownTile(damaged));
            Assert.AreNotSame(closed,damaged);
            Assert.True(door.TrySetOpen(player,zone,true));
            p.Dirty(26,21);p.Step();
            var open=p.At(26,21);
            Assert.True(TownTile(open));
            Assert.AreNotSame(damaged,open);
            Assert.AreNotSame(closed,open);
            Assert.True(door.TrySetOpen(player,zone,false));
            p.Dirty(26,21);p.Step();
            Assert.AreSame(closed,p.At(26,21));
        }

        [Test] public void CertifiedWaxIsBoundToTheLiveIndex()
        {
            var index=zone.GetAllEntities().Single(e=>e.BlueprintName=="CurationIntakeIndex").GetPart<CurationIntakePart>();
            using var p=new Paint(world,zone);
            p.Step();
            var unsigned=p.At(37,3);
            Assert.True(TownTile(unsigned));
            index.Certified=true;
            p.Dirty(37,3);p.Step();
            Assert.True(TownTile(p.At(37,3)));
            Assert.AreNotSame(unsigned,p.At(37,3));
            index.ParentEntity.GetPart<RenderPart>().VisualID="different";
            p.Dirty(37,3);p.Step();
            Assert.False(TownTile(p.At(37,3)));
        }

        [TestCase("CurationIntakeFiler")]
        [TestCase("CurationJuniorIndexer")]
        [TestCase("FilerClerk")]
        [TestCase("CurationHalfSet")]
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
