using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [Test]
        public void ElderSitesStaySparseAndKeepTravelLanesClear()
        {
            int occupied=0, empty=0;
            foreach (int seed in new[] { 65, -123, 0 })
            for (int y=0; y<WorldMap.Height; ++y)
            for (int x=0; x<WorldMap.Width; ++x)
            {
                var id=WorldMap.ToZoneID(x,y);
                if (!GrovelandsCompositionPlan.IsWildernessZone(id)) continue;
                var plan=GrovelandsCompositionPlan.Create(id,seed);
                var site=PeatWorksRelief.ElderSite(plan);
                if (site.variant<0) { ++empty; continue; }
                ++occupied;
                Assert.AreNotEqual("young fringe",plan.Character);
                Assert.AreEqual("Tree",plan.PlantingAt(site.x,site.y));
                Assert.AreEqual(site, PeatWorksRelief.ElderSite(GrovelandsCompositionPlan.Create(id,seed)));
                Assert.That(site.variant,Is.InRange(0,3));
                for (int row=0; row<=site.y; ++row)
                for (int dx=-4; dx<=4; ++dx)
                {
                    if (dx>=-1 && dx<=1) Assert.IsFalse(plan.IsApproach(site.x+dx,row),id);
                    if (row!=site.y || dx!=0)
                        Assert.AreNotEqual("Tree",plan.PlantingAt(site.x+dx,row),$"{id} seed {seed}, offset {dx}, row {row}");
                }
            }
            Assert.Positive(occupied);
            Assert.Greater(empty,occupied,"Most Grovelands chunks should have no tall tree");
        }

        [TestCase(0, 1)]
        [TestCase(-4, 2)]
        [TestCase(4, 8)]
        [TestCase(1, 9)]
        public void ElderYieldsToAnExistingTreeInTheLoadedGrove(int offset, int row)
        {
            zone=Attach("Overworld.5.0.0");
            var tree=Add("Tree",6,9);
            var smaller=Add("Tree",6+offset,row);
            zone.GetCell(6+offset,row).IsVisible=false;
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.IsNull(paint.Renderer.transform.parent.Find("Old growth trunks"));
            Assert.NotNull(paint.At(6,9));
            Assert.Contains(tree,zone.GetCell(6,9).Objects);
            Assert.Contains(smaller,zone.GetCell(6+offset,row).Objects);
        }

        [Test]
        public void ElderFreeClearingKeepsTheFormerGiantsAsOrdinaryTrees()
        {
            zone=Attach("Overworld.6.5.0");
            Add("Tree",32,15);
            Add("Tree",38,17);
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.NotNull(paint.At(32,15));
            Assert.NotNull(paint.At(38,17));
            Assert.IsNull(paint.Renderer.transform.parent.Find("Old growth"));
            Assert.IsNull(paint.Renderer.transform.parent.Find("Old growth trunks"));
        }

        [Test]
        public void ElderTrunkBelongsOnlyToItsDisclosedRoot()
        {
            zone = Attach("Overworld.5.0.0");
            const int x = 6, y = 9;
            var tree = Add("Tree", x, y);
            Add("Tree", 44, 6);
            var item = Add("Dagger", x, y-1);
            using var paint = new Paint(world, zone);
            paint.Step();
            var rear = paint.Renderer.transform.parent.Find("Old growth")?.GetComponent<Tilemap>();
            Assert.NotNull(rear);
            Tile At(int column, int row) => rear.GetTile<Tile>(new Vector3Int(column, Zone.Height-1-row, 0));
            var giant = At(x,y);
            var neighbor = paint.At(44,6);
            Assert.NotNull(giant);
            Assert.NotNull(neighbor);
            Assert.IsNull(At(44,6), "Another eligible tree must have an ordinary crown");
            Assert.AreEqual(24, giant.sprite.rect.height);
            Assert.AreEqual(96, giant.sprite.rect.width);
            var wood = rear.transform.parent.Find("Old growth trunks").GetComponent<MeshRenderer>();
            Assert.Greater(wood.sortingOrder, 9);
            Assert.AreSame(giant.sprite.texture, wood.sharedMaterial.mainTexture);
            var mesh = wood.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(4,mesh.vertexCount);
            // The light falls off over the roots. Both strips meet on the same pixel.
            var near = rear.transform.parent.Find("Old growth shoulders").GetComponent<MeshRenderer>();
            Assert.Less(near.sortingOrder,8);
            var shoulders = near.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual((Zone.Height-1-y)*1.5f,shoulders.vertices[0].y);
            Assert.AreEqual(shoulders.vertices[1], mesh.vertices[0]);
            Assert.AreEqual(Zone.Height*1.5f,mesh.vertices[1].y);
            Assert.AreEqual(48f/768, mesh.uv[0].y);
            Assert.AreEqual(12, giant.sprite.pivot.y);
            Assert.AreSame(giant.sprite.texture, paint.At(x,y).sprite.texture);
            Assert.AreEqual(24, paint.At(x,y).sprite.rect.height);
            Assert.Less(rear.GetComponent<TilemapRenderer>().sortingOrder, 3);
            Assert.IsNull(At(x,y-1));
            Assert.NotNull(paint.At(x,y-1));
            Assert.AreSame(item, zone.GetCell(x,y-1).GetTopVisibleObject());
            var sight = (Texture2D)wood.sharedMaterial.GetTexture("_Sight");
            Color32 Receiver() => sight.GetPixel(x,Zone.Height-y);
            Assert.AreEqual(255,Receiver().r,$"Protect the disclosed loose dagger {Receiver()} {View(x,y-1).Kind} {View(x,y-1).Owner?.BlueprintName}");
            uint uploads = sight.updateCount;
            paint.Dirty(x,y-1);
            paint.Step();
            Assert.AreEqual(uploads, sight.updateCount);
            zone.GetCell(x,y-1).IsVisible = false;
            paint.Dirty(x,y-1);
            paint.Step();
            Assert.AreEqual(default(Color32),Receiver());
            Assert.AreEqual(4,mesh.vertexCount);
            zone.GetCell(x,y-1).IsVisible = true;
            zone.GetCell(x,y).IsVisible = false;
            paint.Dirty(x,y);
            paint.Step();
            Assert.IsNull(At(x,y));
            Assert.Zero(mesh.vertexCount);
            Assert.IsFalse(near.enabled);
            zone.GetCell(x,y).IsVisible = true;
            paint.Dirty(x,y);
            paint.Step();
            Assert.AreSame(giant, At(x,y));
            Assert.True(zone.RemoveEntity(tree));
            paint.Dirty(x,y);
            paint.Dirty(44,6);
            paint.Step();
            Assert.IsNull(At(x,y));
            Assert.Zero(mesh.vertexCount);
            Assert.IsFalse(near.enabled);
            Assert.IsNull(At(44,6));
            Assert.AreSame(neighbor, paint.At(44,6));
            var apple = Add("Tree", x,y);
            apple.AddPart(new FruitingBoughPart { RootX=x, RootY=y, Grove=zone.ZoneID });
            paint.Dirty(x,y);
            paint.Step();
            Assert.IsNull(At(x,y));
            Assert.NotNull(paint.At(x,y));
            Assert.IsNull(At(44,6));
            Assert.AreSame(neighbor, paint.At(44,6));
        }

        [Test]
        public void ElderWoodLeavesSceneryBehindAndCleansUpTheLastRoot()
        {
            zone = Attach("Overworld.5.0.0");
            const int x=6, y=9;
            var tree=Add("Tree",x,y);
            var column=Add("MycelialColumn",x,y-3);
            using var paint=new Paint(world,zone);
            paint.Step();
            var wood=paint.Renderer.transform.parent.Find("Old growth trunks").GetComponent<MeshRenderer>();
            var sight=(Texture2D)wood.sharedMaterial.GetTexture("_Sight");
            Color32 behind=sight.GetPixel(x,Zone.Height-1-y+3);
            Assert.AreEqual(255,behind.a);
            Assert.Zero(behind.r,"A column must not punch a hole in a nearer tree");
            Assert.IsTrue(wood.enabled);
            Assert.IsTrue(zone.RemoveEntity(tree));
            paint.Dirty(x,y);
            paint.Step();
            Assert.IsFalse(wood.enabled);
            Assert.AreSame(column,zone.GetCell(x,y-3).GetTopVisibleObject());
        }
    }
}
