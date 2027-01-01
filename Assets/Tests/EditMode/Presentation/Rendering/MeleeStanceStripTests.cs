using System;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using Motion = CavesOfOoo.Rendering.ToolFieldGuide.MeleeMotion;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed class MeleeStanceStripTests
    {
#if ENABLE_MONO && !ENABLE_IL2CPP && (UNITY_EDITOR || UNITY_STANDALONE)
        [Test]
        public void MonoPreparationResolvesEveryMethodWithoutStartingCombat()
        {
            int attacks = 0;
            var prior = EntityVisualHooks.AttackCallback;
            var random = UnityEngine.Random.state;
            try
            {
                EntityVisualHooks.AttackCallback = (_, _, _) => attacks++;
                foreach (var target in MeleeCodePreparation.Targets)
                    Assert.IsTrue(MeleeCodePreparation.Prepare(target), target.Owner.Name + "." + target.Method);
                foreach (var target in MeleeCodePreparation.WalkingTargets)
                    Assert.IsTrue(MeleeCodePreparation.Prepare(target), target.Owner.Name + "." + target.Method);
                var before=Diagnostics.Diag.Snapshot();
                using (Diagnostics.Diag.WithCause("pending"))
                {
                    foreach(var target in MeleeCodePreparation.DesertTargets)
                        Assert.True(MeleeCodePreparation.Prepare(target),target.Owner.Name+"."+target.Method);
                    var steps=MeleeCodePreparation.DesertSteps();
                    int count=0;
                    while(steps.MoveNext()) Assert.Less(++count,40);
                    Assert.GreaterOrEqual(count,MeleeCodePreparation.DesertTargets.Length+1);
                    Assert.AreEqual("pending",Diagnostics.Diag.CurrentCause);
                }
                CollectionAssert.AreEqual(before,Diagnostics.Diag.Snapshot());
                Assert.Zero(attacks);
                Assert.AreEqual(random, UnityEngine.Random.state);
            }
            finally
            {
                EntityVisualHooks.AttackCallback = prior;
                UnityEngine.Random.state = random;
            }
        }
#endif

        [TestCase("Sprites/Environment/gin_frog", 16)]
        [TestCase("Sprites/Environment/helmwood_frog", 16)]
        [TestCase("Sprites/Environment/glass_scorpion", 16)]
        [TestCase("Sprites/Live16x24/reedfrog", 24)]
        [TestCase("Sprites/Live16x24/bandfrog", 24)]
        public void ContactReadsSmallCreatureBodiesWithoutGpuReadback(string path, int height)
        {
            var texture = Resources.Load<Texture2D>(path);
            Assert.IsTrue(texture && texture.isReadable, path);
            Assert.AreEqual((16, height), (texture.width, texture.height));
            var sprite = Sprite.Create(texture, new Rect(0, 0, 16, height),
                new Vector2(.5f, .5f), 16, 0, SpriteMeshType.FullRect);
            try
            {
                using var body = new BodySample();
                Assert.IsTrue(body.Read(sprite));
                Assert.AreEqual((16, height), (body.Width, body.Height));
                Assert.IsNull(typeof(BodySample).GetField("readback",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(body));
            }
            finally { UnityEngine.Object.DestroyImmediate(sprite); }
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void FirstSwingCreatesOnlyItsOwnFramesAndReleasesAllVisitedStrips(bool peat, bool north)
        {
            Sprite ready;
            Texture2D fists, blade;
            using (var bodies = new PeatWorksFigures.MeleeBodies(peat, north))
            {
                ready = bodies[Motion.UnarmedStrike, 0];
                fists = ready.texture;
                Assert.AreEqual(28 * 10, fists.width);
                Assert.AreEqual(26, fists.height);
                Assert.AreEqual(FilterMode.Point, fists.filterMode);
                Assert.IsFalse(fists.isReadable);
                Assert.AreSame(fists, bodies[Motion.UnarmedStrike, 9].texture);
                var frames = (Sprite[])typeof(PeatWorksFigures.MeleeBodies)
                    .GetField("frames", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(bodies);
                Assert.AreEqual(10, Array.FindAll(frames, sprite => sprite != null).Length);
                blade = bodies[Motion.BladeArc, 16].texture;
                Assert.AreNotSame(fists, blade);
                Assert.AreSame(ready, bodies[Motion.UnarmedStrike, 0]);

                // Exercise every authored row, including the separate dagger
                // contact poses and the 16 dedicated melee skill animations.
                foreach (Motion motion in Enum.GetValues(typeof(Motion))) Check(bodies[motion, 0]);
                foreach (MeleeAbility ability in Enum.GetValues(typeof(MeleeAbility))) Check(bodies.Blade(ability, 0));
                Check(bodies.Dagger(0));
                Assert.AreEqual(334, Array.FindAll(frames, sprite => sprite != null).Length);
            }
            Assert.IsTrue(ready == null && fists == null && blade == null);
        }

        private static void Check(Sprite sprite)
        {
            Assert.AreEqual(new Vector2(28, 26), sprite.rect.size);
            Assert.AreEqual(new Vector2(14, 0), sprite.pivot);
            Assert.AreEqual(16, sprite.pixelsPerUnit);
        }
    }
}
