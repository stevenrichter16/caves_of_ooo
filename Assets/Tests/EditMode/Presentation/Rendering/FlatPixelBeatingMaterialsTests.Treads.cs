using System;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        // The uploaded deck sheet is released on purpose. Exercise the same
        // painter with a private slot, without retaining any GPU readback.
        [TestCase("Overworld.19.14.0",41,21,0xe4995e)]
        [TestCase("Overworld.18.14.0",15,15,0xd5a290)]
        [TestCase("Overworld.16.14.0",24,15,0xc89687)]
        [TestCase("Overworld.17.14.0",26,19,0xe8965f)]
        public void WornStoneFollowsOnlyStairHeadsAndIgnoresSight(string id,int x,int y,int worn)
        {
            var site=manager.GetZone(id);
            var plan=site.UpperLayout;
            Assert.True(plan.TryStair(x,y,out var bottom));
            Assert.AreEqual(y,bottom.y);
            var painter=typeof(ArchwayArt).GetNestedType("Painter",BindingFlags.NonPublic);
            var paint=painter.GetMethod("DesertFloor",I);
            int stride=(int)typeof(ArchwayArt).GetField("Stride",S).GetRawConstantValue();
            Color32[] Render(int col,int row)
            {
                var pixels=new Color32[48*stride];
                var slot=Activator.CreateInstance(painter,I,null,new object[]{pixels,0,48},null);
                paint.Invoke(slot,new object[]{site,col,row});
                return pixels;
            }

            int landings=0;
            foreach(var entry in plan.Supports)
            {
                if(entry.Value!=UpperSupport.Solid) continue;
                var (col,row)=entry.Key;
                bool cut=plan.TryStair(col,row,out var foot);
                var face=Render(col,row);
                int count=0;
                for(int j=ArchwayArt.Lift;j<ArchwayArt.Lift+24;j++)
                for(int i=0;i<16;i++)
                {
                    var c=face[j*stride+i];
                    if((c.r<<16 | c.g<<8 | c.b)!=worn)continue;
                    Assert.AreEqual(255,c.a);
                    Assert.True(cut);
                    if(foot.y>row) Assert.GreaterOrEqual(j,ArchwayArt.Lift+9);
                    else if(foot.x<col) Assert.GreaterOrEqual(i,7);
                    else Assert.LessOrEqual(i,8);
                    count++;
                }
                if(!cut)continue;
                Assert.Greater(count,0);
                Assert.Less(count,90);
                landings++;
            }
            Assert.AreEqual(plan.StairCount,landings);
            var original=Render(x,y);
            var top=site.GetCell(x,y,WalkLevel.Upper);
            top.IsVisible=!top.IsVisible;
            CollectionAssert.AreEqual(original,Render(x,y));
        }
    }
}
