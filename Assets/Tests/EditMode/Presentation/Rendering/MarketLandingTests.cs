using System.Linq;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public class MarketLandingTests
    {
        [Test]
        public void LandingOpensWithIndependentSpriteLayersAndAnimationFrames()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Studies/MarketLanding.unity");
            try
            {
                var roots = scene.GetRootGameObjects();
                var landing = roots.Select(root => root.GetComponent<MarketLanding>()).Single(x => x);
                var layers = roots.SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>()).ToArray();
                Assert.IsTrue(layers.All(r => r.sprite && r.sharedMaterial));
                var sprites = layers.Select(r => r.sprite.name).Distinct().ToList();
                CollectionAssert.IsSubsetOf(new[] { "skiff", "deck", "grain-cask", "tea-chest",
                    "straw-bale", "smoke-rack", "stairs", "derrick", "sling", "handrail" }, sprites);
                foreach (var set in new[] { landing.east, landing.south, landing.north })
                {
                    Assert.AreEqual(4, set.Length);
                    Assert.IsTrue(set.All(s => s && s.rect.size == new Vector2(32, 48)));
                }
                Assert.AreEqual(2, landing.dockhand.Length);
                Assert.AreEqual(5, landing.glints.Length);
                Assert.AreEqual("sling", landing.load.sprite.name);
                Assert.AreEqual(landing.rope.sprite.rect.height, landing.rope.sprite.pivot.y);
                Assert.AreEqual(FilterMode.Point, landing.traveler.sprite.texture.filterMode);
                Assert.AreEqual(32f, landing.traveler.sprite.pixelsPerUnit);
                Assert.AreEqual(MarketLanding.Position(288, 133), landing.traveler.transform.position);
                Assert.AreEqual(MarketLanding.Position(352, 121), landing.porter.transform.position);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void RoadConnectsToTheDockWithoutWalkingOnWaterOrFreight()
        {
            for (int y = 131; y <= 419; y += 12)
                Assert.IsTrue(MarketLanding.Floor(304, y), "Blocked at y=" + y);
            for (int x = 16; x <= 624; x += 16)
                Assert.IsTrue(MarketLanding.Floor(x, 359), "Blocked at x=" + x);
            Assert.IsFalse(MarketLanding.Floor(256, 203));
            Assert.IsFalse(MarketLanding.Floor(352, 203));
            Assert.IsFalse(MarketLanding.Floor(160, 167));
            Assert.IsFalse(MarketLanding.Floor(400, 167));
            Assert.IsFalse(MarketLanding.Floor(464, 155));
            Assert.IsFalse(MarketLanding.Floor(304, 119));
            Assert.IsFalse(MarketLanding.Floor(352, 167));
            Assert.IsTrue(MarketLanding.Floor(336, 167));
        }
    }
}
