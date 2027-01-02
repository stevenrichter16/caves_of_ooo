using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;
using Paint = CavesOfOoo.Tests.FlatPixelBeatingWallShadowTests.Paint;

namespace CavesOfOoo.Tests
{
    public sealed class PosyTownTests
    {
        const string Town = "Overworld.5.9.0";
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

        static bool TownTile(Tile t) => t && t.sprite && t.sprite.texture.name=="Town · Posy";

        [Test] public void TwoBanksShowEveryArrangementWithSeparateActualApertures()
        {
            var lookup=new System.Collections.Generic.HashSet<int>();
            using var atlas=new PeatWorksPalette.TownPage(TownStyle.Posy);
            atlas.SetLight(0);
            for(int left=0;left<27;left++)
            for(int right=0;right<27;right++)
            {
                var s=string.Concat(new[]{left,right}.SelectMany(d=>new[]{d%3,d/3%3,d/9}));
                int l=PeatWorksRelief.Insert(s,0),r=PeatWorksRelief.Insert(s,3);
                Assert.True(lookup.Add(l*27+r),s);
                Assert.AreEqual(left,l,s);
                Assert.AreEqual(right,r,s);
            }
            Assert.AreEqual(0,PeatWorksRelief.Insert("99?",0));
            Assert.AreEqual(0,PeatWorksRelief.Insert(null,3));
            for(int i=0;i<27;i++)
            {
                var left=atlas.Get(PeatWorksPalette.PSort+i).sprite;
                var right=atlas.Get(PeatWorksPalette.PInserts+i).sprite;
                UnityEngine.Color Pixel(UnityEngine.Sprite s,int x,int y)=>
                    s.texture.GetPixel((int)s.rect.x+x,(int)s.rect.y+23-y);
                for(int u=8;u<14;u++)
                for(int v=5;v<20;v++)
                {
                    Assert.AreEqual(0,Pixel(left,u,v).a);
                    Assert.AreEqual(1,Pixel(right,u,v).a);
                }
            }
            foreach(var off in new[]{PeatWorksPalette.PSort,PeatWorksPalette.PInserts})
            {
                var ink=new System.Collections.Generic.HashSet<string>();
                for(int i=0;i<27;i++)
                {
                    var sp=atlas.Get(off+i).sprite;
                    var colors=sp.texture.GetPixels((int)sp.rect.x,(int)sp.rect.y,16,24);
                    Assert.True(ink.Add(string.Join(".",colors.Select(c=>((UnityEngine.Color32)c).ToString()))));
                }
            }
        }

        [Test] public void TheFrameRespondsToTheRealPlacesAndLeavesNoInsertsWhenRemoved()
        {
            var owner=zone.GetAllEntities().Single(e=>e.HasPart<SortingFramePart>());
            var cell=zone.GetEntityCell(owner);
            var part=owner.GetPart<SortingFramePart>();
            using var p=new Paint(world,zone);
            int x=cell.X,y=cell.Y;
            var pos=Paint.Position(x,y);
            Tile Insert()=>p.Decoration.GetTile<Tile>(pos);
            p.Dirty(x,y);p.Step();
            Assert.True(TownTile(p.At(x,y)),p.At(x,y)?.sprite?.name);
            Assert.True(TownTile(Insert()));
            var backing=p.GroundAt(x,y);
            foreach(var places in new[]{"100000","200000","220000","222000","222200","222220","222222"})
            {
                var previous=p.At(x,y);
                var second=Insert();
                part.Places=places;
                p.Dirty(x,y);p.Step();
                if(places[3]=='0')
                {
                    Assert.AreNotSame(previous,p.At(x,y));
                    Assert.AreSame(second,Insert());
                }
                else
                {
                    if(places=="222222")Assert.AreNotSame(previous,p.At(x,y),"crown");
                    else Assert.AreSame(previous,p.At(x,y));
                    Assert.AreNotSame(second,Insert());
                }
                var primary=p.At(x,y);
                var secondary=Insert();
                p.Renderer.MarkDirty("inlay proof");p.Step();
                Assert.AreSame(primary,p.At(x,y));Assert.AreSame(secondary,Insert());
                Assert.AreSame(backing,p.GroundAt(x,y));
            }
            var whole=p.At(x,y);
            part.Places="222221";
            p.Dirty(x,y);p.Step();
            Assert.AreNotSame(whole,p.At(x,y),"a dim sixth piece cannot complete the frame");
            part.Places="222222";
            p.Dirty(x,y);p.Step();
            Assert.AreSame(whole,p.At(x,y));
            cell.IsVisible=false;
            p.Dirty(x,y);p.Step();
            Assert.False(TownTile(Insert()));
            cell.IsVisible=true;
            p.Dirty(x,y);p.Step();
            Assert.True(TownTile(Insert()));
            owner.GetPart<RenderPart>().VisualID="foreign-art";
            p.Dirty(x,y);p.Step();
            Assert.False(TownTile(Insert()));
            owner.GetPart<RenderPart>().VisualID=null;
            Assert.True(zone.RemoveEntity(owner));
            p.Dirty(x,y);p.Step();
            Assert.False(TownTile(Insert()));
            Assert.AreSame(backing,p.GroundAt(x,y));
        }

