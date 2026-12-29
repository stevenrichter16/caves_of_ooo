using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("ReedbackGrazer", "11.3", false)]
        [TestCase("ReedbackGrazer", "11.3", true)]
        [TestCase("GinFrog", "16.8", false)]
        [TestCase("GinFrog", "16.8", true)]
        public void WildlifeContactUsesTheNativeBodyAtRestAndDuringIdles(string id, string address, bool legacy)
        {
            zone = Attach("Overworld." + address + ".0");
            Add("Grass");
            var actor = Add(id);
            var cell = zone.GetCell(X, Y);
            if (legacy) actor.SetIntProperty("WildlifeDetail", 3);
            using var paint = new Paint(world, zone);
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var advance = typeof(EnvironmentSpriteRenderer).GetMethod("AdvanceStaticAfflictions", I);
            int step = 100000;
            void Sample() => advance.Invoke(env, new object[] { ++step });

            Sample();
            var rest = paint.At(X, Y);
            Assert.AreEqual(16, rest.sprite.pixelsPerUnit);
            Assert.AreEqual(16, rest.sprite.rect.width);
            var dagger = ToolFieldGuide.ResolveMeleeWeapon(content.Factory.CreateEntity("Dagger"));
            var hit = new MeleeImpact(dagger.Contact, Vector2.right, false, ThrustMaterial.Flesh, 0, dagger);
            Vector2 Strike()
            {
                var visible = paint.At(X, Y);
                Assert.AreSame(rest.sprite, env.DisclosedBody(actor, cell));
                env.HoldMeleeHit(actor, cell, false);
                Assert.IsTrue(env.TryMeleeEntry(actor, cell, Vector2.right, false, out var entry));
                Assert.AreSame(visible, paint.At(X, Y), "Keep the visible pose during windup");
                env.AdvanceMeleeHit(hit.Shift, hit.Progress, hit.Contact, hit);
                Assert.NotNull(env.MeleeSurface);
                Assert.AreSame(env.MeleeSurface.Tile, paint.At(X, Y));
                Assert.IsTrue(env.MeleeSurface.Covers(0, 0));
                env.ReleaseMeleeHit();
                Assert.AreSame(visible, paint.At(X, Y));
                return entry;
            }

            var restingEntry = Strike();
            for (int i = 0; i < 100 && paint.At(X, Y) == rest; ++i) Sample();
            var first = paint.At(X, Y);
            Assert.AreNotSame(rest, first, "Expected a natural idle");
            for (int i = 0; i < FieldBehaviorArt.Frames / 2; ++i) Sample();
            var idle = paint.At(X, Y);
            Assert.AreNotSame(first, idle);
            Assert.AreEqual(16, idle.sprite.pixelsPerUnit);
            Assert.AreEqual(new Vector2(32, 32), idle.sprite.rect.size);
            Assert.AreEqual(restingEntry, Strike());
        }
    }
}
