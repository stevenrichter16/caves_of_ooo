using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;
using Paint = CavesOfOoo.Tests.FlatPixelBeatingWallShadowTests.Paint;

namespace CavesOfOoo.Tests
{
    public sealed class QuillholdTownTests
    {
        const string Town = "Overworld.14.9.0";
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

        static bool TownTile(Tile t) => t && t.sprite && t.sprite.texture.name=="Town · Quillhold";

        [Test] public void CompassDoesNotReplaceTheLastFrameOfACampfire()
        {
            using var page=new PeatWorksPalette.TownPage(TownStyle.Quillhold);
            const int flame=PeatWorksPalette.THob+1;
            int count=PeatWorksPalette.TownMotion(TownStyle.Quillhold,flame,out _);
            Assert.AreEqual(3,count);
            for(int i=flame;i<flame+count;i++)
            {
                Assert.Zero(page.Remember(i,0,23).a);
                Assert.AreEqual(255,page.Remember(i,7,12).a);
            }
            Assert.AreEqual(255,page.Remember(PeatWorksPalette.QSurvey,0,23).a);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(65)]
        public void MovingTheHallKeepsTheClothLoomInOrder(int seed)
        {
            var rooms=QuillholdCompositionPlan.Create(Town,seed).Rooms;
            using var page=new PeatWorksPalette.TownPage(TownStyle.Quillhold);
            page.SetArchive(seed);
            void Mat(int x,int y,int start)
            {
                for(int v=0;v<4;v++)
                for(int u=0;u<4;u++)
                    Assert.AreEqual(PeatWorksPalette.QBound+start+4*v+u,
                        page.ArchiveFloor(SeenTerrain.ArchiveFloor,x+u,y+v,0));
            }
            var copy=rooms[0];
            var meal=rooms[2];
            bool flipped=copy.Facing=='N';
            int first=copy.Y+(flipped?copy.Height-5:1);
            Mat(copy.X+3,first,0);
            Mat(copy.X+copy.Width-7,first,16);
            Mat(meal.X+4,meal.Y+(flipped?meal.Height-6:2),32);
        }

