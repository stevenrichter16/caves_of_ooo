using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [Test]
        public void WaysideBeddingStaysUnderTheOccupantAndRetiresWithItsOwner()
        {
            Add("Sand");
            var bed=Add("Bedroll");
            var cell=zone.GetCell(X,Y);
            using var p=new Paint(world,zone);
            p.Step();
            var bedding=p.At(X,Y);
            Assert.NotNull(bedding);
            Assert.AreEqual("The Beating",bedding.sprite.texture.name);
            Assert.LessOrEqual(bedding.sprite.rect.yMax,bedding.sprite.texture.height);
            Assert.AreEqual(new Vector2(16,24),bedding.sprite.rect.size);
            Assert.AreEqual(FilterMode.Point,bedding.sprite.texture.filterMode);
            var r=bed.GetPart<RenderPart>();
            r.VisualVariant="custom";p.Dirty(X,Y);p.Step();
            Assert.AreNotSame(bedding,p.At(X,Y));
            r.VisualVariant=null;
            var player=Add("Player");
            p.Dirty(X,Y);p.Step();
            var env=(EnvironmentSpriteRenderer)Read(p.Renderer,"_envSpriteRenderer");
            var tilemap=(Tilemap)Read(env,"_flatGroundDecorationTilemap");
            TileBase Underfoot()=>tilemap.GetTile(new Vector3Int(X,Zone.Height-1-Y,0));
            Assert.AreNotSame(bedding,p.At(X,Y));
            Assert.AreSame(bedding,Underfoot());
            Assert.False(ShadePart.CoversFromAbove(zone,cell));
            Assert.False(ShadePart.Covers(zone,cell));
            Assert.AreSame(player,cell.GetTopVisibleObject());
            r.Visible=false;p.Dirty(X,Y);p.Step();
            Assert.AreNotSame(bedding,Underfoot());
            r.Visible=true;
            cell.IsVisible=false;p.Dirty(X,Y);p.Step();
            Assert.AreNotSame(bedding,Underfoot());
            cell.IsVisible=true;p.Dirty(X,Y);p.Step();
            Assert.AreSame(bedding,Underfoot());
            Assert.True(zone.RemoveEntity(player));p.Dirty(X,Y);p.Step();
            Assert.AreSame(bedding,p.At(X,Y));
            Assert.AreNotSame(bedding,Underfoot());
            Assert.True(zone.RemoveEntity(bed));p.Dirty(X,Y);p.Step();
            Assert.AreNotSame(bedding,p.At(X,Y));
            Assert.AreNotSame(bedding,Underfoot());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WaysideCoolFloorFollowsOnlyTheActualInterior(bool cistern)
        {
            int width=cistern ? 3 : 2;
            for(int i=0;i<width;i++)
            {
                Add("Sand",X+i,Y-1);
                Add(cistern && i==1 ? "Cistern":"SandstoneWall",X+i,Y-1);
                Add("Sand",X+i,Y);
            }
            if(!cistern) Add("Bedroll",X,Y);
            using var p=new Paint(world,zone);
            p.Step();
            var original=new Tile[width];
            for(int i=0;i<width;i++)
            {
                original[i]=p.GroundAt(X+i,Y);
                zone.GetCell(X+i,Y).IsInterior=cistern ? i!=1 : i==1;
                p.Dirty(X+i,Y);
            }
            p.Step();
            for(int i=0;i<width;i++)
            {
                bool cover=ShadePart.CoversFromAbove(zone,zone.GetCell(X+i,Y));
                Assert.AreEqual(cistern ? i!=1 : i==1,cover);
                Assert.AreEqual(cover,p.GroundAt(X+i,Y)!=original[i]);
            }
            int last=X+width-1;
            var cool=p.GroundAt(last,Y);
            Assert.NotNull(cool);
            var wall=zone.GetCell(last,Y-1);
            wall.IsVisible=false;p.Dirty(last,Y-1);p.Step();
            Assert.AreNotSame(cool,p.GroundAt(last,Y));
            Assert.AreNotSame(original[width-1],p.GroundAt(last,Y));
            Assert.True(ShadePart.CoversFromAbove(zone,zone.GetCell(last,Y)));
            wall.IsVisible=true;p.Dirty(last,Y-1);p.Step();
            Assert.AreSame(cool,p.GroundAt(last,Y));
            zone.GetCell(last,Y).IsInterior=false;p.Dirty(last,Y);p.Step();
            Assert.AreSame(original[width-1],p.GroundAt(last,Y));
        }
    }
}
