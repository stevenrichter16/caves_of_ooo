using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [TestCase("Overworld.19.14.0",45,18,true)]
        [TestCase("Overworld.19.13.0",41,5,true)]
        [TestCase("Overworld.2.15.0",46,17,true)]
        [TestCase("Overworld.14.19.0",42,14,false)]
        public void ClothAndPalmsOnlyPartForDisclosedFeet(string id,int x,int y,bool high)
        {
            var previous=ArchwayArt.PlatformSetting;
            try
            {
                ArchwayArt.PlatformSetting=PlatformArtMode.Original;
                zone=manager.GetZone(id);
                manager.SetActiveZone(zone);
                Reveal(zone);
                var level=high ? WalkLevel.Upper : WalkLevel.Ground;
                var site=zone.GetCell(x,y,level);
                Assert.NotNull(site,id);
                site.Explored=site.IsVisible=true;
                var traveler=content.Factory.CreateEntity("Player");
                Assert.True(zone.AddEntity(traveler,x,y,level));

                using var paint=new Paint(world,zone);
                paint.Step();
                var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
                env.ObserveWind(zone,Vector2.right,false,65,2f);
                env.WindFrame(2f);
                var surface=(Material)(high ? Read(env,"groveBank") : Read(Read(env,"vergeWind"),"material"));
                Assert.True(surface);
                Vector2 At()
                {
                    env.FocusGrove(zone,traveler,null);
                    var pos=surface.GetVector("_Feet");
                    if(high)
                    {
                        Assert.Less(pos.x,0,"No cutaway in the bank below");
                        return new Vector2(pos.z,pos.w);
                    }
                    return (Vector2)pos;
                }
                var mark=new Vector2(x*16+8,(Zone.Height-1-y)*24+ArchwayArt.FootHeight(site));
                Assert.AreEqual(mark,At());
                var mask=(Texture2D)Read(env,"windMask");
                uint uploads=mask.updateCount;
                site.IsVisible=false;
                Assert.Less(At().x,0);
                site.IsVisible=true;
                Assert.AreEqual(mark,At());
                Assert.True(zone.RemoveEntity(traveler));
                Assert.Less(At().x,0);
                env.WindFrame(3f);
                env.WindFrame(6f);
                Assert.AreEqual(uploads,mask.updateCount,"Local clearance never reloads a page.");
            }
            finally { ArchwayArt.PlatformSetting=previous; }
        }
    }
}
