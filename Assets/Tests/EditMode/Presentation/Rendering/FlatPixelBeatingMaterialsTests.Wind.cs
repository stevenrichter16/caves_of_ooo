using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [Test]
        public void TarSheenFollowsOnlyTheSubmittedStockedNativeSeep()
        {
            Add("Sand");
            var tar=Add("TarSeep");
            var oil=tar.GetPart<LiquidPoolPart>();
            var cell=zone.GetCell(X,Y);
            using var paint=new Paint(world,zone);
            var env=Read(paint.Renderer,"_envSpriteRenderer");
            byte Profile()
            {
                paint.Dirty(X,Y);
                paint.Step();
                return ((Color32[])Read(env,"windArt"))[(Zone.Height-1-Y)*Zone.Width+X].g;
            }
            Assert.AreEqual(15,Profile());
            var image=paint.At(X,Y);
            Assert.AreSame(View().ForegroundTile,image);
            Assert.NotNull(paint.Mark);
            cell.IsVisible=false;
            Assert.AreEqual(0,Profile());
            oil.Volume=0;
            Assert.AreEqual(0,Profile());
            cell.IsVisible=true;
            Assert.AreEqual(0,Profile());
            Assert.NotNull(paint.Mark);
            Assert.AreNotSame(image,paint.At(X,Y));
            oil.Volume=1;
            Assert.AreEqual(15,Profile());
            var traveler=Add("Player");
            Assert.AreEqual(0,Profile());
            Assert.AreSame(traveler,View().Owner);
            Assert.True(zone.RemoveEntity(traveler));
            Assert.AreEqual(15,Profile());
            tar.GetPart<RenderPart>().VisualVariant="other";
            Assert.AreEqual(0,Profile());
            Assert.True(zone.RemoveEntity(tar));
            Assert.AreEqual(0,Profile());
            Assert.False(zone.TileState.HasCoating(X,Y,"oil"));
        }

        [TestCase(2)]
        [TestCase(3)]
        public void NewWindVariantsAreStableAndDoNotRepeatNextDoor(int sets)
        {
            using var art=new BeatingImprint();
            art.Prepare(zone);
            const int size=Zone.Width*Zone.Height;
            int Pick(int x,int y) => sets==2 ? art.RockAt(x,y) : art.BrushAt(x,y);
            var saved=new int[size];
            var heard=new bool[4*sets];
            for(int y=0;y<Zone.Height;y++)
            for(int x=0;x<Zone.Width;x++)
            {
                int pick=Pick(x,y);
                saved[y*Zone.Width+x]=pick;
                heard[pick]=true;
                for(int dx=-1;dx<=1;dx++)
                for(int dy=-1;dy<=1;dy++)
                {
                    if((dx==0 && dy==0) || x+dx<0 || x+dx>=Zone.Width || y+dy<0 || y+dy>=Zone.Height)continue;
                    if (pick==Pick(x+dx,y+dy)) Assert.Fail($"Repeated position {x},{y} at {dx},{dy}");
                }
            }
            Assert.That(heard,Is.All.True);
            var other=manager.GetZone("Overworld.0.16.0");
            art.Prepare(other);
            int changed=0;
            for(int i=0;i<size;i++)
                if(saved[i]!=Pick(i%Zone.Width,i/Zone.Width)) changed++;
            Assert.Greater(changed,size/3);
            zone.GetCell(X,Y).IsVisible=false;
            art.Prepare(zone);
            for(int i=size-1;i>=0;i--)
                Assert.AreEqual(saved[i],Pick(i%Zone.Width,i/Zone.Width));
        }
    }
}
