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
            "living-banks",
            "upper-sodden-peat",
            "upper-beating-sandstone",
        };

        [TestCaseSource(nameof(ExpectedSheets))]
        public void TilesetPngLoadsAsReadablePoint160x144Sheet(string key)
        {
            var tex = Resources.Load<Texture2D>("Sprites/Live16x24/UpperPlatforms/" + key);
            Assert.NotNull(tex, $"Missing upper platform tileset PNG: {key}");
            Assert.IsTrue(tex.isReadable, $"Tileset PNG must have Read/Write enabled: {key}");
            Assert.AreEqual(FilterMode.Point, tex.filterMode, $"Tileset PNG must use Point filtering: {key}");
            Assert.AreEqual(160, tex.width, $"Tileset PNG must be 10 cols x 16px = 160px wide: {key}");
            Assert.AreEqual(144, tex.height, $"Tileset PNG must be 3 rows x 48px = 144px tall: {key}");

            var type = typeof(AnimatedEntityRenderer).Assembly.GetType("CavesOfOoo.Rendering.ArchwayArt");
            Assert.NotNull(type);
            var loader = type.GetMethod("LoadTilesetPixels", AnyMember);
            Assert.NotNull(loader);
            var pixels = (Color32[])loader.Invoke(null, new object[] { key });
            Assert.NotNull(pixels);
            Assert.AreEqual(160 * 144, pixels.Length);
        }

        [TestCase("HasBellflower", "upper-spread-meadow", "Flower Meadow banks")]
        [TestCase("HasLoamyard", "upper-grovelands-moss", "Rot Choir compost beds")]
        [TestCase("HasPeatRim", "upper-sodden-peat", "Sodden peat rim")]
        [TestCase("HasSaltShelf", "upper-beating-sandstone", "Pale salt outcrops")]
        public void ArchwayArtBlitsTilesetForBiomePlatformWithStairsBridgesAndPillars(string zoneFlag, string expectedKey, string expectedSheetName)
        {
            var zone = new Zone("Overworld.7.3.0");
            var plan = new UpperLevelLayout();

            // L-shaped platform + front stair + side stairs + elevated bridge span + isolated 1x1 pillar
            for (int x = 10; x <= 13; x++)
                Assert.IsTrue(plan.TryAddSurface(x, 10, UpperSupport.Solid));
            for (int x = 10; x <= 12; x++)
                Assert.IsTrue(plan.TryAddSurface(x, 11, UpperSupport.Solid));
            Assert.IsTrue(plan.TryAddSurface(11, 9, UpperSupport.Solid));

            Assert.IsTrue(plan.TryAddStair(11, 12, 11, 11)); // front stair + cheeks at (10,11) & (12,11)
            Assert.IsTrue(plan.TryAddStair(9, 10, 10, 10));  // west side stair
            Assert.IsTrue(plan.TryAddSurface(14, 10, UpperSupport.Span));  // elevated bridge span!
            Assert.IsTrue(plan.TryAddSurface(15, 10, UpperSupport.Solid)); // east bridgehead
            Assert.IsTrue(plan.TryAddSurface(20, 10, UpperSupport.Solid)); // isolated 1x1 pillar!

            Assert.IsTrue(zone.TryInstallUpperLevel(plan));
            var flagProp = typeof(Zone).GetProperty(zoneFlag, AnyMember);
            Assert.NotNull(flagProp, $"Zone flag not found: {zoneFlag}");
            flagProp.SetValue(zone, true);

            var type = typeof(AnimatedEntityRenderer).Assembly.GetType("CavesOfOoo.Rendering.ArchwayArt");
            Assert.NotNull(type);

            var keyMethod = type.GetMethod("TilesetKey", AnyMember);
            Assert.AreEqual(expectedKey, keyMethod.Invoke(null, new object[] { zone, 11, 10, UpperSupport.Solid }));
            Assert.AreEqual(expectedKey, keyMethod.Invoke(null, new object[] { zone, 14, 10, UpperSupport.Span }));

            using var art = (IDisposable)Activator.CreateInstance(type, AnyMember, null, new object[] { zone }, null);
            var sheet = (Texture2D)type.GetField("sheet", AnyMember).GetValue(art);
            Assert.NotNull(sheet);
            Assert.AreEqual(expectedSheetName, sheet.name);

            var floor = (Dictionary<(int, int), Tile>)type.GetField("Floor", AnyMember).GetValue(art);
            var cuts = (Dictionary<(int, int), (int stairX, Tile tile)>)type.GetField("Cuts", AnyMember).GetValue(art);

            Assert.IsTrue(floor.ContainsKey((11, 11)));
            Assert.IsTrue(floor.ContainsKey((11, 12)));
            Assert.IsTrue(floor.ContainsKey((9, 10)));
            Assert.IsTrue(floor.ContainsKey((14, 10))); // bridge span
            Assert.IsTrue(floor.ContainsKey((20, 10))); // 1x1 pillar
            Assert.AreEqual(2, cuts.Count);

            foreach (var pos in new[] { (10, 10), (11, 11), (9, 10), (14, 10), (20, 10) })
            {
                var sprite = floor[pos].sprite;
                Assert.AreEqual(16f, sprite.rect.width);
                Assert.AreEqual(48f, sprite.rect.height);
                Assert.AreEqual(8f, sprite.pivot.x);
                Assert.AreEqual(12f, sprite.pivot.y);
            }

            // Pixel-for-pixel GPU readback check against PNG slots:
            // Row 1 (tiles 10..19) sits at Unity y = 48..95; Row 2 (tiles 20..29) sits at Unity y = 0..47.
            var atlas = Resources.Load<Texture2D>("Sprites/Live16x24/UpperPlatforms/" + expectedKey);
            var atlasPx = atlas.GetPixels32();

            AssertTileMatchesSlot(sheet, floor[(9, 10)].sprite, atlasPx, slotCol: 6, slotUnityRowY: 48, $"WestStair ({expectedKey})");
            AssertTileMatchesSlot(sheet, floor[(20, 10)].sprite, atlasPx, slotCol: 0, slotUnityRowY: 0, $"Pillar ({expectedKey})");
            AssertTileMatchesSlot(sheet, floor[(14, 10)].sprite, atlasPx, slotCol: 9, slotUnityRowY: 0, $"BridgeSpan ({expectedKey})");
        }

        [TestCase("HasBellflower")]
        [TestCase("HasLoamyard")]
        [TestCase("HasPeatRim")]
        [TestCase("HasSaltShelf")]
        public void AllTwelveCreativeShapesStampAndRenderCleanly(string zoneFlag)
        {
            var type = typeof(AnimatedEntityRenderer).Assembly.GetType("CavesOfOoo.Rendering.ArchwayArt");
            Assert.NotNull(type);
            var flagProp = typeof(Zone).GetProperty(zoneFlag, AnyMember);
            Assert.NotNull(flagProp);

            Assert.AreEqual(12, UpperPlatformShapes.Catalog.Length);
            foreach (var tpl in UpperPlatformShapes.Catalog)
            {
                foreach (bool flipX in new[] { false, true })
                {
                    var zone = new Zone("Overworld.7.3.0");
                    var plan = new UpperLevelLayout();
                    Assert.IsTrue(UpperPlatformShapes.TryStamp(plan, 12, 8, tpl.Kind, flipX),
                        $"Failed stamping {tpl.Id} (flipX={flipX})");
                    Assert.IsTrue(zone.TryInstallUpperLevel(plan));
                    flagProp.SetValue(zone, true);

                    using var art = (IDisposable)Activator.CreateInstance(type, AnyMember, null, new object[] { zone }, null);
                    var floor = (Dictionary<(int, int), Tile>)type.GetField("Floor", AnyMember).GetValue(art);
                    Assert.Greater(floor.Count, 0, $"No floor tiles produced for {tpl.Id} ({zoneFlag})");
                    foreach (var pair in floor)
                    {
                        Assert.AreEqual(16f, pair.Value.sprite.rect.width, $"{tpl.Id} tile width");
                        Assert.AreEqual(48f, pair.Value.sprite.rect.height, $"{tpl.Id} tile height");
                    }
                }
            }
        }

        [Test]
        public void GroveBanksHaveFourDistinctFacesAndShareTheSameStairTreads()
        {
            var previous = ArchwayArt.PlatformSetting;
            var faces = new List<Color32[]>();
            Color32[] treads = null;
            Color32[] Part(Tile tile, int start, int height)
            {
                var s = tile.sprite;
                return ReadRegion(s.texture, (int)s.rect.x, (int)s.rect.y+start, 16, height);
            }
            try
            {
                ArchwayArt.PlatformSetting = PlatformArtMode.Original;
                foreach (var flag in new[] { "HasSpringwell", "HasMossreach", "HasSporewalk", "HasLoamyard" })
                {
                    var zone = new Zone("Overworld.7.3.0");
                    var plan = new UpperLevelLayout();
                    for (int x=10; x<22; x++)
                        for (int y=11; y<=12; y++)
                            Assert.True(plan.TryAddSurface(x, y, UpperSupport.Solid));
                    Assert.True(plan.TryAddStair(9, 11, 10, 11));
                    Assert.True(plan.TryAddStair(22, 11, 21, 11));
                    Assert.True(plan.TryAddStair(18, 13, 18, 12));
                    Assert.True(zone.TryInstallUpperLevel(plan));
                    typeof(Zone).GetProperty(flag, AnyMember).SetValue(zone, true);
                    using var bank = new ArchwayArt(zone);
                    var face = Part(bank.Floor[(13,12)], 3, 15);
                    foreach (var other in faces) CollectionAssert.AreNotEqual(other, face, flag);
                    faces.Add(face);
                    var flight = Part(bank.Floor[(18,12)], 0, ArchwayArt.Lift+5);
                    treads ??= flight;
                    CollectionAssert.AreEqual(treads, flight, flag);
                    // Only the high part of a side stair repeats above the
                    // branches. The foreground copy must spare both feet.
                    foreach (var (foot, crown) in new[] { (9, bank.WestHead), (22, bank.EastHead) })
                    {
                        Assert.IsFalse(Array.Exists(Part(crown,0,24), p => p.a!=0), flag);
                        var head = Part(crown,24,24);
                        Assert.IsTrue(Array.Exists(head, p => p.a>0), flag);
                        CollectionAssert.AreEqual(Part(bank.Floor[(foot,11)],24,24), head, flag);
                    }
                }
            }
            finally { ArchwayArt.PlatformSetting = previous; }
        }

        [Test]
        public void GroveTopsKeepDistinctMarginsAndQuietWalkingSpace()
        {
            var previous = ArchwayArt.PlatformSetting;
            try
            {
                ArchwayArt.PlatformSetting = PlatformArtMode.Original;
                var moss = Resources.Load<Texture2D>("Sprites/Live16x24/UpperPlatforms/upper-grovelands-moss");
                var nw = Array.ConvertAll(ReadRegion(moss,0,96+ArchwayArt.Lift,16,24), p=>p.a);
                var se = Array.ConvertAll(ReadRegion(moss,9*16,96+ArchwayArt.Lift,16,24), p=>p.a);
                var margins = new List<int[]>();
                foreach (var flag in new[] { "HasSpringwell", "HasMossreach", "HasSporewalk", "HasLoamyard" })
                {
                    using var painted = FourBanks(flag, false);
                    using var reordered = FourBanks(flag, true);
                    foreach (int start in new[] { 10, 18, 26, 34 })
                    {
                        // The moss tiles still own the silhouette, including
                        // the cut-away pixels at both exposed corners.
                        CollectionAssert.AreEqual(nw,Array.ConvertAll(Top(painted,start,10),p=>p.a),flag);
                        CollectionAssert.AreEqual(se,Array.ConvertAll(Top(painted,start+5,12),p=>p.a),flag);
                        var interior = new List<int>();
                        var rim = new List<int>();
                        for (int x=start; x<start+6; x++)
                        {
                            var edge = Top(painted,x,10);
                            CollectionAssert.AreEqual(edge,Top(reordered,x,10),flag);
                            for (int i=10*16; i<21*16; i++)
                                rim.Add(Math.Sign(Luma(edge[i])-Luma(edge[i+2*16])));

                            if (x==start || x==start+5) continue;
                            var tile = Top(painted,x,11);
                            CollectionAssert.AreEqual(tile,Top(reordered,x,11),flag);
                            foreach (var pixel in tile)
                            {
                                Assert.AreEqual(255,pixel.a,flag);
                                interior.Add(Luma(pixel));
                            }
                        }

                        // Reserve the strongest contrasts for real occupants.
                        // Ignore sparse glints at either end of the distribution.
                        interior.Sort();
                        int tail=interior.Count/20;
                        int spread=interior[interior.Count-1-tail]-interior[tail];
                        Assert.LessOrEqual(spread,24,flag+" interior at "+start);

                        // Variations should still differ without color or siding.
                        foreach (var other in margins)
                        {
                            int changed=0;
                            for (int i=0; i<rim.Count; ++i)
                                if (rim[i]!=other[i]) ++changed;
                            Assert.Greater(changed,rim.Count/8,flag+" rim at "+start);
                        }
                        margins.Add(rim.ToArray());
                    }
                }
            }
            finally { ArchwayArt.PlatformSetting = previous; }

            static int Luma(Color32 p) => (3*p.r+6*p.g+p.b)/10;

            static ArchwayArt FourBanks(string flag, bool reverse)
            {
                var zone = new Zone("Overworld.7.3.0");
                var plan = new UpperLevelLayout();
                for (int n=0;n<30;n++)
                {
                    int x=reverse ? 39-n : 10+n;
                    if ((x-10)%8 >= 6)
                        Assert.True(plan.TryAddSurface(x,11,UpperSupport.Span));
                    else
                        for (int y=10;y<=12;y++)
                            Assert.True(plan.TryAddSurface(x,y,UpperSupport.Solid));
                }
                Assert.True(plan.TryAddStair(9,11,10,11));
                Assert.True(plan.TryAddStair(40,11,39,11));
                Assert.True(zone.TryInstallUpperLevel(plan));
                typeof(Zone).GetProperty(flag,AnyMember).SetValue(zone,true);
                return new ArchwayArt(zone);
            }
        }

        [TestCase("HasSpringwell")]
        [TestCase("HasMossreach")]
        [TestCase("HasSporewalk")]
        [TestCase("HasLoamyard")]
        public void ExtendingTheOppositeEndNeverStretchesExistingGround(string flag)
        {
            var previous = ArchwayArt.PlatformSetting;
            try
            {
                ArchwayArt.PlatformSetting = PlatformArtMode.Original;
                using var small = Terrace(15,13);
                using var wide = Terrace(25,13);
                using var deep = Terrace(15,18);
                // Same northwest corner and west stairs. Exclude the two
                // boundary cells that actually change neighbors.
                for (int x=10; x<15; ++x)
                    for (int y=10; y<13; ++y)
                    {
                        var reference = Top(small,x,y);
                        CollectionAssert.AreEqual(reference,Top(wide,x,y),$"wider at {x},{y}");
                        CollectionAssert.AreEqual(reference,Top(deep,x,y),$"deeper at {x},{y}");
                    }
            }
            finally { ArchwayArt.PlatformSetting = previous; }

            ArchwayArt Terrace(int endX, int endY)
            {
                var zone = new Zone("Overworld.2.0.0");
                var plan = new UpperLevelLayout();
                for (int x=10; x<=endX; ++x)
                    for (int y=10; y<=endY; ++y)
                        Assert.True(plan.TryAddSurface(x,y,UpperSupport.Solid));
                Assert.True(plan.TryAddStair(9,12,10,12));
                Assert.True(plan.TryAddStair(endX+1,12,endX,12));
                Assert.True(zone.TryInstallUpperLevel(plan));
                typeof(Zone).GetProperty(flag,AnyMember).SetValue(zone,true);
                return new ArchwayArt(zone);
            }
        }

        static Color32[] Top(ArchwayArt bank, int x, int y)
        {
            var s = bank.Floor[(x,y)].sprite;
            return ReadRegion(s.texture,(int)s.rect.x,(int)s.rect.y+ArchwayArt.Lift,16,24);
        }


        [Test]
        public void NativeMaterialsReachTheGpuAndLeaveTheLowerRoadIntact()
        {
            var previous = ArchwayArt.PlatformSetting;
            Color32[] Pixels(Tile tile)
            {
                var s = tile.sprite;
                return ReadRegion(s.texture,(int)s.rect.x,(int)s.rect.y,16,48);
            }
            try
            {
                using var scope = new DensityLootTestScope();
                var zone = OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone("Overworld.8.7.0");
                ArchwayArt.PlatformSetting = PlatformArtMode.Original;
                using var original = new ArchwayArt(zone);
                ArchwayArt.PlatformSetting = PlatformArtMode.Native;
                using var native = new ArchwayArt(zone);
                CollectionAssert.AreEqual(Pixels(original.Floor[(39,20)]),Pixels(native.Floor[(39,20)]));
                CollectionAssert.AreNotEqual(Pixels(original.Floor[(39,19)]),Pixels(native.Floor[(39,19)]));
                var a = Pixels(original.Floor[(43,18)]);
                var b = Pixels(native.Floor[(43,18)]);
                CollectionAssert.AreNotEqual(a,b);
                for (int i=0;i<16*ArchwayArt.Lift;i++) Assert.AreEqual(a[i],b[i]);
            }
            finally { ArchwayArt.PlatformSetting = previous; }
        }

        static void AssertTileMatchesSlot(Texture2D sheet, Sprite sprite, Color32[] atlasPx, int slotCol, int slotUnityRowY, string label)
        {
            var actualPx = ReadRegion(sheet, (int)sprite.rect.x, (int)sprite.rect.y, 16, 48);
            for (int y = 0; y < 48; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    var expected = atlasPx[(slotUnityRowY + y) * 160 + (slotCol * 16 + x)];
                    var actual = actualPx[y * 16 + x];
                    Assert.AreEqual(expected.a, actual.a, $"{label} A mismatch at ({x},{y})");
                    if (expected.a == 0) continue;
                    Assert.AreEqual(expected.r, actual.r, $"{label} R mismatch at ({x},{y})");
                    Assert.AreEqual(expected.g, actual.g, $"{label} G mismatch at ({x},{y})");
                    Assert.AreEqual(expected.b, actual.b, $"{label} B mismatch at ({x},{y})");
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
