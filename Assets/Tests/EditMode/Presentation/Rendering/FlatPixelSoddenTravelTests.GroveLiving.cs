using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [Test]
        public void GroveSoilHoldsStillAcrossStepsAndYieldsToWaterAndFog()
        {
            zone=Attach("Overworld.6.5.0");
            Add("Grass");
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=Read(paint.Renderer,"_envSpriteRenderer");
            var relief=(PeatWorksRelief)Read(env,"_peatWorks");
            var plate=relief.FloorPrint.Texture;
            Assert.IsInstanceOf<ForestFloorTile>(paint.GroundAt(X,Y));
            Assert.AreEqual(16*Zone.Width,plate.width);
            Assert.AreEqual(24*Zone.Height,plate.height);
            Assert.AreEqual(FilterMode.Point,plate.filterMode);
            var version=plate.updateCount;
            const int slot=(Zone.Height-1-Y)*Zone.Width+X;
            byte Profile()=>((Color32[])Read(env,"windArt"))[slot].r;
            Assert.AreEqual(17,Profile(),"Moving grass above registered duff");
            paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(plate,relief.FloorPrint.Texture);
            Assert.AreEqual(version,plate.updateCount);
            zone.TileState.WriteCoating(X,Y,"water",ZoneTileState.Permanent);
            paint.Dirty(X,Y);paint.Step();
            Assert.Less(Profile(),16);
            zone.GetCell(X,Y).IsVisible=false;
            paint.Dirty(X,Y);paint.Step();
            Assert.Zero(Profile());
            Assert.AreEqual(version,plate.updateCount);
        }

        [TestCase("Bedroll")]
        [TestCase("WaysiteNoteGatherer1")]
        [TestCase("WaysiteNoteGatherer2")]
        public void GroveCampUsesTheSameObjectForInspectionAndPickup(string blueprint)
        {
            zone=Attach("Overworld.5.0.0");
            Add("Grass");
            var thing=Add(blueprint);
            using var paint=new Paint(world,zone);
            paint.Step();
            var relief=(PeatWorksRelief)Read(Read(paint.Renderer,"_envSpriteRenderer"),"_peatWorks");
            var body=paint.At(X,Y);
            Assert.NotNull(body);
            Assert.AreSame(body.sprite,relief.ResidentPortrait(zone,thing,X,Y,world));
            Assert.True(zone.RemoveEntity(thing));
            paint.Dirty(X,Y); paint.Step();
            Assert.AreNotSame(body,paint.At(X,Y));
            Assert.IsNull(relief.ResidentPortrait(zone,thing,X,Y,world));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void GroveElderPlacementUsesBankClearanceAndIgnoresLooseBaskets(bool bank)
        {
            zone=Attach("Overworld.5.0.0");
            var tree=Add("Tree",6,9);
            Add("WovenBasket",6,8);
            if (bank)
            {
                var layout=new UpperLevelLayout();
                Assert.True(layout.TryAddSurface(8,8,UpperSupport.Solid));
                Assert.True(layout.TryAddStair(8,9,8,8));
                Assert.True(zone.TryInstallUpperLevel(layout));
            }
            using var paint=new Paint(world,zone);
            paint.Step();
            var relief=(PeatWorksRelief)Read(Read(paint.Renderer,"_envSpriteRenderer"),"_peatWorks");
            Assert.AreEqual(!bank,relief.HasElderSite);
            Assert.Contains(tree,zone.GetCell(6,9).Objects);
        }

        [Test]
        public void GroveSpringCanopiesDifferButNeverPutShadowInFog()
        {
            using var soil=new GroveImprint();
            var reference=GrovelandsCompositionPlan.Create("Overworld.6.3.0",65);
            soil.Prepare(reference,-1);
            byte At(int dx)=>soil.Canopy[(Zone.Height-1-reference.FocalY)*Zone.Width+reference.FocalX+dx];
            Assert.Greater(At(-8),At(2));
            var previous=soil.Canopy;
            reference=GrovelandsCompositionPlan.Create("Overworld.6.4.0",65);
            soil.Prepare(reference,-1);
            Assert.AreNotSame(previous,soil.Canopy);
            Assert.Less(At(-8),80);
            reference=GrovelandsCompositionPlan.Create("Overworld.6.5.0",65);
            soil.Prepare(reference,-1);
            Assert.Greater(At(12),At(1)+100);
            zone=Attach(reference.ZoneID);
            zone.GetCell(reference.FocalX+12,reference.FocalY).IsVisible=false;
            using var paint=new Paint(world,zone);
            paint.Step();
            var sky=paint.Renderer.transform.Find("Passing sky").GetComponent<SpriteRenderer>();
            var depth=(Texture2D)sky.sharedMaterial.GetTexture("_GroveDepth");
            Assert.AreEqual(default(Color32),(Color32)depth.GetPixel(reference.FocalX+12,Zone.Height-1-reference.FocalY));
        }
    }
}
