using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [Test]
        public void OnlyTwoDistantRuinApproachesExposeOldPaving()
        {
            int count=0;
            for(int y=0;y<20;y++)
            for(int x=0;x<20;x++)
            {
                int index=BeatingImprint.ExposedStreet(x,y);
                if(index<0)continue;
                string id=WorldMap.ToZoneID(x,y);
                Assert.True(BeatingCompositionPlan.IsWildernessZone(id));
                Assert.AreEqual(Formation.RuinField,FormationSelector.For(BiomeType.Beating,id));
                Assert.Less(index,BeatingCompositionPlan.Create(id,65).RuinCount);
                count++;
            }
            Assert.AreEqual(2,count);
        }

        [TestCase("Overworld.19.12.0",65,true)]
        [TestCase("Overworld.6.18.0",65,true)]
        [TestCase("Overworld.7.17.0",65,false)]
        [TestCase("Overworld.19.12.0",777,true)]
        [TestCase("Overworld.6.18.0",314,true)]
        [TestCase("Overworld.16.17.0",314,false)]
        public void WornEarthAndFittedJointsStayOnRealRoads(string id,int seed,bool exposed)
        {
            if(seed!=65)manager=OverworldZoneManager.CreateDetached(content.Factory,seed,true);
            zone=Attach(id);
            using var art=new BeatingImprint();
            art.Prepare(zone);
            var plan=BeatingCompositionPlan.Create(id,seed);
            var pixels=art.Texture.GetPixels32();
            int joints=0,wear=0;
            for(int i=0;i<pixels.Length;i++)
            {
                var mark=pixels[i];
                if(mark.a/32!=2)continue;
                int x=i%art.Texture.width/16,y=Zone.Height-1-i/art.Texture.width/24;
                if(!plan.IsRoad(x,y))Assert.Fail($"Ink crossed a verge at {x},{y}");
                if(mark.r==0x57 && mark.g==0x52 && mark.b==0x5a)joints++;
                wear++;
            }
            Assert.Greater(wear,1000);
            if(exposed)Assert.Greater(joints,50);
            else Assert.Zero(joints);
            for(int y=0;y<Zone.Height;y++)
            for(int x=0;x<Zone.Width;x++)
                if(art.OnRoad(x,y)!=plan.IsRoad(x,y))Assert.Fail($"Wrong street at {x},{y}");
        }

        [Test]
        public void BuriedFootprintIsFixedAcrossDisclosureAndAbsentNextDoor()
        {
            using var art=new BeatingImprint();
            zone=Attach("Overworld.3.17.0");
            art.Prepare(zone);
            var original=art.Texture.GetPixels32();
            int strokes=0;
            foreach(var pixel in original)if(pixel.a/32==7)strokes++;
            Assert.That(strokes,Is.InRange(3000,55000));
            zone.GetCell(34,10).IsVisible=false;
            Add("SandstoneWall",33,12);
            art.Prepare(zone);
            var again=art.Texture.GetPixels32();
            for(int i=0;i<original.Length;i++)
                if(!original[i].Equals(again[i]))Assert.Fail("Live state changed the buried work.");
            zone=Attach("Overworld.3.15.0");
            art.Prepare(zone);
            foreach(var pixel in art.Texture.GetPixels32())
                if(pixel.a/32==7)Assert.Fail("A second crossing inherited the footprint.");
        }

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
