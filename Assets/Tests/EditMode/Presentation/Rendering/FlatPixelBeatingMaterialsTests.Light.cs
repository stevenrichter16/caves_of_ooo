using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [Test]
        public void PassingLightSharesOnePointMapAndCleansUpAfterTheCrossing()
        {
            Add("Sand");
            Add("Campfire");
            using var paint=new Paint(world,zone);
            paint.Step();
            var sky=paint.Renderer.transform.Find("Passing sky").GetComponent<SpriteRenderer>();
            var sun=sky.transform.Find("Open sunlight").GetComponent<SpriteRenderer>();
            Assert.True(sun.enabled);
            Assert.AreSame(sky.sprite,sun.sprite);
            Assert.AreSame(sky.sharedMaterial.GetTexture("_Grain"),sun.sharedMaterial.GetTexture("_Grain"));
            var mask=sky.sprite.texture;
            Assert.AreEqual(FilterMode.Point,mask.filterMode);
            var air=(RegionalAtmosphere)Read(paint.Renderer,"_atmosphere");
            Color32 Cell()=>mask.GetPixel(X,Zone.Height-1-Y);
            Assert.Positive(Cell().b);
            air.Present(zone,3010,1,true);
            var count=mask.updateCount;
            var light=sun.sharedMaterial.GetVector("_OpenLight");
            air.Present(zone,3010,3,false);
            Assert.AreEqual(count,mask.updateCount);
            Assert.AreNotEqual(light,sun.sharedMaterial.GetVector("_OpenLight"));
            air.Present(zone,9010,4,true);
            Assert.AreEqual(1f,sun.sharedMaterial.GetVector("_OpenLight").w);
            Assert.AreEqual(count,mask.updateCount);
            zone.GetCell(X,Y).IsVisible=false;
            air.Present(zone,9010,5,true);
            Assert.AreEqual(default(Color32),Cell());
            air.Suspend();
            Assert.False(sun.enabled);
            zone.GetCell(X,Y).IsVisible=true;
            air.Present(zone,3010,6,true);
            Assert.True(sun.enabled);
            Assert.Positive(Cell().b);
            var grove=Attach("Overworld.0.5.0");
            paint.Renderer.SetZone(grove);
            paint.Step();
            Assert.False(sun.enabled);
            Assert.AreEqual(FilterMode.Bilinear,mask.filterMode);
        }

        [Test]
        public void RaisedLightChecksSightOnEachLevelAtActualCoveredCells()
        {
            zone=manager.GetZone("Overworld.19.14.0");
            manager.SetActiveZone(zone);
            Reveal(zone);
            foreach (var top in zone.UpperCells) top.Explored=top.IsVisible=true;
            var ground=zone.GetCell(46,18);
            var deck=zone.GetCell(46,18,WalkLevel.Upper);
            Assert.NotNull(deck);
            Assert.True(ShadePart.Covers(zone,deck));
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var bank=env.DesertMasonry(zone);
            Assert.IsNotNull(bank);
            var sky=paint.Renderer.transform.Find("Passing sky").GetComponent<SpriteRenderer>();
            var sun=sky.transform.Find("Open sunlight").GetComponent<SpriteRenderer>();
            Assert.AreSame(sky.sprite.texture,bank.GetTexture("_OpenAir"));
            Assert.AreEqual(sun.sharedMaterial.GetVector("_OpenLight"),bank.GetVector("_OpenLight"));
            Color32 Cover()=>sky.sprite.texture.GetPixel(46,Zone.Height-1-18);
            Assert.AreEqual(160,Cover().r);
            Assert.Zero(Cover().a);
            foreach(var target in new[]{deck,ground})
            {
                target.IsVisible=false;
                paint.Dirty(46,18);
                paint.Step();
                Assert.AreEqual(default(Color32),Cover());
                target.IsVisible=true;
                paint.Dirty(46,18);
                paint.Step();
                Assert.AreEqual(160,Cover().r);
                Assert.Zero(Cover().a);
            }
            var air=(RegionalAtmosphere)Read(paint.Renderer,"_atmosphere");
            air.Suspend();
            Assert.Negative(bank.GetVector("_OpenLight").w);
        }
    }
}
