using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("ReedbackGrazer", "11.3")]
        [TestCase("GinFrog", "16.8")]
        public void WildlifeDetailSwitchPreservesTheLivePoseAndFootprint(string id, string address)
        {
            zone = Attach("Overworld." + address + ".0");
            Add("Grass");
            var actor = Add(id);
            int clock = WorldClock.CurrentTick, version = zone.EntityVersion;
            using var paint = new Paint(world, zone);
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var advance = typeof(EnvironmentSpriteRenderer).GetMethod("AdvanceStaticAfflictions", I);
            var standard = paint.At(X,Y);

            void Sample(int time) => advance.Invoke(env, new object[] { time });
            actor.SetIntProperty("WildlifeDetail", 3);
            Sample(100000);
            var rest = paint.At(X,Y);
            Assert.AreEqual(48, rest.sprite.pixelsPerUnit);
            Assert.AreEqual(96, rest.sprite.rect.width);
            StringAssert.EndsWith(" 0", rest.name);
            actor.SetIntProperty("WildlifeStudy", 11);
            Sample(100001);
            for (int i = 1; i < 360; i++)
            {
                Sample(100001 + i);
                var tile = paint.At(X,Y);
                Assert.AreEqual($"Study Detail/{id} {i}", tile.name);
                Assert.AreEqual(new Vector2(48,48), tile.sprite.pivot);
                Assert.AreEqual(new Vector2(2,2), (Vector2)tile.sprite.bounds.size);
                Assert.AreEqual(standard.colliderType, tile.colliderType);
            }

            actor.SetIntProperty("WildlifeDetail", 1);
            Sample(100361);
            Sample(100362);
            var low = paint.At(X,Y);
            Assert.AreEqual(16, low.sprite.pixelsPerUnit);
            Assert.AreEqual(32, low.sprite.rect.width);
            Assert.AreEqual(rest.sprite.bounds, low.sprite.bounds);
            StringAssert.EndsWith(" 1", low.name);
            actor.SetIntProperty("WildlifeDetail", 3);
            Sample(100363);
            StringAssert.EndsWith(" 2", paint.At(X,Y).name);

            var brain = actor.GetPart<BrainPart>();
            brain.InConversation = true;
            Sample(100364);
            Assert.AreSame(standard, paint.At(X,Y));
            brain.InConversation = false;
            Sample(100365);
            Assert.AreSame(rest, paint.At(X,Y));
            Assert.AreEqual(clock, WorldClock.CurrentTick);
            Assert.AreEqual(version, zone.EntityVersion);
            Assert.AreSame(zone.GetCell(X,Y), zone.GetEntityCell(actor));
        }

        [TestCase("ReedbackGrazer-Field", "ReedbackGrazer")]
        [TestCase("GinFrog-Marsh", "GinFrog")]
        public void WildlifeDetailHasIndependentPixelsAndSeamlessLoops(string regional, string species)
        {
            using var art = new FieldBehaviorArt();
            var neutral = art.Pose(regional, 0, true);
            Assert.AreSame(neutral, art.Pose(species, -1, true));
            Assert.AreSame(neutral, art.Pose(regional + "-Night", 0, true));
            var texture = neutral.sprite.texture;
            Assert.AreEqual(FilterMode.Point, texture.filterMode);
            Assert.AreEqual(1728, texture.width);
            Assert.AreEqual(1920, texture.height);

            Color32[] Visible(int index)
            {
                var rect = art.Pose(regional, index, true).sprite.rect;
                var block = texture.GetPixels((int)rect.x, (int)rect.y, 96, 96);
                var pixels = new Color32[block.Length];
                for (int p = 0; p < block.Length; p++)
                    if (block[p].a > 0) pixels[p] = block[p];
                return pixels;
            }

            var rest = Visible(0);
            int fineEdges = 0;
            for (int y = 0; y < 96; y++)
            for (int x = 1; x < 96; x++)
                if (x % 3 != 0 && !rest[y*96 + x].Equals(rest[y*96 + x-1])) fineEdges++;
            Assert.Greater(fineEdges, 100, "No new detail inside the old pixel grid");
            for (int i = 0; i < 10; i++)
            {
                CollectionAssert.AreEqual(rest, Visible(i*36));
                CollectionAssert.AreEqual(rest, Visible(i*36 + 35));
                CollectionAssert.AreNotEqual(rest, Visible(i*36 + 18));
            }
        }

        [Test]
        public void WildlifeDetailLeavesOtherSpeciesUnchanged()
        {
            using var art = new FieldBehaviorArt();
            Assert.IsNull(art.Pose("CaveBat", -1, true));
            Assert.AreSame(art.Pose("CaveBat", 44), art.Pose("CaveBat", 44, true));
        }
    }
}
