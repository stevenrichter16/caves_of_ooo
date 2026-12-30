using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void EveryWallJoinKeepsSolidCornersAndHasOneFoot(bool stone)
        {
            var art=new BeatingForms();
            for(int mask=0;mask<16;mask++)
            for(int k=0;k<4;k++)
            {
                art.Ashlar(mask,k,stone);
                for(int i=0;i<384;i++)
                {
                    bool disclosed=(mask&1)!=0 || i>=32;
                    if(disclosed!=(art.Pixels[i]!=0))Assert.Fail($"Footprint {mask}:{k} at {i}");
                }
                for(int y=3;y<23;y++)
                {
                    if((mask&8)==0) Assert.AreEqual(art.Pixels[16*4],art.Pixels[16*y]);
                    if((mask&2)==0) Assert.AreEqual(art.Pixels[16*4+15],art.Pixels[16*y+15]);
                }
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void SideDoorUsesTheSavedAxisAndOnlyTheCurrentDisclosedState(int turns)
        {
            zone=Attach("Overworld.6.18.0");
            bool across=(turns&1)!=0;
            int ax=across?1:0,ay=across?0:1;
            int x=X+ax,y=Y+ay;
            var actor=Add("Player");
            var door=Add("VillageDoor",x,y);
            var leaf=door.GetPart<DoorPart>();
            leaf.QuarterTurns=turns;
            using var paint=new Paint(world,zone);
            paint.Renderer.PlayerEntity=actor;
            paint.Renderer.FovRadius=6;
            Assert.True(leaf.TrySetOpen(actor,zone,false));
            paint.Step();
            var closed=paint.At(x,y);
            Assert.NotNull(closed);
            Assert.AreEqual("The Beating",closed.sprite.texture.name);
            Assert.False(zone.GetCell(x+ax,y+ay).IsVisible);
            Assert.AreEqual(FilterMode.Point,closed.sprite.texture.filterMode);
            Assert.AreEqual(new Vector2(16,24),closed.sprite.rect.size);
            Assert.AreEqual(new Vector2(8,12),closed.sprite.pivot);
            Assert.LessOrEqual(closed.sprite.rect.yMax,closed.sprite.texture.height);
            Assert.True(leaf.TrySetOpen(actor,zone,true));
            paint.Step();
            var opened=paint.At(x,y);
            Assert.NotNull(opened);
            Assert.AreNotSame(closed,opened);
            Assert.AreSame(closed.sprite.texture,opened.sprite.texture);
            Assert.AreEqual(closed.sprite.rect.x+16,opened.sprite.rect.x);
            Assert.True(zone.GetCell(x+ax,y+ay).IsVisible);
            Assert.True(leaf.TrySetOpen(actor,zone,false));
            paint.Step();
            Assert.AreSame(closed,paint.At(x,y));
            door.GetPart<RenderPart>().VisualVariant="local-design";
            paint.Dirty(x,y);paint.Step();
            Assert.AreNotSame(closed,paint.At(x,y));
        }
    }
}
