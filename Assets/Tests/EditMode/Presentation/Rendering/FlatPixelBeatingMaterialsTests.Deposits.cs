using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [TestCase(65)]
        [TestCase(777)]
        [TestCase(-999)]
        public void DryBankEmphasisAlternatesAcrossTheRegion(int seed)
        {
            for(int y=13;y<=19;y++)
            for(int x=0;x<20;x++)
            {
                int k=BeatingImprint.DepositAt(x,y,seed);
                Assert.That(k,Is.InRange(0,2));
                Assert.AreNotEqual(k,BeatingImprint.DepositAt(x+1,y,seed));
                Assert.AreNotEqual(k,BeatingImprint.DepositAt(x,y+1,seed));
            }
        }

        [Test]
        public void SaltAndSandMeetAtOppositeEndsOfTheSameCrossing()
        {
            using var art=new BeatingImprint();
            art.Prepare(Attach("Overworld.18.14.0"));
            var pan=art.Texture.GetPixels32();
            art.Prepare(Attach("Overworld.19.14.0"));
            var sand=art.Texture.GetPixels32();
            int width=art.Texture.width, pairs=0;
            for(int y=120;y<art.Texture.height-120;y++)
            {
                var west=pan[(y+1)*width-1];
                var east=sand[y*width];
                // A trail, facet or crystal can interrupt either side.
                if(west.a>=32 || east.a>=32) continue;
                Assert.AreEqual(west.a,east.a);
                Assert.Less(west.b,east.b);
                pairs++;
            }
            Assert.Greater(pairs,80);
        }

        [Test]
        public void BasinReflectionIsClearedWhenLeavingTheLens()
        {
            using var art=new BeatingImprint();
            art.Prepare(Attach("Overworld.16.14.0"));
            var reflected=art.Reflection;
            Assert.Positive(reflected.z);
            art.Prepare(Attach("Overworld.17.14.0"));
            Assert.AreEqual(Vector4.zero,art.Reflection);
            art.Prepare(Attach("Overworld.16.14.0"));
            Assert.AreEqual(reflected,art.Reflection);
            art.Prepare(new Zone("Overworld.16.14.0"));
            Assert.AreEqual(Vector4.zero,art.Reflection);
        }

        [TestCase("Overworld.16.14.0")]
        [TestCase("Overworld.17.13.0")]
        [TestCase("Overworld.19.12.0")]
        [TestCase("Overworld.18.14.0")]
        [TestCase("Overworld.17.14.0")]
        public void AncientDepositsIgnoreLiveOccupantsAndSight(string id)
        {
            zone=Attach(id);
            using var art=new BeatingImprint();
            art.Prepare(zone);
            var plate=art.Texture;
            Assert.AreEqual(FilterMode.Point,plate.filterMode);
            var colors=plate.GetPixels32();
            zone.GetCell(X,Y).IsVisible=false;
            var pool=Add("BrinePool",X+1,Y);
            pool.GetPart<LiquidPoolPart>().Volume=0;
            zone.GetCell(X+1,Y).IsVisible=false;
            art.Prepare(zone);
            Assert.AreSame(plate,art.Texture);
            var check=plate.GetPixels32();
            int terrace=0;
            for(int i=0;i<check.Length;i++)
            {
                if(!colors[i].Equals(check[i]))Assert.Fail($"A hidden occupant changed the plate at {i}");
                if(check[i].r==0x93 && check[i].g==0xa1 && check[i].b==0xac)terrace++;
            }
            if(id=="Overworld.16.14.0") Assert.Greater(terrace,10000);
            if(id=="Overworld.19.12.0") Assert.Zero(terrace);
        }
    }
}
