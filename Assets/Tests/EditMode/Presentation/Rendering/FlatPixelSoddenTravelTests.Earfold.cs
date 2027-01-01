using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    // Share the submitted tilemaps and real dirty queue with the woodland
    // tests. These are Earfold assertions, independent of any water fixture.
    public sealed partial class FlatPixelSoddenTravelTests
    {
        void LoadFold()
        {
            zone = manager.GetZone(EarfoldPlan.ZoneID);
            manager.SetActiveZone(zone);
            Reveal(zone);
            Assert.True(EarfoldPlan.Built(zone));
        }

        [Test]
        public void EarfoldEveryOwnerHasOneNativeImageAndAllElevenLookLikeThemselves()
        {
            LoadFold();
            var pass = new FlatPixelGreyboxCatalog.PaintArt(world,zone);
            var atlas = Resources.Load<Texture2D>(FlatPixelEarfoldCatalog.Resource);
            Assert.True(atlas);
            Assert.AreEqual(512,atlas.width);
            Assert.AreEqual(648,atlas.height);
            Assert.AreEqual(1,atlas.mipmapCount);
            Assert.AreEqual(FilterMode.Point,atlas.filterMode);
            Assert.False(pass.GroveStand);
            var frames = new HashSet<Rect>();
            void Part(Tile tile, string where)
            {
                Assert.True(tile && tile.sprite,where);
                Assert.AreSame(atlas,tile.sprite.texture,where);
                Assert.AreEqual(new Vector2(16,24),tile.sprite.rect.size,where);
                Assert.AreEqual(new Vector2(8,12),tile.sprite.pivot,where);
                Assert.True(frames.Add(tile.sprite.rect),where);
            }

            uint plan = 2166136261;
            int count = 0;
            for (int y=0; y<Zone.Height; ++y)
            for (int x=0; x<Zone.Width; ++x)
            {
                char mark = EarfoldPlan.Mark(x,y);
                plan = unchecked((plan^mark)*16777619u);
                bool cap = FlatPixelEarfoldCatalog.CrownAt(x,y);
                if (mark == '.' && !cap) continue;
                string where = $"{mark} at {x},{y}";
                Assert.True(world.TryResolvePresentation(zone,x,y,out var single),where);
                Assert.True(world.TryResolvePaint(zone,x,y,pass,out var together),where);
                Assert.AreSame(single.ForegroundTile,together.ForegroundTile,where);
                Assert.AreSame(single.GroundDecorationTile,together.GroundDecorationTile,where);
                Assert.AreSame(single.GroundTile,together.GroundTile,where);
                Assert.True(single.LocalGround,where);
                if (cap || EarfoldPlan.Floor(mark)!=null) Part(single.GroundDecorationTile,where);
                if (EarfoldPlan.Resident(mark)!=null)
                {
                    Part(single.ForegroundTile,where);
                    Assert.True(world.TryGetPresentationSubjectSprite(zone,single.Owner,x,y,out var face,out _),where);
                    Assert.AreSame(single.ForegroundTile.sprite,face,where);
                    count++;
                }
                else if (mark=='#' || EarfoldPlan.Fixture(x,y)!=null) Part(single.ForegroundTile,where);
            }
            Assert.AreEqual(11,count);
            Assert.AreEqual(596,frames.Count);
            Assert.AreEqual(0x2a7be7fcu,plan,"Update the sheet and footprint together with Tools/Earfold.");
        }

        [Test]
        public void EarfoldAResidentBorrowsTheMatWithoutTakingItOrLeavingAPortraitOnStage()
        {
            LoadFold();
            using var paint = new Paint(world,zone);
            paint.Step();
            var artist = zone.GetCell(37,10).Objects.Single(EarfoldPlan.IsResident);
            var boards = paint.DecorationAt(37,10);
            var mat = paint.DecorationAt(20,13);
            var face = paint.At(37,10);
            Assert.True(face && boards && mat);
            Assert.AreNotSame(boards,mat);
            Assert.True(zone.MoveEntity(artist,20,13));
            paint.Dirty(37,10); paint.Dirty(20,13);
            paint.Step();
            Assert.AreSame(boards,paint.DecorationAt(37,10));
            Assert.False(paint.At(37,10));
            Assert.AreSame(face,paint.At(20,13));
            Assert.AreSame(mat,paint.DecorationAt(20,13));
            var cell = zone.GetCell(20,13);
            var straw = cell.Objects.Single(e=>e.BlueprintName=="EarfoldFloor");
            Assert.True(zone.RemoveEntity(straw));
            paint.Dirty(20,13); paint.Step();
            Assert.False(paint.DecorationAt(20,13));
            Assert.AreSame(face,paint.At(20,13));
            paint.Renderer.MarkDirty("Compare floor removal"); paint.Step();
            Assert.False(paint.DecorationAt(20,13));
            Assert.AreSame(face,paint.At(20,13));
        }

        [Test]
        public void EarfoldTheCrownFollowsItsOwnVisibleWallThroughLossAndRemoval()
        {
            LoadFold();
            using var paint = new Paint(world,zone);
            paint.Step();
            var source = zone.GetCell(36,3);
            var shelf = source.Objects.Single(e=>e.BlueprintName=="EarfoldShelf");
            var old = paint.DecorationAt(36,2);
            Assert.True(old && paint.At(36,3));
            Assert.True(paint.GroundAt(36,2) is ForestFloorTile);
            source.IsVisible = false;
            paint.Dirty(36,3); paint.Step();
            Assert.False(paint.DecorationAt(36,2),"Undisclosed caster");
            source.IsVisible = true;
            paint.Dirty(36,3); paint.Step();
            Assert.AreSame(old,paint.DecorationAt(36,2),"Return");
            Assert.True(zone.RemoveEntity(shelf));
            paint.Dirty(36,3); paint.Step();
            Assert.False(paint.At(36,3));
            Assert.False(paint.DecorationAt(36,2),"Removed caster");
            Assert.True(paint.DecorationAt(35,2),"Adjacent surviving fan");
            paint.Renderer.MarkDirty("Compare at the cut"); paint.Step();
            Assert.False(paint.DecorationAt(36,2));
            Assert.True(paint.DecorationAt(35,2));
        }

        [Test]
        public void EarfoldTheEastTipOnlyCastsOnDisclosedMossWhileItIsStanding()
        {
            LoadFold();
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var map=(Tilemap)Read(env,"_flatGroundShadowTilemap");
            Tile Shade(int x,int y)=>map.GetTile<Tile>(new Vector3Int(x,Zone.Height-1-y,0));
            var tip=zone.GetCell(74,9);
            var lip=tip.Objects.Single(e=>e.BlueprintName=="EarfoldShelf");
            var moss=zone.GetCell(75,10);
            var cast=Shade(75,10);
            Assert.True(paint.GroundAt(75,10) is ForestFloorTile,"The receiver is live moss");
            Assert.True(world.EarfoldShade(zone,75,10),"A projection reaches the southeast square");
            Assert.True(cast && cast.sprite,"The receiver was actually shaded");
            Assert.AreSame(paint.At(74,9).sprite.texture,cast.sprite.texture);
            Assert.True(Shade(37,12),"Under the step");
            Assert.True(Shade(26,14),"Under Orrel's bench");
            Assert.False(Shade(40,13),"Clear between stage and first row");
            moss.IsVisible=false;
            paint.Dirty(75,10); paint.Step();
            Assert.False(Shade(75,10),"Hidden receiver");
            moss.IsVisible=true;
            tip.IsVisible=false;
            paint.Dirty(75,10); paint.Dirty(74,9); paint.Step();
            Assert.False(Shade(75,10),"Hidden source");
            tip.IsVisible=true;
            paint.Dirty(74,9); paint.Step();
            Assert.AreSame(cast,Shade(75,10));
            Write(env,"_flatWallShadowEnabled",false);
            paint.Renderer.MarkDirty(); paint.Step();
            Assert.False(Shade(75,10));
            Assert.True(paint.At(74,9));
            Write(env,"_flatWallShadowEnabled",true);
            paint.Renderer.MarkDirty(); paint.Step();
            Assert.AreSame(cast,Shade(75,10));
            Assert.True(zone.RemoveEntity(lip));
            paint.Dirty(74,9); paint.Step();
            Assert.False(Shade(75,10),"A removed tip cannot darken its southeast neighbour");
            Assert.True(Shade(74,10),"The next live stretch still casts");
            paint.Renderer.MarkDirty(); paint.Step();
            Assert.False(Shade(75,10));
            Assert.True(Shade(74,10));
        }

        [Test]
        public void EarfoldAHiddenOrRemovedGillCastsNoLightAndCannotLendItsGlowToTheNextZone()
        {
            LoadFold();
            var grid=new GameObject("Gills and footlights");
            try
            {
                using var air=new RegionalAtmosphere(grid.transform);
                var west=zone.GetCell(19,13);
                var shelf=west.Objects.Single(e=>e.BlueprintName=="EarfoldShelf");
                var lamp=shelf.GetPart<LightSourcePart>();
                Assert.AreSame(shelf,lamp.ParentEntity);
                air.Present(zone,9010,1,true);
                var mask=(Texture2D)Read(air,"mask");
                Color Beam(int x, int y) => mask.GetPixel(x,Zone.Height-1-y);
                Assert.Greater(Beam(20,13).r,.3f,"The warm lip reaches the empty mat");
                Assert.Greater(Beam(20,13).g,.3f);
                Assert.Greater(Beam(35,11).r,.4f);
                Assert.Zero(Beam(35,11).g,"The buds are cool");
                Assert.Zero(Beam(52,10).r,"An unlit aisle");
                var revision=mask.updateCount;
                air.Present(zone,9010,2,false);
                Assert.AreEqual(revision,mask.updateCount);
                west.IsVisible=false;
                air.Present(zone,9010,3,true);
                Assert.Zero(Beam(19,13).a);
                Assert.Zero(Beam(20,13).r);
                west.IsVisible=true;
                air.Present(zone,9010,4,true);
                Assert.Greater(Beam(20,13).r,.3f);
                lamp.Enabled=false;
                air.Present(zone,9010,5,true);
                Assert.Zero(Beam(20,13).r);
                lamp.Enabled=true;
                Assert.True(zone.RemoveEntity(shelf));
                air.Present(zone,9010,6,true);
                Assert.Zero(Beam(20,13).r);
                var next=manager.GetZone("Overworld.7.4.0");
                Reveal(next);
                air.Present(next,9010,7,true);
                using var fresh=new RegionalAtmosphere(grid.transform);
                fresh.Present(next,9010,7,true);
                CollectionAssert.AreEqual(((Texture2D)Read(fresh,"mask")).GetPixels32(),mask.GetPixels32());
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [Test]
        public void EarfoldReusesThePleatedLightWithoutInheritingTheLastGreatFan()
        {
            LoadFold();
            using var floor = new GroveImprint();
            var ancient = GrovelandsCompositionPlan.ForFloor(manager.GetZone("Overworld.3.9.0"),65);
            floor.Prepare(ancient,-1);
            var here = GrovelandsCompositionPlan.ForFloor(zone,65);
            floor.Prepare(here,-1,fold:true);
            Assert.AreEqual(3,floor.Clearing.z);
            Assert.AreEqual(3,floor.Clearing.w);
            Assert.True(floor.Roof && floor.Texture);
            Assert.AreEqual(0,floor.GreatFan.width);
            var contact = floor.Texture.GetPixels32();
            var branches = floor.Roof.GetRawTextureData();
            var light = floor.Canopy;
            floor.Prepare(ancient,-1);
            floor.Prepare(here,-1,fold:true);
            Assert.True(contact.SequenceEqual(floor.Texture.GetPixels32()));
            Assert.True(branches.SequenceEqual(floor.Roof.GetRawTextureData()));
            CollectionAssert.AreEqual(light,floor.Canopy);
        }
    }
}
