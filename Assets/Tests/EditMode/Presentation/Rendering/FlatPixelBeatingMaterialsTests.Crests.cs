using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [TestCase("Overworld.19.14.0")]
        [TestCase("Overworld.0.14.0")]
        [TestCase("Overworld.10.17.0")]
        [TestCase("Overworld.7.19.0")]
        public void DuneFoldOnlyReachesPlannedCrestsAndSurvivesPartialDisclosure(string id)
        {
            zone=Attach(id);
            var plan=BeatingCompositionPlan.Create(id,manager.WorldSeed);
            using var art=new BeatingImprint();
            art.Prepare(zone);
            var sheet=art.Texture;
            Assert.AreEqual(FilterMode.Point,sheet.filterMode);
            var colors=sheet.GetPixels32();
            int hit=0,lead=0,tuck=0;
            for(int y=0;y<sheet.height;y++)
            for(int x=0;x<sheet.width;x++)
            {
                var c=colors[(sheet.height-1-y)*sheet.width+x];
                if(c.a<224)continue;
                hit++;
                if(c.g<135)tuck++;
                if(c.g>218)lead++;
                if(plan.ObjectAt(x/16,y/24)!="DuneCrest")Assert.Fail($"False fold {x/16},{y/24}");
            }
            // Smoothing cannot make an isolated nub of solid sand disappear.
            for(int j=0;j<Zone.Height;j++)
            for(int i=0;i<Zone.Width;i++)
            {
                if(plan.ObjectAt(i,j)!="DuneCrest")continue;
                var foot=colors[(sheet.height-1-j*24-12)*sheet.width+i*16+8];
                Assert.GreaterOrEqual(foot.a,238,"Lost the visible body at "+i+","+j);
            }
            Assert.Greater(hit,12000);
            Assert.Greater(lead,400);
            Assert.Greater(tuck,300);
            zone.GetCell(X,Y).IsVisible=false;
            Add("Sand",X+1,Y);
            art.Prepare(zone);
            Assert.AreSame(sheet,art.Texture);
            var recollect=sheet.GetPixels32();
            for(int i=0;i<colors.Length;i++)
                if(!colors[i].Equals(recollect[i])) Assert.Fail("Visibility or activity changed the style field.");
            art.Prepare(Attach("Overworld.17.14.0"));
            foreach(var c in art.Texture.GetPixels32()) if(c.a>=224)Assert.Fail("Crest carried into Firebreak.");
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void WindFoldHasAnUnbrokenRidgeAtGameScale(int family)
        {
            int last=-1, reversals=0, direction=0;
            for(int x=0;x<280;x++)
            {
                var fold=new BeatingForms.SandFold(x,0,279,0,96,family,1);
                int y=0;
                while(y<96 && fold.InkAt(y,out _)!=0xffefbc)y++;
                Assert.Less(y,96);
                if(last>=0)
                {
                    int d=y-last;
                    Assert.LessOrEqual(System.Math.Abs(d),1);
                    if(d*direction<0)reversals++;
                    if(d!=0)direction=d;
                }
                last=y;
            }
            Assert.LessOrEqual(reversals,4);
        }

        [Test]
        public void OnlyVisibleNativeCrestsSampleTheDuneField()
        {
            zone=Attach("Overworld.19.14.0");
            Add("Sand",X,Y);
            Add("Sand",X,Y+1);
            var high=Add("DuneCrest",X,Y);
            var foot=Add("DuneCrest",X,Y+1);
            using var paint=new Paint(world,zone);
            void Step()
            {
                paint.Dirty(X,Y);
                paint.Dirty(X,Y+1);
                paint.Step();
            }
            Step();
            Assert.IsTrue(paint.At(X,Y) is DuneFaceTile { HasLip:false });
            Assert.IsTrue(paint.At(X,Y+1) is DuneFaceTile { HasLip:true });
            var before=paint.At(X,Y+1);
            zone.GetCell(X,Y+1).IsVisible=false;
            Step();
            Assert.IsFalse(paint.At(X,Y+1) is DuneFaceTile);
            Assert.IsTrue(paint.At(X,Y) is DuneFaceTile { HasLip:true });
            zone.GetCell(X,Y+1).IsVisible=true;
            Step();
            Assert.AreSame(before,paint.At(X,Y+1));
            high.GetPart<RenderPart>().VisualID="replacement";
            Step();
            Assert.IsFalse(paint.At(X,Y) is DuneFaceTile);
            Assert.True(zone.RemoveEntity(foot));
            Step();
            Assert.IsFalse(paint.At(X,Y+1) is DuneFaceTile);
        }
    }
}
