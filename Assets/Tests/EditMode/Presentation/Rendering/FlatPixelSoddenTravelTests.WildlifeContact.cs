using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void WildlifeMeleeRepaintCannotResumeAnInterruptedIdle(bool full)
        {
            zone = Attach("Overworld.11.3.0");
            Add("Grass");
            var actor = Add("ReedbackGrazer");
            var cell = zone.GetCell(X, Y);
            using var paint = new Paint(world, zone);
            paint.Step();
            var rest = paint.At(X, Y);
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var sample = WildlifeSampler(paint);

            // Align recovery with the painter's real clock. A dagger takes
            // six body steps. Its visible victim need not move or acquire a target.
            var reference = new FieldBehaviorArt.Watch(actor);
            int delay = 0;
            while (delay <= 75 && reference.Sample(cell, delay, 0, false) < 0) ++delay;
            Assert.That(delay, Is.InRange(25, 75));
            int now = AfflictionPose.ClockStep;
            int first = now - 6 - 13 - delay;
            sample(first - 14);
            for (int step = first; step <= now - 6; ++step) sample(step);
            var held = paint.At(X, Y);
            Assert.AreEqual(13, WildlifeIndex(held) % 36);
            actor.GetStat("Hitpoints").BaseValue--;
            env.HoldMeleeHit(actor, cell, false);

            // A paid action repaints the held drawing before the next 12 Hz sample.
            if (full) paint.Renderer.MarkDirty();
            else paint.Dirty(X, Y);
            paint.Step();
            Assert.AreSame(held, paint.At(X, Y));
            var dagger = ToolFieldGuide.ResolveMeleeWeapon(content.Factory.CreateEntity("Dagger"));
            var hit = new MeleeImpact(dagger.Contact, Vector2.right, false, ThrustMaterial.Flesh, 0, dagger);
            env.AdvanceMeleeHit(hit.Shift, hit.Progress, hit.Contact, hit);
            Assert.AreSame(env.MeleeSurface.Tile, paint.At(X, Y));
            for (int step = now - 5; step <= now; ++step) sample(step);
            env.ReleaseMeleeHit();
            Assert.AreSame(held, paint.At(X, Y));
            paint.Step();
            Assert.AreSame(rest, paint.At(X, Y), "Discard the interrupted performance on recovery");
            for (int i = 1; i < delay; ++i)
            {
                sample(now + i);
                Assert.AreSame(rest, paint.At(X, Y));
            }
            sample(now + delay);
            Assert.AreEqual(0, WildlifeIndex(paint.At(X, Y)) % 36);
        }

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
