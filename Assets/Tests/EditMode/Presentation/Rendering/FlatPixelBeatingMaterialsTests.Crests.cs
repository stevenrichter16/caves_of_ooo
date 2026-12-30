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
        public void LevelSandCarriesNoCrestOverlay(string id)
        {
            zone=Attach(id);
            using var art=new BeatingImprint();
            art.Prepare(zone);
            var sheet=art.Texture;
            Assert.AreEqual(FilterMode.Point,sheet.filterMode);
            var colors=sheet.GetPixels32();
            foreach (var c in colors)
                if(c.a>=224) Assert.Fail("Raised pigment on flat sand");
            zone.GetCell(X,Y).IsVisible=false;
            Add("Sand",X+1,Y);
            art.Prepare(zone);
            Assert.AreSame(sheet,art.Texture);
            var recollect=sheet.GetPixels32();
            for(int i=0;i<colors.Length;i++)
                if(!colors[i].Equals(recollect[i])) Assert.Fail("Visibility or activity changed the style field.");
        }

        [Test]
        public void LevelSandKeepsSolidFootAndDisclosedJoin()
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
            var joined=paint.At(X,Y);
            var before=paint.At(X,Y+1);
            Assert.IsTrue(high.GetPart<PhysicsPart>().Solid);
            Assert.IsTrue(foot.GetPart<PhysicsPart>().Solid);
            zone.GetCell(X,Y+1).IsVisible=false;
            Step();
            var single=paint.At(X,Y);
            Assert.AreNotSame(joined,single);
            zone.GetCell(X,Y+1).IsVisible=true;
            Step();
            Assert.AreSame(before,paint.At(X,Y+1));
            Assert.AreSame(joined,paint.At(X,Y));
            Assert.True(zone.RemoveEntity(foot));
            Step();
            Assert.AreSame(single,paint.At(X,Y));
            high.GetPart<RenderPart>().VisualID="replacement";
            Step();
            Assert.AreNotSame(single,paint.At(X,Y));
        }
    }
}
