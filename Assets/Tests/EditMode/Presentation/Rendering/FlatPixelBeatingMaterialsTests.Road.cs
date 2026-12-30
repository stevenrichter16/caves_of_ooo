using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [TestCase("Overworld.19.13.0",65)]
        [TestCase("Overworld.14.14.0",65)]
        [TestCase("Overworld.10.18.0",65)]
        [TestCase("Overworld.4.17.0",65)]
        [TestCase("Overworld.2.15.0",65)]
        [TestCase("Overworld.1.18.0",777)]
        [TestCase("Overworld.6.19.0",38)]
        [TestCase("Overworld.19.13.0",38)]
        public void FreightWearFollowsTheOriginalRoadInEitherDirection(string id,int seed)
        {
            if(seed!=65) manager=OverworldZoneManager.CreateDetached(content.Factory,seed,true);
            zone=Attach(id);
            using var art=new BeatingImprint();
            art.Prepare(zone);
            var p=BeatingCompositionPlan.Create(id,seed);
            Assert.AreEqual(Formation.CaravanRoad,p.Formation);
            var texture=art.Texture;
            Assert.NotNull(texture);
            Assert.AreEqual(FilterMode.Point,texture.filterMode);
            var pixels=texture.GetPixels32();
            int w=texture.width,h=texture.height;
            var worn=new int[p.RoadEastWest ? w : h];
            for(int i=0;i<pixels.Length;i++)
            {
                if(pixels[i].a/32!=2) continue;
                int x=i%w, y=h-1-i/w;
                if (!p.IsRoad(x/16,y/24) || !art.OnRoad(x/16,y/24))
                    Assert.Fail($"Wear outside the actual lane at {x},{y}.");
                if (pixels[i].g<120 && (pixels[i].a&31)>3) worn[p.RoadEastWest?x:y]++;
            }
            for(int i=0;i<worn.Length;i++)
                if(worn[i]<2) Assert.Fail($"Both wheel bearings lost at {i}.");
            for(int y=0;y<Zone.Height;y++)
            for(int x=0;x<Zone.Width;x++)
                if(p.IsRoad(x,y)!=art.OnRoad(x,y)) Assert.Fail($"Changed approach at {x},{y}.");
            var changed=zone.GetCell(X,Y);
            changed.IsVisible=false;
            Add("RoadStone",X,Y);
            art.Prepare(Attach("Overworld.19.12.0"));
            Assert.False(art.OnRoad(X,Y));
            manager.SetActiveZone(zone);
            art.Prepare(zone);
            Assert.AreSame(texture,art.Texture);
            var later=texture.GetPixels32();
            for(int i=0;i<pixels.Length;i++)
                if(!pixels[i].Equals(later[i])) Assert.Fail($"Visit order, sight or placement changed ink {i}.");
        }

        [Test]
        public void FreightBaysDifferAcrossSharedEdgesAndOldStoneKeepsItsOwnJoin()
        {
            var a=BeatingImprint.BayOf(10,18,65);
            Assert.AreNotEqual(a,BeatingImprint.BayOf(11,18,65));
            Assert.AreNotEqual(a,BeatingImprint.BayOf(10,19,65));
            zone=Attach("Overworld.19.13.0");
            var paving=Add("RoadStone",40,15);
            var stone=Add("RoadStone",X,Y);
            using var paint=new Paint(world,zone);
            paint.Step();
            var t=paint.GroundAt(40,15);
            Assert.NotNull(t);
            Assert.AreNotSame(t,paint.GroundAt(X,Y));
            Assert.AreEqual(SeenTerrain.Paving,zone.LastSeenTerrain[15*Zone.Width+40]);
            Assert.True(zone.RemoveEntity(paving));
            var loose=Add("Sand",40,15);
            paint.Dirty(40,15);paint.Step();
            Assert.AreNotSame(t,paint.GroundAt(40,15));
            Assert.Zero(loose.GetIntProperty(BeatingPassageBuilder.Surface));
            Assert.AreSame(stone,zone.GetCell(X,Y).Occupants[0]);
        }
    }
}
