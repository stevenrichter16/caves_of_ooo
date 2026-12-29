using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("ReedbackGrazer", "11.3", "-Field")]
        [TestCase("GinFrog", "16.8", "-Marsh")]
        [TestCase("Viper", "11.3", "-Field")]
        [TestCase("Reedfrog", "16.8", "-Marsh")]
        public void WildlifeTwilightMatchesThePaintedBodyAndKeepsItsPhase(string id, string address, string region)
        {
            zone = Attach("Overworld." + address + ".0");
            Add("Grass");
            var animal = Add(id);
            using var paint = new Paint(world, zone);
            var prior = TurnManager.Active;
            try
            {
                var clock = new TurnManager();
                var tick = typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount));
                int boundary = 2 * WorldClock.BandLengthTicks;
                tick.SetValue(clock, boundary);
                paint.Step();
                var rest = paint.At(X, Y);
                var saved = SavedAnimal(animal);
                int version = zone.EntityVersion;
                var sample = WildlifeSampler(paint);
                int now = AfflictionPose.ClockStep;
                sample(now - 19);
                animal.SetIntProperty("WildlifeStudy", 10);
                sample(now - 18);
                var first = paint.At(X, Y);
                Assert.AreEqual(9 * FieldBehaviorArt.Frames, WildlifeIndex(first));
                WildlifeRestMatches(rest.sprite, first.sprite);
                var atlas = first.sprite.texture;
                var revision = atlas.updateCount;
                for (int i = now - 17; i <= now; i++) sample(i);
                Assert.AreEqual(revision, atlas.updateCount, "One upload covers the gesture");

                // Repaint during a pose on either side of the former palette switch.
                foreach (int offset in new[] { -100, 100, 0 })
                {
                    tick.SetValue(clock, boundary + offset);
                    paint.Renderer.MarkDirty();
                    paint.Step();
                    var tile = paint.At(X, Y);
                    Assert.AreEqual(9 * FieldBehaviorArt.Frames + 18, WildlifeIndex(tile));
                    Assert.AreEqual(id + region + (offset < 0 ? "" : "-Night"), tile.sprite.texture.name);
                    Assert.AreSame(atlas, tile.sprite.texture);
                    Assert.AreNotEqual(revision, atlas.updateCount);
                    // The resting sprite and the whole active row should have
                    // received the new palette, including its first pose.
                    WildlifeRestMatches(rest.sprite, first.sprite);
                    revision = atlas.updateCount;
                }
                for (int i = 1; i <= 17; i++) sample(now + i);
                WildlifeRestMatches(rest.sprite, paint.At(X, Y).sprite);
                animal.SetIntProperty("WildlifeStudy", 0, removeIfZero: true);
                sample(now + 18);
                Assert.AreSame(rest, paint.At(X, Y));
                Assert.AreEqual(boundary, WorldClock.CurrentTick);
                Assert.AreEqual(version, zone.EntityVersion);
                CollectionAssert.AreEqual(saved, SavedAnimal(animal));
            }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, prior); }
        }

        [TestCase("ReedbackGrazer", "11.3", 3)]
        [TestCase("ReedbackGrazer", "11.3", 1)]
        [TestCase("GinFrog", "16.8", 1)]
        [TestCase("Viper", "11.3", 1)]
        [TestCase("Reedfrog", "16.8", 1)]
        public void WildlifeTwilightPublishesAllActiveGesturesOncePerWorldRepaint(
            string species, string address, int spacing)
        {
            zone = Attach("Overworld." + address + ".0");
            for (int i = 0; i < FieldBehaviorArt.Count; ++i)
            {
                Add("Grass", X + spacing*i);
                Add(species, X + spacing*i).SetIntProperty("WildlifeStudy", i + 1);
            }
            using var paint = new Paint(world, zone);
            var prior = TurnManager.Active;
            try
            {
                var clock = new TurnManager();
                var tick = typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount));
                int boundary = 2 * WorldClock.BandLengthTicks;
                tick.SetValue(clock, boundary);
                paint.Step();
                bool packed = species == "ReedbackGrazer" && spacing == 1;
                var atlas = paint.At(X + spacing, Y).sprite.texture;
                var first = paint.At(X, Y).sprite.texture;
                Assert.AreEqual(packed, first != atlas);
                foreach (bool full in new[] { true, false, true })
                {
                    uint before = atlas.updateCount, firstBefore = first.updateCount;
                    tick.SetValue(clock, boundary + (full ? 100 : -100));
                    if (full) paint.Renderer.MarkDirty();
                    else for (int i = 0; i < FieldBehaviorArt.Count; ++i) paint.Dirty(X + spacing*i, Y);
                    paint.Step();
                    Assert.AreEqual(1u, atlas.updateCount - before, "One upload per active sheet");
                    Assert.AreEqual(1u, first.updateCount - firstBefore);
                    for (int i = 0; i < FieldBehaviorArt.Count; ++i)
                    {
                        var tile = paint.At(X + spacing*i, Y);
                        bool herd = packed && (i == 0 || i == 8);
                        Assert.AreSame(herd ? first : atlas, tile.sprite.texture);
                        Assert.AreEqual((herd ? i / 8 : i) * FieldBehaviorArt.Frames, WildlifeIndex(tile));
                        StringAssert.EndsWith(" " + (i * FieldBehaviorArt.Frames), tile.name);
                    }
                    paint.Renderer.MarkDirty();
                    paint.Step();
                    Assert.AreEqual(1u, atlas.updateCount - before, "Unchanged dusk needs no upload");
                    Assert.AreEqual(1u, first.updateCount - firstBefore);
                }
            }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, prior); }
        }

        [TestCase("ReedbackGrazer-Field", -1)]
        [TestCase("ReedbackGrazer-Field", FieldBehaviorArt.Herd)]
        [TestCase("GinFrog-Marsh", -1)]
        [TestCase("Viper-Field", -1)]
        [TestCase("Reedfrog-Marsh", -1)]
        public void WildlifeTwilightUsesTheTwoEndpointDrawingsAtEveryLightStep(string day, int row)
        {
            using var art = new FieldBehaviorArt();
            string night = day + "-Night";
            const int end = PeatWorksRelief.DuskSteps;
            var first = art.Pose(day, 0, 0, row).sprite.texture;
            var last = art.Pose(night, 0, end, row).sprite.texture;
            Assert.AreSame(first, art.Pose(day, 0, 0, row).sprite.texture);
            Assert.AreSame(last, art.Pose(night, 0, end, row).sprite.texture);
            var a = first.GetPixelData<Color32>(0);
            var b = last.GetPixelData<Color32>(0);
            for (int step = 1; step < end; step++)
            {
                string sheet = step < end/2 ? day : night;
                bool herd = row == FieldBehaviorArt.Herd;
                int action = herd ? (step % 2) * 8 : step % FieldBehaviorArt.Count;
                int index = action * FieldBehaviorArt.Frames + 18;
                var tile = art.Pose(sheet, index, step, row);
                var page = tile.sprite.texture;
                Assert.AreEqual(herd ? sheet + "-Herd" : sheet, page.name);
                Assert.AreNotSame(first, page);
                Assert.AreNotSame(last, page);
                Assert.AreSame(tile, art.Pose(sheet, index, step, row));
                Assert.AreEqual(herd ? (step % 2)*36 + 18 : index, WildlifeIndex(tile));
                Assert.AreEqual(FilterMode.Point, page.filterMode);
                var rect = tile.sprite.rect;
                var pixels = page.GetPixelData<Color32>(0);
                byte Mix(byte d, byte n) => (byte)((d * (end - step) + n * step) / end);
                for (int y = (int)rect.y; y < (int)rect.yMax; ++y)
                for (int x = (int)rect.x; x < (int)rect.xMax; ++x)
                {
                    int i = y * page.width + x;
                    var p = pixels[i];
                    if (p.a == Mix(a[i].a, b[i].a) && (p.a == 0 ||
                        p.r == Mix(a[i].r, b[i].r) && p.g == Mix(a[i].g, b[i].g) &&
                        p.b == Mix(a[i].b, b[i].b))) continue;
                    Assert.Fail($"{day} step {step}, frame {index}, texel ({x}, {y})");
                }
            }
        }

        [TestCase("ReedbackGrazer-Field")]
        [TestCase("GinFrog-Marsh")]
        public void WildlifeTwilightSharesOneUploadAcrossAllTenActions(string sheet)
        {
            using var art = new FieldBehaviorArt();
            using var immediate = new FieldBehaviorArt();
            const int poses = FieldBehaviorArt.Frames;
            var tiles = new Tile[FieldBehaviorArt.Count];
            foreach (int step in new[] { 9, 10, 11, 9 })
            {
                string name = step < PeatWorksRelief.DuskSteps / 2 ? sheet : sheet + "-Night";
                art.BeginStep();
                var atlas = art.Pose(name, 0, step).sprite.texture;
                uint version = atlas.updateCount;
                for (int j = 0; j < tiles.Length; j++)
                {
                    int index = j * poses + (j * 13) % poses;
                    tiles[j] = art.Pose(name, index, step);
                    Assert.AreEqual(index, WildlifeIndex(tiles[j]));
                    Assert.AreSame(atlas, tiles[j].sprite.texture);
                    Assert.AreEqual(version, atlas.updateCount, "No upload between bodies");
                }
                art.FinishStep();
                Assert.AreNotEqual(version, atlas.updateCount);
                version = atlas.updateCount;
                art.BeginStep();
                for (int j = 0; j < tiles.Length; j++)
                    Assert.AreSame(tiles[j], art.Pose(name, WildlifeIndex(tiles[j]), step));
                art.FinishStep();
                Assert.AreEqual(version, atlas.updateCount, "All rows are already mixed");

                // An isolated cell repaint outside the group must be ready
                // immediately. Compare every row, including transparent pixels.
                Texture2D control = null;
                for (int j = 0; j < tiles.Length; j++)
                    control = immediate.Pose(name, j * poses, step).sprite.texture;
                var expected = control.GetPixelData<Color32>(0);
                var actual = atlas.GetPixelData<Color32>(0);
                Assert.AreEqual(expected.Length, actual.Length);
                for (int k = 0; k < actual.Length; k++)
                {
                    var a = expected[k];
                    var b = actual[k];
                    if (a.r != b.r || a.g != b.g || a.b != b.b || a.a != b.a)
                        Assert.Fail($"{name} step {step} texel {k} changed with grouped upload");
                }
            }
        }
    }
}
