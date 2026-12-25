using CavesOfOoo.Core;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("Bank",true)] [TestCase("Spine",false)]
        [TestCase("Wall",true)] [TestCase("Wall",false)]
        [TestCase("CutStone",true)] [TestCase("CutStone",false)]
        [TestCase("Rim",true)] [TestCase("Rim",false)]
        public void JoinedSurfaceEdgesAgreeAtBothLightLevels(string name,bool horizontal)
        {
            LedgerPlot();
            Add("Floor");
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=Read(paint.Renderer,"_envSpriteRenderer");
            var pixels=(Color32[])Read(Read(Read(env,"_peatWorks"),"atlas"),"endpoints");
            bool strip=name=="Bank" || name=="Spine";
            int count=name=="Bank"?MarshIndex("Rush")-MarshIndex("Bank"):name is "Wall" or "Spine"?8:4;
            int start=MarshIndex(name);
            int width = MarshIndex("Width");
            int Offset(int f,int u,int v) => MarshOffset(width, f, u, v);
            for(int i=0;i<count;i++)
            for(int j=0;j<count;j++)
            {
                if(strip && j!=(i+1)%count) continue;
                int a=start+(strip ? i : i*16+(horizontal?10:5));
                int b=start+(strip ? j : j*16+(horizontal?10:5));
                for(int p=0;p<(horizontal?24:16);p++)
                {
                    int u=Offset(a,horizontal?15:p,horizontal?p:23);
                    int v=Offset(b,horizontal?0:p,horizontal?p:0);
                    Assert.AreEqual(pixels[u],pixels[v],$"{name} {i}/{j}, sample {p}");
                    Assert.AreEqual(pixels[u+pixels.Length/2],pixels[v+pixels.Length/2],"night");
                }
            }
        }

        [TestCase(-1)] [TestCase(1)]
        public void JoinedDeckRetainsItsGrainAtTheLimitOfSight(int dy)
        {
            LedgerPlot();
            for (int x=X-1;x<=X+1;x++) { Add("Floor",x,Y);Add("Duckboard",x,Y); }
            Add("Floor",X,Y+dy);
            var edge=zone.GetCell(X,Y+dy);
            edge.Explored=true;
            using var paint=new Paint(world,zone);
            paint.Step();
            var narrow=paint.At(X,Y);
            edge.IsVisible=false;
            var board=Add("Duckboard",X,Y+dy);
            paint.Dirty(X,Y+dy);paint.Step();
            Assert.AreSame(narrow,paint.At(X,Y),"unseen construction");
            edge.IsVisible=true;
            paint.Dirty(X,Y+dy);paint.Step();
            var exposed=paint.At(X,Y);
            Assert.AreNotSame(narrow,exposed);
            edge.IsVisible=false;
            paint.Dirty(X,Y+dy);paint.Step();
            var capped=paint.At(X,Y);
            Assert.AreNotSame(narrow,capped,"the last visible strip turned sideways");
            Assert.AreNotSame(exposed,capped,"the live run must still end at sight");
            Assert.True(zone.RemoveEntity(board));
            paint.Dirty(X,Y+dy);paint.Step();
            Assert.AreSame(capped,paint.At(X,Y),"unseen removal");
            edge.IsVisible=true;
            paint.Dirty(X,Y+dy);paint.Step();
            Assert.AreSame(narrow,paint.At(X,Y));
        }

        [Test] public void JoinedHorizontalWalkHasStaggeredPlanks()
        {
            LedgerPlot();
            for(int i=0;i<9;i++){Add("Floor",X+i,Y);Add("Duckboard",X+i,Y);}
            using var paint=new Paint(world,zone);
            paint.Step();
            var seen=new System.Collections.Generic.HashSet<int>();
            for(int i=1;i<8;i++) seen.Add(MarshFrame(paint.At(X+i,Y)));
            Assert.GreaterOrEqual(seen.Count,4);
        }
    }
}
