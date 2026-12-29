using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("PrickleBrowGecko")]
        [TestCase("Riverwarden")]
        [TestCase("Furrowstalker")]
        [TestCase("SariSnake")]
        [TestCase("MawToad")]
        [TestCase("Reedfrog")]
        [TestCase("Bandfrog")]
        [TestCase("Player")]
        public void StationaryBlinkFollowsOnlyTheVisibleBody(string actor)
        {
            zone=Attach(WorldMap.ToZoneID(19,1));
            Add("Grass");
            var owner=Add(actor);
            using var paint=new Paint(world,zone);
            paint.Step();
            var layer=paint.Renderer.transform.parent.Find("Stationary eyelids")?.GetComponent<Tilemap>();
            Assert.NotNull(layer,actor);
            var pos=new Vector3Int(X,Zone.Height-1-Y,0);
            var cycle=layer.GetTile<Tile>(pos);
            Assert.True(cycle);
            Assert.AreEqual(Tile.ColliderType.None,cycle.colliderType);
            var data=new TileAnimationData();
            Assert.True(cycle.GetTileAnimationData(pos,null,ref data));
            var animation=data.animatedSprites;
            Assert.AreEqual(336,animation.Length);
            Assert.GreaterOrEqual(data.animationSpeed,60f);
            Assert.AreSame(cycle.sprite,animation[0]);
            Assert.AreNotSame(animation[0],animation[^2]);
            Assert.AreNotSame(animation[^1],animation[^2]);
            Assert.AreSame(animation[^1],animation[^4]);
            Assert.AreSame(animation[^3],animation[^2]);
            Assert.AreSame(animation[0].texture,animation[^2].texture);
            Assert.AreSame(owner,View().Owner);
            var writes=EnvironmentSpriteRenderer.Perf.TilemapWrites;
            paint.Step();paint.Step();
            Assert.AreEqual(writes,EnvironmentSpriteRenderer.Perf.TilemapWrites);
            zone.GetCell(X,Y).IsVisible=false;
            paint.Dirty(X,Y);paint.Step();
            Assert.IsFalse(layer.HasTile(pos));
            zone.GetCell(X,Y).IsVisible=true;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(cycle,layer.GetTile(pos));
            Assert.True(zone.RemoveEntity(owner));
            paint.Dirty(X,Y);paint.Step();
            Assert.IsFalse(layer.HasTile(pos));
        }

        [Test] public void SurfaceBlinkNeverAppliesToATreeOrItsFruit()
        {
            zone=Attach(WorldMap.ToZoneID(1,1));
            Add("Grass");
            Add("Tree");
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.IsNull(paint.Renderer.transform.parent.Find("Stationary eyelids"));
        }
    }
}
