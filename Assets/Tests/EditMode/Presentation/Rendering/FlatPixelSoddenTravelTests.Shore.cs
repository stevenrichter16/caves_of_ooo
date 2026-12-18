using NUnit.Framework;
using UnityEngine;
using CavesOfOoo.Rendering;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("Mire")] [TestCase("Backwater")] [TestCase("Bog")] [TestCase("Salt")]
        public void ShallowShoreHasWaterNearEachOpenEdgeAtBothLightLevels(string family)
        {
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var atlas=Read(Read(env,"_peatWorks"),"atlas");
            var pixels=(Color32[])Read(atlas,"endpoints");
            int width=MarshIndex("Width"), columns=MarshIndex("Columns");
            int variants=family=="Mire"?MarshIndex("WaterPatterns"):family=="Backwater"?4:1;
            int start=MarshIndex(family)+(family is "Salt" or "Bog" ? 32 : 0);
            for (int light=0;light<2;light++)
            for (int v=0;v<variants;v++)
            for (int mask=0;mask<16;mask++)
            {
                // Still water records banks. Mire, salt and bog record joins.
                int frame=start+light*MarshIndex("Count")+v*16+(family=="Backwater"?15-mask:mask);
                Color32 At(int x,int y) => pixels[(frame/columns*24+23-y)*width+frame%columns*16+x];
                bool Wet(Color32 c) => family=="Backwater" ? c.b>c.r+30 && c.b+8>=c.g
                    : family=="Salt" ? c.b>=90 && c.b>c.r
                    : c.b>c.r+12 && c.g>c.r+8;
                for(int edge=1;edge<16;edge*=2)
                {
                    int inset=(edge&mask)!=0?0:family is "Salt" or "Bog"?4:family=="Mire"?3:2;
                    int wet=0;
                    for(int i=0;i<6;i++)
                    {
                        Color32 c=edge==1?At(5+i,inset):edge==4?At(5+i,23-inset)
                            :edge==2?At(15-inset,9+i):At(inset,9+i);
                        if(Wet(c)) wet++;
                    }
                    Assert.GreaterOrEqual(wet,3,$"{family} light {light} variant {v} mask {mask} edge {edge}");
                }
            }
        }
    }
}
