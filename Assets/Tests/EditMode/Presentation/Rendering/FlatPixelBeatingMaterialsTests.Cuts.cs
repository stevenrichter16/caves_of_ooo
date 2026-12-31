using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void ThreeOpenTreadsHaveSeparateNosesAndClearSoleContact(int material)
        {
            int last=0;
            for(int n=0;n<3;n++)
            {
                int x=2+n*5;
                int edge=6+n*6;
                int nose=BeatingForms.CutStone(x,edge,material);
                int under=BeatingForms.CutStone(x,edge-1,material);
                Assert.Greater((nose>>8)&255,215);
                Assert.Less((under>>8)&255,100);
                Assert.AreEqual(6,edge-last);
                last=edge;
                for(int i=-1;i<=1;i++)
                for(int v=0;v<=10;v++)
                    Assert.AreNotEqual(0,BeatingForms.CutStone(x+i,edge+v,material));
            }
            // The visible foot on the low cell is at 18 px. The top moves
            // on to 26. Missing either slot looks like a broken stair.
            Assert.AreNotEqual(0,BeatingForms.CutStone(8,18,material));
            Assert.AreNotEqual(0,BeatingForms.CutStone(14,26,material));
            Assert.Zero(BeatingForms.CutStone(14,32,material));
            for(int x=4;x<=9;x+=5)
            for(int y=6+6*(x/5);y<=16+6*(x/5);y++)
                Assert.AreEqual(BeatingForms.StepInk(material,0),BeatingForms.CutStone(x,y,material),
                    $"Missing joint at {x},{y}");
            for(int x=5;x<=14;x++)
                Assert.Less((BeatingForms.CutStone(x,23,material)>>8)&255,100,"Lost under the bank");
        }

        [TestCase("Overworld.19.14.0",42,21,41)]
        [TestCase("Overworld.0.14.0",43,19,44)]
        [TestCase("Overworld.18.14.0",16,15,15)]
        [TestCase("Overworld.18.14.0",62,15,63)]
        [TestCase("Overworld.16.14.0",23,15,24)]
        [TestCase("Overworld.17.14.0",25,19,26)]
        public void LateralCutsKeepBothLandingsAndAlternateSheets(string id,int x,int y,int end)
        {
            var site=manager.GetZone(id);
            var plan=site.UpperLayout;
            Assert.True(plan.TryStair(x,y,out var landing));
            Assert.AreEqual((end,y),landing);
            Assert.True(plan.TryStair(end,y,out var back));
            Assert.AreEqual((x,y),back);
            var style=ArchwayArt.PlatformSetting;
            try
            {
                ArchwayArt.PlatformSetting=PlatformArtMode.Original;
                using var art=new ArchwayArt(site);
                Assert.True(art.Desert);
                var side=art.Floor[(x,y)].sprite;
                var head=(end>x ? art.WestHead : art.EastHead).sprite;
                Assert.AreSame(side.texture,head.texture);
                Assert.AreNotEqual(side.rect,head.rect);
                Assert.AreEqual(FilterMode.Point,head.texture.filterMode);
                Assert.AreEqual(18,ArchwayArt.FootHeight(site.GetCell(x,y)));
                Assert.AreEqual(26,ArchwayArt.FootHeight(site.GetCell(end,y,WalkLevel.Upper)));
                foreach(var mode in new[]{PlatformArtMode.Native,PlatformArtMode.Polished})
                {
                    ArchwayArt.PlatformSetting=mode;
                    using var preview=new ArchwayArt(site);
                    Assert.False(preview.Desert);
                    Assert.True(preview.Floor.ContainsKey((x,y)));
                    Assert.True(preview.Floor.ContainsKey((end,y)));
                }
            }
            finally { ArchwayArt.PlatformSetting=style; }
        }
    }
}
