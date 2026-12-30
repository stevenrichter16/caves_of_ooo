using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [TestCase(0,-1)]
        [TestCase(1,1)]
        [TestCase(2,-1)]
        [TestCase(3,1)]
        public void SurvivingCourseHasRoomScaleRegistration(int style,int wind)
        {
            var page=new BeatingForms(15*16,8*24);
            for(int w=11*16;w<=15*16;w+=16)
            for(int h=6*24;h<=8*24;h+=24)
            {
                bool reverse=(w/16+h/24)%2==0;
                var individual=new BeatingForms(w,h);
                individual.Court(w,h,style,765421u,reverse,wind);
                page.Court(w,h,style,765421u,reverse,wind);
                int seams=0;
                for(int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                {
                    int q=page.Pixels[y*15*16+x];
                    if(q!=individual.Pixels[y*w+x]) Assert.Fail($"Stale tile at {x},{y} for room {w} by {h}");
                    if(q==0) continue;
                    if(q>>24 is <1 or >31) Assert.Fail("Pigment could select the wrong material.");
                    if(x>0 && x%16==0 && page.Pixels[y*15*16+x-1]==q) seams++;
                }
                Assert.Greater(seams,h,"Courses should cross cell joins.");
            }
        }

        [TestCase("Overworld.19.12.0")]
        [TestCase("Overworld.16.17.0")]
        [TestCase("Overworld.6.18.0")]
        public void OnlyAnOriginalCourtAdmitsTheSharedFloorDrawing(string id)
        {
            zone=Attach(id);
            using var art=new BeatingImprint();
            art.Prepare(zone);
            var registration=art.Texture;
            var plan=BeatingCompositionPlan.Create(id,65);
            var original=registration.GetPixels32();
            var counts=new int[plan.RuinCount];
            for(int i=0;i<original.Length;i++)
            {
                if(original[i].a/32!=3) continue;
                int x=i%registration.width/16, y=Zone.Height-1-i/registration.width/24;
                int lot=0;
                while(lot<plan.RuinCount && !plan.GetRuin(lot).Contains(x,y)) lot++;
                if(lot==plan.RuinCount) Assert.Fail($"Glaze outside the room at {x},{y}");
                counts[lot]++;
            }
            Assert.AreEqual(3,counts.Length);
            foreach(int n in counts) Assert.Greater(n,1000);
            var court=plan.GetRuin(0);
            zone.GetCell(court.X+1,court.Y+1).IsVisible=false;
            Add("Sand",court.X+2,court.Y+2);
            art.Prepare(zone);
            Assert.AreSame(registration,art.Texture);
            var other=registration.GetPixels32();
            for(int i=0;i<original.Length;i++)
                if(!original[i].Equals(other[i])) Assert.Fail("A live change altered buried work.");
            zone=Attach("Overworld.19.13.0");
            art.Prepare(zone);
            Assert.AreSame(registration,art.Texture);
            foreach(Color32 color in registration.GetPixels32())
                if(color.a/32==3) Assert.Fail("A course leaked to another formation.");
        }
    }
}
