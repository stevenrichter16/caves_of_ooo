using CavesOfOoo.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [Test]
        public void ElderTrunkBelongsOnlyToItsDisclosedRoot()
        {
            zone = Attach("Overworld.6.5.0");
            const int x = 32, y = 15;
            var tree = Add("Tree", x, y);
            Add("Tree", 38, 17);
            var item = Add("Dagger", x, y-1);
            using var paint = new Paint(world, zone);
            paint.Step();
            var rear = paint.Renderer.transform.parent.Find("Old growth")?.GetComponent<Tilemap>();
            Assert.NotNull(rear);
            Tile At(int column, int row) => rear.GetTile<Tile>(new Vector3Int(column, Zone.Height-1-row, 0));
            var giant = At(x,y);
            var neighbor = At(38,17);
            Assert.NotNull(giant);
            Assert.NotNull(neighbor);
            Assert.AreNotEqual(giant, neighbor);
            Assert.AreEqual(768, giant.sprite.rect.height);
            Assert.AreEqual(12, giant.sprite.pivot.y);
            Assert.AreSame(giant.sprite.texture, paint.At(x,y).sprite.texture);
            Assert.AreEqual(24, paint.At(x,y).sprite.rect.height);
            Assert.Less(rear.GetComponent<TilemapRenderer>().sortingOrder, 3);
            Assert.IsNull(At(x,y-1));
            Assert.NotNull(paint.At(x,y-1));
            Assert.AreSame(item, zone.GetCell(x,y-1).GetTopVisibleObject());
            zone.GetCell(x,y).IsVisible = false;
            paint.Dirty(x,y);
            paint.Step();
            Assert.IsNull(At(x,y));
            zone.GetCell(x,y).IsVisible = true;
            paint.Dirty(x,y);
            paint.Step();
            Assert.AreSame(giant, At(x,y));
            Assert.True(zone.RemoveEntity(tree));
            paint.Dirty(x,y);
            paint.Step();
            Assert.IsNull(At(x,y));
            Assert.AreSame(neighbor, At(38,17));
            var apple = Add("Tree", x,y);
            apple.AddPart(new FruitingBoughPart { RootX=x, RootY=y, Grove=zone.ZoneID });
            paint.Dirty(x,y);
            paint.Step();
            Assert.IsNull(At(x,y));
            Assert.NotNull(paint.At(x,y));
            Assert.AreSame(neighbor, At(38,17));
        }
    }
}
