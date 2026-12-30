using System;
using System.IO;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        static Action<int> WildlifeSampler(Paint paint)
        {
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var sample = typeof(EnvironmentSpriteRenderer).GetMethod("AdvanceStaticAfflictions", I);
            return (Action<int>)sample.CreateDelegate(typeof(Action<int>), env);
        }

        static byte[] SavedAnimal(Entity animal)
        {
            using var stream = new MemoryStream();
            var writer = new SaveWriter(stream);
            writer.WriteEntityReference(animal);
            writer.WriteQueuedEntityBodies();
            return stream.ToArray();
        }

        static int WildlifeIndex(Tile tile)
        {
            var rect = tile.sprite.rect;
            Assert.AreEqual(new Vector2(32, 32), rect.size);
            return ((tile.sprite.texture.height - (int)rect.yMax) / 32) * 18 + (int)rect.x / 32;
        }

        // Matching the first and last frames to each other can miss a defect
        // shared by every row. Compare with the body the renderer actually used.
        static void WildlifeRestMatches(Sprite original, Sprite pose)
        {
            using var body = new BodySample();
            using var idle = new BodySample();
            Assert.True(body.Read(original), original.name);
            Assert.True(idle.Read(pose), pose.name);
            Assert.AreEqual(new Vector2(16, 16), idle.Pivot);
            Assert.AreEqual(16, pose.pixelsPerUnit);
            var pad = Vector2Int.RoundToInt(idle.Pivot - body.Pivot);
            for (int y = 0; y < idle.Height; y++)
            for (int x = 0; x < idle.Width; x++)
            {
                var a = body.Pixel(x - pad.x, y - pad.y);
                var b = idle.Pixel(x, y);
                // Ignore invisible RGB and allow a small GPU readback rounding
                // difference on the non-readable regional palette texture.
                if (a.a == b.a && (a.a == 0 || Math.Abs(a.r - b.r) <= 2 &&
                    Math.Abs(a.g - b.g) <= 2 && Math.Abs(a.b - b.b) <= 2)) continue;
                Assert.Fail($"{pose.name} at ({x},{y}) from bottom left: static {a}, idle {b}");
            }
        }

        // A closed lid can be a single pixel. BodySample requires at least
        // two occupied rows, so read the actual rendered overlay separately.
        static Color32[] ClosedLidPixels(Sprite overlay)
        {
            var sheet = overlay.texture;
            var prior = RenderTexture.active;
            var rt = RenderTexture.GetTemporary(sheet.width, sheet.height, 0, RenderTextureFormat.ARGB32);
            var copy = new Texture2D(16, 24, TextureFormat.RGBA32, false);
            try
            {
                Assert.AreEqual(new Vector2(16, 24), overlay.rect.size);
                Graphics.Blit(sheet, rt);
                RenderTexture.active = rt;
                copy.ReadPixels(overlay.rect, 0, 0, false);
                return copy.GetPixels32();
            }
            finally
            {
                RenderTexture.active = prior;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }

        [Test]
        public void WetMagpieKeepsItsTuckedWingAndRestartsAfterDryingWithinOneBodyStep()
        {
            zone = Attach("Overworld.11.3.0");
            Add("Grass");
            var bird = Add("Magpie");
            using var paint = new Paint(world, zone);
            paint.Step();
            var sample = WildlifeSampler(paint);
            int now = AfflictionPose.ClockStep;
            bird.SetIntProperty("WildlifeStudy", 1);
            for (int step = now - 18; step <= now; ++step) sample(step);
            Assert.AreEqual(18, WildlifeIndex(paint.At(X, Y)));

            var wet = new WetEffect();
            Assert.True(bird.ApplyEffect(wet, null, zone));
            var effects = bird.GetPart<StatusEffectsPart>();
            Assert.AreEqual("&B", effects.GetRenderColorOverride());
            paint.Renderer.MarkDirty();
            paint.Step();
            var tucked = paint.At(X, Y).sprite;
            Assert.AreEqual("Peat Works relief", tucked.texture.name);
            Assert.AreEqual(PeatWorksPalette.WetMagpie, PeatWorksPalette.LocalFrame(tucked.rect));
            Assert.IsNull(FieldBehaviorArt.Sheet(bird, tucked));

            Assert.True(effects.RemoveEffect(wet));
            paint.Renderer.MarkDirty();
            paint.Step();
            Assert.AreEqual(0, WildlifeIndex(paint.At(X, Y)));
            bird.SetIntProperty("WildlifeStudy", 0, removeIfZero: true);
            sample(AfflictionPose.ClockStep + 1);
            Assert.AreEqual("wild_magpie", paint.At(X, Y).sprite.texture.name);
        }

        [TestCase("SariSnake", "sari_snake", 6, -1, 11, 2)]
        [TestCase("Magpie", "magpie", 11, -1, 7, 1)]
        [TestCase("Scorpion", "scorpion", 5, 8, 15, 1)]
        public void WildlifeRestCoversOnlyTheNativeEyeDuringTheStationaryBlink(
            string id, string name, int left, int right, int row, int height)
        {
            var owner = Add(id);
            var source = Resources.Load<Texture2D>(FieldBehaviorArt.BodyPrefix + name);
            Assert.NotNull(source);
            using var lids = new FlatBlinkAtlas(false);
            using var sample = new BodySample();
            for (int frame = 0; frame < (id == "Scorpion" ? 5 : 1); frame++)
            {
                var sprite = Sprite.Create(source, new Rect(16 * frame, 0, 16, 24), Vector2.one * .5f, 16);
                try
                {
                    Assert.AreEqual(frame == 0 ? id : null, FieldBehaviorArt.Sheet(owner, sprite));
                    Assert.True(sample.Read(sprite));
                    // The seasonal tile identifies its whole cycle by the first cel.
                    if (frame != 0) continue;
                    int index = lids.Identify(sprite);
                    Assert.GreaterOrEqual(index, 0);
                    var mask = ClosedLidPixels(lids.Pose(index, true));
                    for (int y = 0; y < 24; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        bool eye = (x == left || x == right) && 23-y >= row && 23-y < row + height;
                        var lid = mask[y * 16 + x];
                        Assert.AreEqual(eye ? 255 : 0, (int)lid.a);
                        if (!eye) continue;
                        var color = sample.Pixel(x, y);
                        Assert.AreEqual(255, (int)color.a);
                        Assert.Greater(299*color.r + 587*color.g + 114*color.b, 299*lid.r + 587*lid.g + 114*lid.b);
                        for (int k = 16; k < source.width; k += 16)
                            Assert.AreEqual(color, (Color32)source.GetPixel(k+x, y));
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(sprite); }
            }
        }

        [TestCase("Riverwarden", "riverwarden", 7, 7, 2)]
        [TestCase("PrickleBrowGecko", "pricklebrow_gecko", 12, 6, 1)]
        [TestCase("Furrowstalker", "furrowstalker", 11, 8, 1)]
        [TestCase("BrittleHound", "brittle_hound", 10, 6, 1)]
        [TestCase("SimaSteward", "sima_steward", 6, 4, 1)]
        [TestCase("CaveBat", "cave_bat", 6, 4, 1)]
        [TestCase("GiantSpider", "giant_spider", 6, 9, 1)]
        public void WildlifeLidsAndIdleSheetsBelongToTheExactDrawing(
            string blueprint, string name, int eyeX, int eyeY, int width)
        {
            var owner = Add(blueprint);
            using var lids = new FlatBlinkAtlas(false);
            using var sample = new BodySample();

            void Check(string path, bool articulated, int x, int y, int size)
            {
                var source = Resources.Load<Texture2D>(path + name);
                Assert.NotNull(source);
                var sprite = Sprite.Create(source, new Rect(0, 0, 16, 16), Vector2.one * .5f, 16);
                try
                {
                    Assert.AreEqual(articulated ? blueprint : null, FieldBehaviorArt.Sheet(owner, sprite));
                    int index = lids.Identify(sprite);
                    Assert.GreaterOrEqual(index, 0);
                    Assert.True(sample.Read(sprite), path + name);
                    var mask = ClosedLidPixels(lids.Pose(index, true));
                    for (int j = 0; j < 24; j++)
                    for (int i = 0; i < 16; i++)
                    {
                        bool bat = articulated && blueprint == "CaveBat";
                        bool secondEye = (blueprint == "GiantSpider" || bat) && i == 9;
                        bool row = j == 19 - y || (bat && j == 18 - y);
                        bool overEye = row && ((i >= x && i < x + size) || secondEye);
                        var lid = mask[j * 16 + i];
                        Assert.AreEqual(overEye ? 255 : 0, (int)lid.a, path + name);
                        if (!overEye) continue;
                        var eye = sample.Pixel(i, j - 4);
                        Assert.AreEqual(255, (int)eye.a, path + name);
                        // The original hound has a cyan eye. Its red channel alone
                        // is darker than its lid, even though its luma is higher.
                        Assert.Greater(299 * eye.r + 587 * eye.g + 114 * eye.b,
                            299 * lid.r + 587 * lid.g + 114 * lid.b, path + name);
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(sprite); }
            }

            Check(FieldBehaviorArt.BodyPrefix, true, eyeX, eyeY, width);
            // OldRiverwarden and the original square icons still have their
            // previous eyelids. Their names must not admit an unrelated sheet.
            if (blueprint == "Riverwarden") Check("Sprites/Environment/", false, 2, 10, 1);
            if (blueprint == "PrickleBrowGecko") Check("Sprites/Environment/", false, 11, 4, 1);
            if (blueprint == "Furrowstalker") Check("Sprites/Environment/", false, 11, 8, 1);
            if (blueprint == "BrittleHound") Check("Sprites/Environment/", false, 13, 6, 1);
            if (blueprint == "GiantSpider") Check("Sprites/Environment/", false, 6, 7, 1);
            if (blueprint == "CaveBat") Check("Sprites/Environment/", false, 7, 4, 1);
            // The original bird has no separate lid. It must never borrow
            // the new bird's poses when used as a lookalike.
            if (blueprint == "SimaSteward")
            {
                var icon = Resources.Load<Texture2D>("Sprites/Environment/sima_steward");
                Assert.NotNull(icon);
                var old = Sprite.Create(icon, new Rect(0, 0, 16, 16), Vector2.one * .5f, 16);
                try { Assert.IsNull(FieldBehaviorArt.Sheet(owner, old)); }
                finally { UnityEngine.Object.DestroyImmediate(old); }
            }
        }

        [TestCase("GinFrog-Marsh")]
        [TestCase("GinFrog-Marsh-Night")]
        public void WildlifeShuffleMovesTheMarshShadowAndSpringKeepsItGrounded(string sheet)
        {
            using var art = new FieldBehaviorArt();
            using var body = new BodySample();
            int ShadowStart(int row, int step)
            {
                Assert.True(body.Read(art.Pose(sheet, row * FieldBehaviorArt.Frames + step).sprite));
                // Lowest strip is clear of toes even when both feet are down.
                for (int x = 0; x < body.Width; ++x)
                    if (body.Pixel(x, 4).a is > 0 and < 255) return x;
                Assert.Fail($"Missing ground shadow on {sheet} {row}/{step}");
                return -1;
            }

            int rest = ShadowStart(9, 0);
            Assert.AreEqual(rest - 5, ShadowStart(9, 15));
            Assert.AreEqual(rest, ShadowStart(9, 35));
            Assert.AreEqual(rest, ShadowStart(4, 15));
        }

        [TestCase("ReedbackGrazer", "12.11", "")]
        [TestCase("ReedbackGrazer", "11.3", "-Field")]
        [TestCase("ReedbackGrazer", "11.3", "-Field-Night")]
        [TestCase("Furrowstalker", "11.3", "")]
        [TestCase("GinFrog", "2.3", "")]
        [TestCase("GinFrog", "16.8", "-Marsh")]
        [TestCase("GinFrog", "16.8", "-Marsh-Night")]
        [TestCase("Riverwarden", "16.8", "")]
        [TestCase("PrickleBrowGecko", "2.3", "")]
        [TestCase("BrittleHound", "16.13", "")]
        [TestCase("SimaSteward", "2.3", "")]
        [TestCase("GroveLanternMoth", "2.3", "")]
        [TestCase("GroveLanternMoth", "6.5", "-Grove")]
        [TestCase("CaveBat", "2.3", "")]
        [TestCase("GiantSpider", "6.5", "")]
        [TestCase("Viper", "16.13", "")]
        [TestCase("Viper", "11.3", "-Field")]
        [TestCase("Viper", "11.3", "-Field-Night")]
        [TestCase("SariSnake", "2.3", "")]
        [TestCase("SariSnake", "11.3", "-Field")]
        [TestCase("Scorpion", "16.13", "")]
        [TestCase("Magpie", "11.3", "")]
        [TestCase("Reedfrog", "2.3", "")]
        [TestCase("Reedfrog", "16.8", "-Marsh")]
        [TestCase("Reedfrog", "16.8", "-Marsh-Night")]
        public void WildlifeStudyCyclesTheSubmittedBodyAndLeavesNoSaveChange(string id, string address, string variant)
        {
            // The unmodified, shorter grazer is an opening character.
            if (address == "12.11") manager = OverworldZoneManager.CreateDetached(content.Factory, 64, true);
            zone = Attach("Overworld." + address + ".0");
            Add("Grass");
            if (id == "Riverwarden") Add("WaterPuddle");
            var animal = Add(id);
            using var paint = new Paint(world, zone);
            var prior = TurnManager.Active;
            try
            {
                var clock = new TurnManager();
                int tick = WorldClock.BandLengthTicks * (variant.EndsWith("-Night") ? 3 : 1);
                typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount)).SetValue(clock, tick);
                paint.Step();
                var rest = paint.At(X, Y);
                string sheet = id + variant;
                Assert.AreEqual(sheet, FieldBehaviorArt.Sheet(animal, rest.sprite));
                var snapshot = SavedAnimal(animal);
                var ground = zone.TileState.ToSaveString();
                int version = zone.EntityVersion;
                var sample = WildlifeSampler(paint);
                animal.SetIntProperty("WildlifeStudy", 11);
                const int cycle = FieldBehaviorArt.Frames * FieldBehaviorArt.Count;
                int step = 100000;
                for (int i = 0; i < 2 * cycle; ++i)
                {
                    sample(++step);
                    var tile = paint.At(X, Y);
                    Assert.AreEqual(sheet, tile.sprite.texture.name);
                    Assert.AreEqual(i % cycle, WildlifeIndex(tile));
                    if (i == 0) WildlifeRestMatches(rest.sprite, tile.sprite);
                }
                animal.SetIntProperty("WildlifeStudy", 0, removeIfZero: true);
                sample(++step);
                Assert.AreSame(rest, paint.At(X, Y));
                Assert.AreEqual(tick, WorldClock.CurrentTick);
                Assert.AreEqual(version, zone.EntityVersion);
                Assert.AreEqual(ground, zone.TileState.ToSaveString());
                CollectionAssert.AreEqual(snapshot, SavedAnimal(animal));
            }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, prior); }
        }

        [TestCase(SoddenDistrictPlan.WorksZoneID, "Grass", true)]
        [TestCase("Overworld.16.8.0", "Grass", true)]
        [TestCase(Quay, "Floor", true)]
        [TestCase(Ledger, "Floor", true)]
        [TestCase(CinderholdCompositionPlan.ZoneID, "Grass", true)]
        [TestCase("Overworld.11.3.0", "Grass", true)]
        [TestCase("Overworld.2.3.0", "Grass", false)]
        public void WildlifeSariPortraitKeepsTheLocalRestDuringMotion(string address, string ground, bool striped)
        {
            if (address == Ledger) LedgerPlot();
            else zone = Attach(address);
            Add(ground);
            var snake = Add("SariSnake");
            using var paint = new Paint(world, zone);
            using var portraits = new ExaminePortraitRenderer();
            paint.Step();
            var rest = paint.At(X, Y).sprite;
            Assert.AreEqual(striped ? "SariSnake-Field" : "SariSnake", FieldBehaviorArt.Sheet(snake, rest));
            var doc = ExamineDocumentBuilder.BuildWorld(snake, zone, zone.GetEntityCell(snake));
            Assert.True(ExamineDocumentBuilder.IsCurrentSubject(doc));
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            void CheckPortrait()
            {
                Assert.True(env.TryGetFlatSubjectSprite(zone, snake, X, Y, out var icon, out _));
                Assert.AreSame(rest, icon, address);
                var image = portraits.GetPortrait(doc, paint.Renderer);
                Assert.AreSame(rest.texture, image.Texture);
                var r = rest.rect;
                Assert.AreEqual(new Rect(r.x / rest.texture.width, r.y / rest.texture.height,
                    r.width / rest.texture.width, r.height / rest.texture.height), image.Uv);
            }
            CheckPortrait();
            var sample = WildlifeSampler(paint);
            snake.SetIntProperty("WildlifeStudy", 1);
            for (int i = 0; i <= 18; ++i) sample(100000 + i);
            Assert.AreEqual(18, WildlifeIndex(paint.At(X, Y)));
            CheckPortrait();
            Assert.AreEqual(18, WildlifeIndex(paint.At(X, Y)));
            snake.SetIntProperty("WildlifeStudy", 0, removeIfZero: true);
            snake.GetPart<RenderPart>().VisualVariant = "foreign";
            paint.Dirty(X, Y);
            paint.Step();
            if (env.TryGetFlatSubjectSprite(zone, snake, X, Y, out var alternate, out _))
                Assert.AreNotSame(rest, alternate);
            snake.GetPart<RenderPart>().VisualVariant = null;
            paint.Dirty(X, Y);
            paint.Step();
            CheckPortrait();
            zone.GetCell(X, Y).IsVisible = false;
            paint.Dirty(X, Y);
            paint.Step();
            Assert.IsNull(portraits.GetPortrait(doc, paint.Renderer).Texture);
        }

        [Test]
        public void WildlifeSingleSelectionYieldsToOrdinarySpacingAndLoadStartsAtRest()
        {
            zone = Attach("Overworld.6.5.0");
            Add("Grass");
            var animal = Add("GiantSpider");
            using var paint = new Paint(world, zone);
            paint.Step();
            var rest = paint.At(X, Y);
            var sample = WildlifeSampler(paint);
            int step = 100000;
            for (int n = 1; n <= 10; ++n)
            {
                animal.SetIntProperty("WildlifeStudy", n);
                for (int i = 0; i < 72; ++i)
                {
                    sample(++step);
                    Assert.AreEqual((n - 1) * 36 + i % 36, WildlifeIndex(paint.At(X, Y)));
                }
            }

            animal.SetIntProperty("WildlifeStudy", 0, removeIfZero: true);
            var snapshot = SavedAnimal(animal);
            int WaitForIdle()
            {
                int start = step + 1;
                do { sample(++step); } while (paint.At(X, Y) == rest && step - start < 150);
                Assert.Zero(WildlifeIndex(paint.At(X, Y)) % 36);
                return step - start;
            }
            Assert.That(WaitForIdle(), Is.InRange(25, 75));
            for (int i = 1; i < 36; ++i) sample(++step);
            Assert.That(WaitForIdle(), Is.InRange(54, 137));
            for (int i = 0; i < 18; ++i) sample(++step);
            Assert.AreEqual(18, WildlifeIndex(paint.At(X, Y)) % 36);
            CollectionAssert.AreEqual(snapshot, SavedAnimal(animal));

            var loaded = PartRoundTripHelper.RoundTripEntityViaTokenGraph(animal, content.Factory);
            Assert.AreEqual(animal.ID, loaded.ID);
            Assert.False(loaded.IntProperties.ContainsKey("WildlifeStudy"));
            Assert.True(zone.RemoveEntity(animal));
            Assert.True(zone.AddEntity(loaded, X, Y));
            paint.Dirty(X, Y);
            paint.Step();
            Assert.AreSame(loaded, View().Owner);
            Assert.AreSame(rest, paint.At(X, Y));
            Assert.That(WaitForIdle(), Is.InRange(25, 75));
        }
    }
}
