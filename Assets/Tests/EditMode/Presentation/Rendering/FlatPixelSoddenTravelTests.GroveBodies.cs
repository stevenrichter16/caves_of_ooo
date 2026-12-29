using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [Test]
        public void GroveBodyLightFollowsSkyWithoutRetintingTheShadowOrChangingPoses()
        {
            zone = Attach("Overworld.0.5.0");
            var player = Add("Player");
            var dog = Add("PetDog", X+1, Y);
            var grid = new GameObject("Grove body exposure");
            var actors = new GameObject("Pooled bodies").AddComponent<AnimatedEntityRenderer>();
            try
            {
                actors.Init((_,__,___) => Color.white);
                actors.SetFlatPixelMode(true);
                actors.SetZone(zone);
                Assert.True(actors.ObserveFlatCell(zone, player, X, Y));
                var body = actors.NearbyBody(zone, player);
                var plain = body.sharedMaterial;
                var pose = body.sprite;
                var shadow = body.transform.parent.Find("Shadow").GetComponent<SpriteRenderer>();

                using var air = new RegionalAtmosphere(grid.transform) { GroveActors = actors };
                air.Present(zone, 3010, 10, true);
                var sky = grid.GetComponentInChildren<SpriteRenderer>();
                var lit = body.sharedMaterial;
                Assert.AreEqual("Hidden/CavesOfOoo/GroveBody", lit.shader.name);
                Assert.AreSame(sky.sprite.texture, lit.GetTexture("_Exposure"));
                Assert.AreSame(plain, shadow.sharedMaterial);
                Assert.AreSame(pose, body.sprite);
                Assert.True(actors.ObserveFlatCell(zone, dog, X+1, Y));
                var companion = actors.NearbyBody(zone, dog);
                Assert.AreSame(lit, companion.sharedMaterial, "A later arrival shares the live field.");

                air.Present(zone, 9010, 11, true);
                var night = lit.GetVector("_GroveLight");
                Assert.AreEqual(sky.sharedMaterial.GetVector("_GroveLight"), night);
                Assert.Greater(night.x, .9f);
                var revision = sky.sprite.texture.updateCount;
                air.Present(zone, 9010, 12, false);
                Assert.AreEqual(revision, sky.sprite.texture.updateCount);
                Assert.Greater(lit.GetVector("_GroveLight").w, night.w);

                air.Suspend();
                Assert.AreSame(plain, body.sharedMaterial);
                Assert.AreSame(plain, companion.sharedMaterial);
                air.Present(zone, 9010, 13, false);
                Assert.AreSame(lit, body.sharedMaterial);
                air.Present(Attach(Crossing), 9010, 14, true);
                Assert.AreSame(plain, body.sharedMaterial);
                Assert.AreSame(plain, companion.sharedMaterial);
            }
            finally
            {
                Object.DestroyImmediate(actors.gameObject);
                Object.DestroyImmediate(grid);
            }
        }
    }
}
