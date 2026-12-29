using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        static IEnumerable<DeathStyle> DeathStyles()
        {
            foreach (DeathStyle style in System.Enum.GetValues(typeof(DeathStyle)))
                if (style != DeathStyle.None) yield return style;
        }

        [TestCaseSource(nameof(DeathStyles))]
        public void DeathSelectionShufflesEachStyleWithoutRepeatingAcrossBags(object value)
        {
            var style = (DeathStyle)value;
            var unrelated = style == DeathStyle.Stab ? DeathStyle.Shock : DeathStyle.Stab;
            var choices = new DeathVariants(401);
            var replay = new DeathVariants(401);
            var orders = new HashSet<(int, int, int)>();
            int count = style is DeathStyle.Poison or DeathStyle.Dissolve ? 10 : 3;
            var bag = new int[count];
            int last = -1;
            for (int round = 0; round < 12; round++)
            {
                for (int i = 0; i < bag.Length; ++i)
                {
                    choices.Next(unrelated);
                    bag[i] = choices.Next(style);
                    Assert.AreEqual(replay.Next(style), bag[i], "An unrelated death changed this style's order");
                }
                CollectionAssert.AreEquivalent(System.Linq.Enumerable.Range(0, count), bag);
                Assert.AreNotEqual(last, bag[0]);
                last = bag[bag.Length - 1];
                orders.Add((bag[0], bag[1], bag[2]));
            }
            Assert.Greater(orders.Count, 1);
        }

        // Low, broad body, pointed tail, four feet and an off-centre head.
        static Sprite DeathTestAnimal(int density)
        {
            var texture = new Texture2D(24 * density, 14 * density, TextureFormat.RGBA32, false);
            var pixels = new Color32[texture.width * texture.height];
            for (int i = 0; i < pixels.Length; i++)
            {
                int x = i % texture.width / density, y = i / texture.width / density;
                bool occupied = x >= 5 && x <= 18 && y >= 4 && y <= 9
                    || x >= 16 && x <= 22 && y >= 7 && y <= 11
                    || x >= 1 && x < 5 && y == 9 - x / 2
                    || x >= 5 && x <= 18 && x % 4 <= 1 && y >= 1 && y < 4;
                if (occupied) pixels[i] = new Color32((byte)(36 + x * 8), (byte)(y * 17), 147, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(.45f, .1f), 16 * density, 0, SpriteMeshType.FullRect);
            BodySample.SetLandmarks(sprite, .3f, .59f);
            return sprite;
        }

        // Compare occupied positions over time so recoloring alone cannot pass.
        static HashSet<int> DeathSilhouettes(DeathArt art, SpriteRenderer plane)
        {
            var shapes = new HashSet<int>();
            for (int step = 1; step <= 6; step++)
            {
                art.Paint(art.Duration * step / 10f);
                var frame = plane.sprite.texture.GetPixels32();
                int before = shapes.Count;
                for (int i = 0; i < frame.Length; i++)
                    if (frame[i].a >= 128) shapes.Add(step * frame.Length + i);
                Assert.Greater(shapes.Count, before, $"Empty {art.Style} {art.Variant} at step {step}");
            }
            return shapes;
        }

        [TestCaseSource(nameof(DeathStyles))]
        public void DeathVariationsHaveDistinctMotionAndRemainsAtBothDensities(object value)
        {
            var style = (DeathStyle)value;
            var normal = DeathTestAnimal(1);
            var twice = DeathTestAnimal(2);
            var plane = new GameObject("Test fall", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            try
            {
                using var art = new DeathArt(plane);
                var choices = new DeathVariants(52);
                var replay = new DeathVariants(52);
                var motions = new List<HashSet<int>>();
                var remains = new HashSet<string>();
                for (int i = 0; i < DeathVariants.Count(style); i++)
                {
                    int variant = replay.Next(style);
                    Assert.False(art.Prepare(null, true, style, -1, 0, choices: choices));
                    Assert.True(art.Prepare(normal, true, style, -1, 0, choices: choices));
                    Assert.AreEqual(variant, art.Variant, "A missing sprite consumed a variation");
                    var motion = DeathSilhouettes(art, plane);
                    foreach (var other in motions)
                        Assert.False(other.SetEquals(motion), $"Duplicate motion for {style} {variant}");
                    motions.Add(motion);
                    string pose = art.RestingPixels();
                    var decoded = DeathArt.RestingFrame(pose);
                    Assert.NotNull(decoded);
                    Assert.True(System.Array.Exists(decoded, p => p.a == 255));
                    Assert.True(remains.Add(pose), $"Duplicate remains for {style} {variant}");

                    Assert.True(art.Prepare(twice, true, style, -1, 0, variant));
                    // The renderer commits the corpse before it starts playing the fall.
                    Assert.AreEqual(pose, art.RestingPixels());
                    Assert.True(motion.SetEquals(DeathSilhouettes(art, plane)), $"2x replacement changed {style} {variant}");
                }
            }
            finally
            {
                Object.DestroyImmediate(plane.gameObject);
                foreach (var sprite in new[] { normal, twice })
                {
                    var texture = sprite.texture;
                    Object.DestroyImmediate(sprite);
                    Object.DestroyImmediate(texture);
                }
            }
        }

        [Test]
        public void RepeatedHeatDeathsPlayAllThreeBurnsAndLeaveDifferentRemains()
        {
            using var f = new MeleeFixture();
            var previous = CorpsePart.Factory;
            var burns = new HashSet<string>();
            var remains = new HashSet<string>();
            try
            {
                CorpsePart.Factory = f.Factory;
                for (int i = 0; i < 3; i++)
                {
                    var foe = f.SpawnResident();
                    foe.SetIntProperty("DeathAnimationTake", (int)PyreTake.Source);
                    var spawner = foe.GetPart<CorpsePart>();
                    if (spawner == null) foe.AddPart(spawner = new CorpsePart());
                    spawner.CorpseBlueprint = "CreatureCorpse";
                    spawner.CorpseChance = 100;
                    CombatSystem.ApplyDamage(foe, 70, "Heat", null, f.Zone);
                    f.Tick(.01f);
                    var plane = FallingBody(f);
                    Assert.NotNull(plane);
                    burns.Add(plane.sprite.texture.name);
                    var corpse = spawner.CreatedCorpse;
                    Assert.NotNull(corpse);
                    var pose = corpse.Properties[DeathArt.RestKey];
                    Assert.NotNull(DeathArt.RestingFrame(pose));
                    remains.Add(pose);
                    f.Tick(2f);
                    Assert.Null(FallingBody(f));
                    Assert.True(f.Zone.RemoveEntity(corpse));
                }
                CollectionAssert.AreEquivalent(new[] { "Falling body Burn 0", "Falling body Burn 1", "Falling body Burn 2" }, burns);
                Assert.AreEqual(3, remains.Count);
            }
            finally { CorpsePart.Factory = previous; }
        }
    }
}
