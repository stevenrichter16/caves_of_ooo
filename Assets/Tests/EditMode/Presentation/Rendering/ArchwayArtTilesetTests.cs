using System;
using System.Collections.Generic;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    [TestFixture]
    public sealed class ArchwayArtTilesetTests
    {
        const BindingFlags AnyMember = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        static readonly string[] ExpectedSheets =
        {
            "upper-spread-meadow",
            "upper-grovelands-moss",
            "upper-sodden-peat",
            "upper-beating-sandstone",
        };

        [TestCaseSource(nameof(ExpectedSheets))]
        public void TilesetPngLoadsAsReadablePoint160x96Sheet(string key)
        {
            var tex = Resources.Load<Texture2D>("Sprites/Live16x24/UpperPlatforms/" + key);
            Assert.NotNull(tex, $"Missing upper platform tileset PNG: {key}");
            Assert.IsTrue(tex.isReadable, $"Tileset PNG must have Read/Write enabled: {key}");
            Assert.AreEqual(FilterMode.Point, tex.filterMode, $"Tileset PNG must use Point filtering: {key}");
            Assert.AreEqual(160, tex.width, $"Tileset PNG must be 10 cols x 16px = 160px wide: {key}");
            Assert.AreEqual(96, tex.height, $"Tileset PNG must be 2 rows x 48px = 96px tall: {key}");

            var type = typeof(AnimatedEntityRenderer).Assembly.GetType("CavesOfOoo.Rendering.ArchwayArt");
            Assert.NotNull(type);
            var loader = type.GetMethod("LoadTilesetPixels", AnyMember);
            Assert.NotNull(loader);
            var pixels = (Color32[])loader.Invoke(null, new object[] { key });
            Assert.NotNull(pixels);
            Assert.AreEqual(160 * 96, pixels.Length);
        }

        [TestCase("HasBellflower", "upper-spread-meadow", "Flower Meadow banks")]
        [TestCase("HasLoamyard", "upper-grovelands-moss", "Rot Choir compost beds")]
        [TestCase("HasPeatRim", "upper-sodden-peat", "Sodden peat rim")]
        [TestCase("HasSaltShelf", "upper-beating-sandstone", "Pale salt outcrops")]
        public void ArchwayArtBlitsTilesetForBiomePlatformWithStairsAndCorners(string zoneFlag, string expectedKey, string expectedSheetName)
        {
            var zone = new Zone("Overworld.7.3.0");
            var plan = new UpperLevelLayout();

            // L-shaped platform with 1-tile ridge, inner corner, front stair + cheeks, and west/east side stairs
            for (int x = 10; x <= 13; x++)
                Assert.IsTrue(plan.TryAddSurface(x, 10, UpperSupport.Solid));
            for (int x = 10; x <= 12; x++)
                Assert.IsTrue(plan.TryAddSurface(x, 11, UpperSupport.Solid));
            Assert.IsTrue(plan.TryAddSurface(11, 9, UpperSupport.Solid)); // creates NW/NE inner corners on row 10

            Assert.IsTrue(plan.TryAddStair(11, 12, 11, 11)); // front stair with cut cheeks at (10,11) and (12,11)
            Assert.IsTrue(plan.TryAddStair(9, 10, 10, 10));  // west side stair
            Assert.IsTrue(plan.TryAddStair(14, 10, 13, 10)); // east side stair

            Assert.IsTrue(zone.TryInstallUpperLevel(plan));
            var flagProp = typeof(Zone).GetProperty(zoneFlag, AnyMember);
            Assert.NotNull(flagProp, $"Zone flag not found: {zoneFlag}");
            flagProp.SetValue(zone, true);

            var type = typeof(AnimatedEntityRenderer).Assembly.GetType("CavesOfOoo.Rendering.ArchwayArt");
            Assert.NotNull(type);

            var keyMethod = type.GetMethod("TilesetKey", AnyMember);
            Assert.AreEqual(expectedKey, keyMethod.Invoke(null, new object[] { zone, 11, 10, UpperSupport.Solid }));

            using var art = (IDisposable)Activator.CreateInstance(type, AnyMember, null, new object[] { zone }, null);
            var sheet = (Texture2D)type.GetField("sheet", AnyMember).GetValue(art);
            Assert.NotNull(sheet);
            Assert.AreEqual(expectedSheetName, sheet.name);

            var floor = (Dictionary<(int, int), Tile>)type.GetField("Floor", AnyMember).GetValue(art);
            var cuts = (Dictionary<(int, int), (int stairX, Tile tile)>)type.GetField("Cuts", AnyMember).GetValue(art);

            Assert.IsTrue(floor.ContainsKey((11, 11))); // front stair top
            Assert.IsTrue(floor.ContainsKey((11, 12))); // front stair threshold
            Assert.IsTrue(floor.ContainsKey((9, 10)));  // west side stair
            Assert.IsTrue(floor.ContainsKey((14, 10))); // east side stair
            Assert.AreEqual(2, cuts.Count);             // both front stair cheeks

            // Verify dimensions & pivot contract (16x48, pivot (8, 12))
            foreach (var pos in new[] { (10, 10), (11, 11), (13, 10), (9, 10), (14, 10) })
            {
                var sprite = floor[pos].sprite;
                Assert.AreEqual(16f, sprite.rect.width);
                Assert.AreEqual(48f, sprite.rect.height);
                Assert.AreEqual(8f, sprite.pivot.x);
                Assert.AreEqual(12f, sprite.pivot.y);
            }

            // Verify West side stair tile actually copied pixels from the PNG tileset's tile 16 (row 1, col 6).
            // ArchwayArt calls sheet.Apply(false, true) (makeNoLongerReadable), so read back via temporary RenderTexture.
            var atlas = Resources.Load<Texture2D>("Sprites/Live16x24/UpperPlatforms/" + expectedKey);
            var westSprite = floor[(9, 10)].sprite;
            var actualPx = ReadRegion(sheet, (int)westSprite.rect.x, (int)westSprite.rect.y, 16, 48);
            var expectedPx = atlas.GetPixels32();
            for (int y = 0; y < 48; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    var expected = expectedPx[y * 160 + (6 * 16 + x)];
                    var actual = actualPx[y * 16 + x];
                    Assert.AreEqual(expected.a, actual.a, $"West stair A mismatch at ({x},{y}) for {expectedKey}");
                    if (expected.a == 0) continue;
                    Assert.AreEqual(expected.r, actual.r, $"West stair R mismatch at ({x},{y}) for {expectedKey}");
                    Assert.AreEqual(expected.g, actual.g, $"West stair G mismatch at ({x},{y}) for {expectedKey}");
                    Assert.AreEqual(expected.b, actual.b, $"West stair B mismatch at ({x},{y}) for {expectedKey}");
                }
            }
        }

        static Color32[] ReadRegion(Texture2D source, int x, int y, int width, int height)
        {
            var rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            var prev = RenderTexture.active;
            var copy = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                Graphics.Blit(source, rt);
                RenderTexture.active = rt;
                copy.ReadPixels(new Rect(x, y, width, height), 0, 0, false);
                copy.Apply(false, false);
                return copy.GetPixels32();
            }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }
    }
}
