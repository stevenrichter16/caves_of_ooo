using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;
using Perf = CavesOfOoo.Rendering.EnvironmentSpriteRenderer.Perf;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelGrovelandsMaterialsTests
    {
        Entity LandmarkTree(GroveLandmark form)
        {
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 0; dy++) Add("Grass", X + dx, Y + dy);
            var tree = Add("Tree");
            tree.SetIntProperty(GrovelandsLandmarks.Key, (int)form);
            return tree;
        }

        static int BodyFrame(Paint paint) => PeatWorksPalette.LocalFrame(paint.At(X, Y).sprite.rect);

        static void AssertLandmark(Paint paint, GroveLandmark form)
        {
            Assert.AreEqual(PeatWorksPalette.LandmarkBody(form, true), BodyFrame(paint), "Root");
            for (int dx = -1; dx <= 1; dx++)
            {
                var leaf = LeafAt(paint, X + dx, Y - 1);
                Breeze(leaf);
                Assert.AreEqual(PeatWorksPalette.LandmarkCrown(form, dx, true, true),
                    PeatWorksPalette.LocalFrame(leaf.sprite.rect), "Branch " + dx);
            }
        }

        [TestCase((int)GroveLandmark.Hollow)]
        [TestCase((int)GroveLandmark.Yoke)]
        [TestCase((int)GroveLandmark.Bells)]
        [TestCase((int)GroveLandmark.Gleaner)]
        [TestCase((int)GroveLandmark.HighWater)]
        public void GroveLandmarkFoldsAtFogAndLeavesWithTheOwner(int identity)
        {
            var form = (GroveLandmark)identity;
            var tree = LandmarkTree(form);
            using var paint = new Paint(world, zone);
            paint.Step();
            AssertLandmark(paint, form);
            zone.GetCell(X - 1, Y - 1).IsVisible = false;
            paint.Dirty(X - 1, Y - 1);
            paint.Step();
            Assert.IsNull(LeafAt(paint, X - 1, Y - 1));
            Assert.AreEqual(PeatWorksPalette.LandmarkCrown(form, 0, false, true),
                PeatWorksPalette.LocalFrame(LeafAt(paint, X, Y - 1).sprite.rect));
            zone.GetCell(X, Y - 1).IsVisible = false;
            paint.Dirty(X, Y - 1);
            paint.Step();
            Assert.AreEqual(PeatWorksPalette.LandmarkBody(form, false), BodyFrame(paint));
            Assert.IsNull(LeafAt(paint, X + 1, Y - 1));
            zone.GetCell(X, Y - 1).IsVisible = zone.GetCell(X - 1, Y - 1).IsVisible = true;
            paint.Dirty(X, Y - 1);
            paint.Step();
            AssertLandmark(paint, form);
            Assert.True(zone.RemoveEntity(tree));
            paint.Dirty(X, Y);
            paint.Step();
            for (int dx = -1; dx <= 1; dx++) Assert.IsNull(LeafAt(paint, X + dx, Y - 1));
        }

        [Test]
        public void GroveLandmarkSpokesYieldToThePlayerButStillCoverAnEnemy()
        {
            LandmarkTree(GroveLandmark.Gleaner);
            var player = Add("Player", X, Y - 1);
            using var paint = new Paint(world, zone);
            paint.Step();
            var top = paint.Renderer.transform.parent.Find("Foreground branches").GetComponent<Tilemap>();
            var at = new Vector3Int(X, Zone.Height - Y, 0);
            Assert.Less(top.GetColor(at).a, .1f);
            Assert.AreEqual(1f, top.GetColor(at + Vector3Int.right).a);
            Assert.True(zone.RemoveEntity(player));
            Add("SariSnake", X, Y - 1);
            paint.Dirty(X, Y - 1);
            paint.Step();
            Assert.Greater(top.GetColor(at).a, .8f);
            AssertLandmark(paint, GroveLandmark.Gleaner);
        }

        [Test]
        public void GroveLandmarkBellsTrackDangerWithoutAnExtraTurnOrFullRepaint()
        {
            LandmarkTree(GroveLandmark.Bells);
            var player = Add("Player", X - 2, Y - 1);
            var beast = Add("Mosshulk", X + 11, Y);
            beast.GetPart<BrainPart>().SetPersonallyHostile(player, false);
            using var paint = new Paint(world, zone);
            paint.Renderer.PlayerEntity = player;
            paint.Renderer.FovRadius = 5;
            paint.Step();
            AssertLandmark(paint, GroveLandmark.Bells);
            long full = Perf.FullPasses;
            Assert.True(zone.MoveEntity(beast, X + 10, Y));
            paint.Step();
            AssertLandmark(paint, GroveLandmark.Alarm);
            Assert.False(zone.GetEntityCell(beast).IsVisible);
            long increments = Perf.IncrementalPasses;
            paint.Step();
            Assert.AreEqual(increments, Perf.IncrementalPasses, "A steady warning must not repaint.");
            var health = beast.GetStat("Hitpoints");
            int alive = health.BaseValue;
            health.BaseValue = 0;
            paint.Step();
            AssertLandmark(paint, GroveLandmark.Bells);
            health.BaseValue = alive;
            paint.Step();
            AssertLandmark(paint, GroveLandmark.Alarm);
            Assert.True(zone.RemoveEntity(beast));
            paint.Step();
            AssertLandmark(paint, GroveLandmark.Bells);
            Assert.AreEqual(full, Perf.FullPasses);
        }
    }
}
