using System;
using System.Collections.Generic;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public class VergeTests
    {
        const BindingFlags Static=BindingFlags.Static|BindingFlags.NonPublic;
        static Type Art(string name)=>typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering."+name,true);
        static int Number(string name)=>(int)Art("PeatWorksPalette").GetField(name,Static).GetRawConstantValue();

        [TestCase(1)][TestCase(65)][TestCase(777)]
        public void EveryAddressKeepsTheQuietInteriorAndOnlyTheInhabitedSideGetsColor(int seed)
        {
            using var scope=new DensityLootTestScope();
            var manager=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            var type=Art("OverwritVerge");
            var make=type.GetMethod("For",Static);
            var enabled=type.GetMethod("Supports",Static);
            int paper=Number("Scrape"),soil=Number("VergeSoil"),first=Number("VergeCut"),end=Number("VergeSprig");
            int rims=0,blank=0;
            var families=new HashSet<OverwritFormation>();
            for(int wy=9;wy<=14;wy++)
            for(int wx=0;wx<=4;wx++)
            {
                string id=WorldMap.ToZoneID(wx,wy);
                if(!OverwritCompositionPlan.IsWildernessZone(id))continue;
                var plan=OverwritCompositionPlan.Create(id,seed);
                var zone=manager.GetZone(id);
                Assert.False((bool)enabled.Invoke(null,new object[]{new Zone(id)}));
                bool active=(bool)enabled.Invoke(null,new object[]{zone});
                Assert.AreEqual(plan.Role==OverwritRole.Rim,active,id);
                if(!active){blank++;continue;}
                families.Add(plan.Formation);
                rims++;
                var profile=make.Invoke(null,new object[]{zone});
                var floor=(Func<int,int,int>)type.GetMethod("Floor",BindingFlags.Instance|BindingFlags.NonPublic)
                    .CreateDelegate(typeof(Func<int,int,int>),profile);
                int colored=0,edges=0;
                for(int y=0;y<Zone.Height;y++)
                for(int x=0;x<Zone.Width;x++)
                {
                    int tile=floor(x,y);
                    Assert.That(tile,Is.InRange(paper,end-1));
                    if(tile<soil)continue;
                    Assert.True(plan.IsRim(x,y),id);
                    colored++;
                    if(tile>=first)
                    {
                        edges++;
                        Assert.AreEqual((int)plan.Formation-1,(tile-first)/20);
                        Assert.AreEqual(OverwritCompositionPlan.InwardQuarterTurns(id),((tile-first)%20)/5);
                    }
                }
                Assert.Positive(edges,id);
                Assert.Greater(colored,edges,id);
            }
            Assert.AreEqual(11,rims);Assert.AreEqual(11,blank);Assert.AreEqual(3,families.Count);
        }

        [Test]
        public void TheFaintFloorHasNoHolesAtAnyTimeOfDayAndNeverCreatesACollider()
        {
            var t=Art("PeatWorksPalette");
            var sheet=(IDisposable)Activator.CreateInstance(t,true);
            var get=t.GetMethod("Get",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);
            var light=t.GetMethod("SetLight",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);
            var local=t.GetMethod("LocalFrame",Static);
            int a=Number("Scrape"),b=Number("VergeSprig");
            var pixels=(Color32[])t.GetField("endpoints",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(sheet);
            int stride=Number("Width"),columns=Number("Columns");
            Tile first=null;
            try
            {
                foreach(int page in new[]{0,Number("Count")})
                for(int i=a+page;i<b+page;i++)
                for(int v=0;v<24;v++)
                for(int u=0;u<16;u++)
                    if(pixels[(i/columns*24+v)*stride+i%columns*16+u].a!=255)Assert.Fail($"Hole in floor {i} at {u},{v}");
                foreach(int phase in new[]{0,1,(int)Art("PeatWorksRelief").GetField("DuskSteps",Static).GetRawConstantValue()})
                {
                    light.Invoke(sheet,new object[]{phase});
                    for(int i=a;i<Number("VergeEnd");i++)
                    {
                        var tile=(Tile)get.Invoke(sheet,new object[]{i});
                        if(first==null)first=tile;
                        Assert.AreEqual(Tile.ColliderType.None,tile.colliderType);
                        Assert.AreEqual(new Vector2(16,24),tile.sprite.rect.size);
                        Assert.AreEqual(i,local.Invoke(null,new object[]{tile.sprite.rect}));
                        Assert.AreSame(tile,get.Invoke(sheet,new object[]{i}));
                    }
                }
            }
            finally { sheet.Dispose(); }
            Assert.True(first==null);
        }
    }
}
