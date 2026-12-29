using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [Test]
        public void GroveDepthFollowsAnElderFootAcrossFogAndIncrementalFelling()
        {
            zone = Attach("Overworld.6.5.0");
            const int x = 32, y = 15;
            var tree = Add("Tree", x, y);
            using var paint = new Paint(world, zone);
            paint.Step();
            var sky = paint.Renderer.transform.Find("Passing sky").GetComponent<SpriteRenderer>();
            var depth = (Texture2D)sky.sharedMaterial.GetTexture("_GroveDepth");
            Color32 At(int dx, int dy) => depth.GetPixel(x + dx, Zone.Height - 1 - y - dy);
            Assert.AreEqual(FilterMode.Bilinear, depth.filterMode);
            Assert.Greater(At(0, 0).r, At(-2, 0).r);
            Assert.Greater(At(-2, 0).r, 0);
            Assert.Greater(At(0, 0).b, At(6, 0).b);
            Assert.Greater(At(0, 0).a, 0);
            Assert.Zero(At(0, -8).a, "No rectangular ground mask behind the overhang");
            Assert.Greater(At(2, 3).g, At(4, 6).g);
            Assert.Greater(At(4, 6).g, 0);
            Assert.Zero(At(-2, 3).g);

            var uploads = depth.updateCount;
            paint.Dirty(x, y);
            paint.Step();
            Assert.AreEqual(uploads, depth.updateCount);
            zone.GetCell(x, y).IsVisible = false;
            paint.Dirty(x, y);
            paint.Step();
            Assert.AreEqual(default(Color32), At(0, 0));
            Assert.Zero(At(0, -8).a);
            Assert.Zero(At(2, 3).g);
            Assert.Zero(At(-2, 0).r);
            zone.GetCell(x, y).IsVisible = true;
            paint.Dirty(x, y);
            paint.Step();
            Assert.Greater(At(2, 3).g, 0);
            Assert.True(zone.RemoveEntity(tree));
            paint.Dirty(x, y);
            paint.Step();
            Assert.Zero(At(0, -8).a);
            Assert.Zero(At(2, 3).g);
            Assert.Zero(At(-2, 0).r);
        }

        [Test]
        public void GroveDepthStopsBankMistAtHiddenGroundAndExcludesSpans()
        {
            zone = Attach("Overworld.0.8.0");
            Add("Grass");
            zone.TileState.WriteCoating(X, Y, "water", ZoneTileState.Permanent);
            using var paint = new Paint(world, zone);
            paint.Renderer.BgTilemap.gameObject.AddComponent<UnityEngine.Tilemaps.TilemapRenderer>();
            paint.Step();
            var air = (RegionalAtmosphere)Read(paint.Renderer, "_atmosphere");
            var sky = paint.Renderer.transform.Find("Passing sky").GetComponent<SpriteRenderer>();
            var depth = (Texture2D)sky.sharedMaterial.GetTexture("_GroveDepth");
            Color32 At(int dx) => depth.GetPixel(X + dx, Zone.Height - 1 - Y);
            Assert.Greater(At(0).b, At(1).b);
            Assert.Greater(At(1).b, At(2).b);
            zone.GetCell(X + 1, Y).IsInterior = true;
            air.Present(zone, 3010, 2, true);
            Assert.AreEqual(default(Color32), At(1));
            Assert.Greater(At(-1).b, At(-2).b);
            var span = new UpperLevelLayout();
            Assert.True(span.TryAddSurface(X, Y, UpperSupport.Span));
            Assert.True(zone.TryInstallUpperLevel(span));
            var top = zone.GetCell(X, Y, WalkLevel.Upper);
            top.IsVisible = top.Explored = true;
            air.Present(zone, 3010, 2, true);
            Assert.AreEqual(default(Color32), At(0));
            Assert.AreEqual(At(-2).b, At(-1).b);
        }
    }
}