        [Test] public void IndoorLightFollowsSightWithoutExposingTheRoomToWeather()
        {
            const int x=19, y=6;
            var cell=zone.GetCell(x,y);
            Assert.True(cell.IsInterior);
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.True(paint.Environment.HasTown(zone));
            var sky=paint.Renderer.transform.Find("Passing sky").GetComponent<UnityEngine.SpriteRenderer>();
            var material=sky.sharedMaterial;
            Assert.AreEqual(6,material.GetVector("_GroveRoom").w);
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

        [Test] public void OneNarrowStrokeCrossesTheLawnButNeverChangesTheWalk()
        {
            Assert.AreEqual(TownStyle.Quillhold,PeatWorksRelief.TownAt(zone));
            Assert.AreEqual(77,Enumerable.Range(0,11).SelectMany(y=>Enumerable.Range(31,7)
                .Select(x=>PeatWorksPalette.QuillholdSoil(x,y))).Distinct().Count());
            using var p=new Paint(world,zone);
            p.Step();
            var bed=p.GroundAt(34,6);
            Assert.True(TownTile(bed));
            Assert.False(zone.GetCell(34,6).BlocksMovement());
            Assert.AreNotSame(bed,p.GroundAt(34,7));
            Assert.AreNotSame(bed,p.GroundAt(33,6));
            Assert.AreNotSame(p.At(17,9),p.At(21,9),"only the copy hall's west jamb bears the nib");
            var desk=p.At(13,4);
            Assert.True(TownTile(desk));
            Assert.AreNotSame(desk,p.At(13,3));
            Assert.AreNotSame(p.At(13,3),p.GroundAt(13,3));
            zone.GetCell(34,6).IsVisible=false;
            p.Dirty(34,6);p.Step();
            // Hidden terrain is composited by the opaque memory sheet,
            // never by keeping a live tile in the ground renderer.
            var veil=p.Renderer.transform.parent.Find("Peat Works fog")
                .GetComponent<UnityEngine.SpriteRenderer>().sprite.texture;
            UnityEngine.Color[] Memory()=>veil.GetPixels(34*16,(Zone.Height-7)*24,16,24);
            var hidden=Memory();
            Assert.True(hidden.All(c=>c.a==1));
            Assert.Greater(hidden.Distinct().Count(),5);
            Assert.AreEqual(SeenTerrain.Yard,zone.LastSeenTerrain[34+Zone.Width*6]);
            p.Renderer.MarkDirty("hidden garden");p.Step();
            CollectionAssert.AreEqual(hidden,Memory());
            zone.GetCell(34,6).IsVisible=true;
            p.Dirty(34,6);p.Step();
            Assert.AreSame(bed,p.GroundAt(34,6));
        }

        [Test] public void DisclosedWorkingWicksOnly()
        {
            const string condition="Quillhold.DesksLit";
            using var paint=new Paint(world,zone);
            paint.Step();
            var dark=paint.At(13,4);
            var sky=paint.Renderer.transform.Find("Passing sky").GetComponent<UnityEngine.SpriteRenderer>();
            UnityEngine.Vector4 Wicks()=>sky.sharedMaterial.GetVector("_WritingLight");
            Assert.Less(Wicks().x,0);
            manager.SettlementManager.SetCondition(Town,condition,true);
            paint.Renderer.MarkDirty("new supply");paint.Step();
            var lit=paint.At(13,4);
            Assert.AreNotSame(dark,lit);
            var wicks=Wicks();
            Assert.AreEqual(new UnityEngine.Vector4(13*16+13,4*24+4,24*16+13,4*24+4),wicks);
            var left=zone.GetCell(13,4);
            left.IsVisible=false;
            paint.Dirty(13,4);paint.Step();
            Assert.Less(Wicks().x,0);
            Assert.AreEqual(wicks.z,Wicks().z);
            left.IsVisible=true;
            paint.Dirty(13,4);paint.Step();
            Assert.AreEqual(wicks,Wicks());
            Assert.AreSame(lit,paint.At(13,4));
            var desk=left.Objects.Single(o=>o.BlueprintName=="QuillholdCopyDesk");
            Assert.True(zone.RemoveEntity(desk));
            paint.Dirty(13,4);paint.Step();
            Assert.Less(Wicks().x,0);
            Assert.AreEqual(wicks.z,Wicks().z);
            manager.SettlementManager.SetCondition(Town,condition,false);
            paint.Renderer.MarkDirty("spent");paint.Step();
            Assert.Less(Wicks().z,0);
            Assert.AreSame(dark,paint.At(24,4));
        }

        [Test] public void ShelfEndsNeverRevealAnUnseenBay()
        {
            using var paint=new Paint(world,zone);
            paint.Step();
            var centre=paint.At(58,8);
            Assert.True(TownTile(centre));
            Assert.AreNotSame(centre,paint.At(57,8));
            var edge=zone.GetCell(59,8);
            edge.IsVisible=false;
            paint.Dirty(59,8);paint.Step();
            var closed=paint.At(58,8);
            Assert.AreNotSame(centre,closed);
            paint.Renderer.MarkDirty("partial row");paint.Step();
            Assert.AreSame(closed,paint.At(58,8));
            edge.IsVisible=true;
            paint.Dirty(59,8);paint.Step();
            Assert.AreSame(centre,paint.At(58,8));
            var owner=edge.Objects.Single(e=>e.BlueprintName=="QuillholdArchiveShelf");
            Assert.True(zone.RemoveEntity(owner));
            paint.Dirty(59,8);paint.Step();
            Assert.AreSame(closed,paint.At(58,8));
        }

        [Test] public void PublicBooksMatchTheExistingBorrowRule()
        {
            var desk=zone.GetCell(9,10).Objects.Single(e=>e.BlueprintName=="QuillholdLoanShelf");
            var shelf=desk.GetPart<InventoryPart>();
            var books=shelf.Objects.Where(e=>LoanShelfPart.LoanVolume(desk,e)).ToList();
            Assert.AreEqual(2,books.Count);
            using var paint=new Paint(world,zone);
            paint.Step();
            var full=paint.At(9,10);
            Assert.True(TownTile(full));
            Assert.True(shelf.RemoveObject(books[0]));
            paint.Dirty(9,10);paint.Step();
            var one=paint.At(9,10);
            Assert.AreNotSame(full,one);
            Assert.True(shelf.RemoveObject(books[1]));
            paint.Dirty(9,10);paint.Step();
            var empty=paint.At(9,10);
            Assert.AreNotSame(one,empty);
            Assert.AreNotSame(full,empty);
            Assert.True(shelf.AddObject(books[0]));
            paint.Dirty(9,10);paint.Step();
            Assert.AreSame(one,paint.At(9,10));
            paint.Renderer.MarkDirty("loan shelf");paint.Step();
            Assert.AreSame(one,paint.At(9,10));
        }

        [Test] public void SpecificResidentsKeepTheirOwnArtAndMarks()
        {
            var seeker=zone.GetAllEntities().Single(e=>e.BlueprintName=="StillleafSearcher");
            Assert.AreNotEqual(0,PeatWorksFigures.LocalBody(zone,seeker));
            var visitor=content.Factory.CreateEntity("StillleafSearcher");
            Assert.True(zone.AddEntity(visitor,60,7));
            Assert.Zero(PeatWorksFigures.LocalBody(zone,visitor),"the named Searcher alone wears the map sleeve");
            seeker.GetPart<RenderPart>().VisualVariant="explicit";
            Assert.Zero(PeatWorksFigures.LocalBody(zone,seeker));
            var pilgrim=zone.GetAllEntities().Single(e=>e.BlueprintName=="Villager"
                && e.GetPart<ConversationPart>()?.ConversationID=="Pilgrim_Quest");
            Assert.AreNotEqual(0,PeatWorksFigures.LocalBody(zone,pilgrim));
            pilgrim.GetPart<RenderPart>().VisualID="custom-pilgrim";
            Assert.Zero(PeatWorksFigures.LocalBody(zone,pilgrim));
            var scribe=zone.GetAllEntities().First(e=>e.BlueprintName=="Scribe");
            scribe.GetPart<RenderPart>().RenderString="!";
            Assert.Zero(PeatWorksFigures.LocalBody(zone,scribe));
        }

        [TestCase("StillleafSearcher")]
        [TestCase("Scribe")]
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