        [Test] public void ResinComesOnlyFromTheBoundBedsAndHasRealGroundBetweenStones()
        {
            var grass=zone.GetCell(40,4);
            Assert.True(grass.IsVisible);
            int slot=PeatWorksPalette.PosySoil(40,4);
            Assert.GreaterOrEqual(slot,PeatWorksPalette.PInlay);
            using var p=new Paint(world,zone);
            p.Step();
            var bed=p.GroundAt(40,4);
            Assert.True(TownTile(bed));
            var print=bed.sprite.texture.GetPixels((int)bed.sprite.rect.x,(int)bed.sprite.rect.y,16,24);
            Assert.Greater(print.Count(pixel=>pixel.r>.33f),2);
            Assert.Greater(print.Count(pixel=>pixel.r<.16f),2);
            Assert.True(print.All(pixel=>pixel.a==1));
            var tile=zone.GetCell(40,12).Objects.Single(q=>q.HasPart<WellPart>());
            var reservoir=tile.GetPart<LiquidPoolPart>();
            var wet=p.At(40,12);
            Assert.True(TownTile(wet));
            if(reservoir!=null)reservoir.Volume=0;
            else tile.GetPart<WellPart>().Stock=0;
            p.Dirty(40,12);p.Step();
            Assert.AreNotSame(wet,p.At(40,12));
            var empty=p.At(40,12);
            p.Renderer.MarkDirty("dry trough");p.Step();
            Assert.AreSame(empty,p.At(40,12));
        }

        [Test] public void CrossOneShoreWithoutOutliningEveryPool()
        {
            var walker=content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(walker,37,19));
            var shore=zone.GetCell(37,19);
            Assert.True(PeatWorksRelief.ShorePool(zone,37,20));
            Assert.True(NearbyInteractionCues.TryContact(zone,shore,walker,37,20,out var mark));
            Assert.AreEqual(NearbyInteractionCues.Shape.Shore,mark.Kind);
            Assert.True(zone.RemoveEntity(walker));
            Assert.True(zone.AddEntity(walker,37,20));
            for(int x=36;x<=38;x++)
                Assert.False(NearbyInteractionCues.TryContact(zone,zone.GetCell(37,20),walker,x,21,out _));
        }

        [Test] public void ResidentsDoNotClaimTheQuestFaces()
        {
            foreach(var v in zone.GetAllEntities().Where(e=>e.BlueprintName=="Villager"))
            {
                bool plain=v.GetPart<RenderPart>().RenderString=="@";
                Assert.AreEqual(plain,PeatWorksFigures.LocalBody(zone,v)!=0);
            }
        }

        [TestCase("Scribe")]
        [TestCase("Elder")]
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
