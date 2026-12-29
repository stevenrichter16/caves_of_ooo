using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("Player", false)]
        [TestCase("Reedfrog", true)]
        [TestCase("Shambler", false)]
        public void WaterStepsFollowCommittedMovementAndFadeBetweenTurns(string blueprint, bool small)
        {
            var pool = Add("MirePool").GetPart<LiquidPoolPart>();
            Add("Grass", X-1, Y);
            var walker = Add(blueprint, X-1, Y);
            using var paint = new Paint(world, zone);
            var ground = paint.Renderer.BgTilemap.gameObject.AddComponent<TilemapRenderer>();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var actors = paint.Renderer.gameObject.AddComponent<AnimatedEntityRenderer>();
            try
            {
                actors.Init(null);
                actors.SetZone(zone);
                actors.SetFlatPixelMode(true);
                actors.WorkTerrain = env;
                actors.TileActorMoved = env.MoveTileActor;
                env.SetFlatActorObserver(actors.ObserveFlatCell);
                paint.Step();
                Assert.True(MovementSystem.TryMove(walker, zone, 1, 0));
                paint.Step();
                var mat = ground.sharedMaterial;
                float now = Mathf.Floor(Time.unscaledTime*24)/24;
                float Count() => mat.GetFloat("_StepCount");
                Assert.Zero(Count(), "The foot has not landed yet.");
                long writes = EnvironmentSpriteRenderer.Perf.TilemapWrites;
                var tick = WorldClock.CurrentTick;
                var volume = pool.Volume;
                void Advance(float elapsed, float delta)
                {
                    actors.AdvancePresentation(delta);
                    Write(env, "_walkClock", elapsed);
                    env.TileActorOffset(walker, zone.GetEntityCell(walker), out _, out _);
                    env.WindFrame(now + elapsed);
                }
                Advance(.12f, .12f);
                Assert.AreEqual(small ? 0 : 1, Count());
                Advance(.20f, .08f);
                Assert.AreEqual(1, Count());
                var early = mat.GetVectorArray("_StepRings")[0];
                Assert.That(early.x, Is.EqualTo(X*16+7));
                Assert.That(early.y, Is.EqualTo((Zone.Height-1-Y)*24+3));
                Advance(.50f, .30f);
                var late = mat.GetVectorArray("_StepRings")[0];
                Assert.Greater(late.z, early.z);
                Assert.Less(late.w, early.w);
                env.WindFrame(now + 1.1f);
                Assert.Zero(Count());
                Assert.AreEqual(writes, EnvironmentSpriteRenderer.Perf.TilemapWrites);
                Assert.AreEqual(tick, WorldClock.CurrentTick);
                Assert.AreEqual(volume, pool.Volume);
            }
            finally
            {
                typeof(AnimatedEntityRenderer).GetMethod("OnDestroy", I).Invoke(actors, null);
            }
        }

        [Test]
        public void WaterStepsStayWithThePoolAcrossAnExitAndStopOnDrain()
        {
            var pool = Add("MirePool").GetPart<LiquidPoolPart>();
            Add("Grass", X+1, Y);
            var walker = Add("Player");
            using var paint = new Paint(world, zone);
            paint.Renderer.BgTilemap.gameObject.AddComponent<TilemapRenderer>();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var overlay = paint.Renderer.transform.parent.Find("EnvironmentSpriteTilemap").GetComponent<TilemapRenderer>();
            paint.Step();
            Assert.True(zone.MoveEntity(walker, X+1, Y));
            env.TerrainStep(walker, zone, X, Y, X+1, Y);
            paint.Dirty(X, Y);
            paint.Dirty(X+1, Y);
            paint.Step();
            env.WindFrame(Time.unscaledTime + .17f);
            var mat = overlay.sharedMaterial;
            Assert.AreEqual(1, mat.GetFloat("_StepCount"));
            Assert.That(mat.GetVectorArray("_StepRings")[0].x, Is.InRange(X*16f, X*16f+15));
            pool.Volume = 0;
            paint.Dirty(X, Y);
            paint.Step();
            Assert.Zero(mat.GetFloat("_StepCount"));
        }

        [Test]
        public void WaterStepsOverlapAndClearWhenTheSceneIsHidden()
        {
            Add("MirePool");
            Add("MirePool", X+1, Y);
            var a = Add("Player");
            var b = Add("Reedfrog", X+1, Y);
            using var paint = new Paint(world, zone);
            var ground = paint.Renderer.BgTilemap.gameObject.AddComponent<TilemapRenderer>();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            paint.Step();
            env.TerrainStep(a, zone, X, Y-1, X, Y);
            env.WindFrame(1);
            env.TerrainStep(b, zone, X+2, Y+1, X+1, Y);
            env.WindFrame(1.2f);
            var mat = ground.sharedMaterial;
            Assert.AreEqual(2, mat.GetFloat("_StepCount"));
            var rings = mat.GetVectorArray("_StepRings");
            Assert.Less(rings[0].x, rings[1].x);
            Assert.Greater(rings[0].z, rings[1].z);
            env.HideWind();
            Assert.Zero(mat.GetFloat("_StepCount"));
            env.ObserveWind(zone, Vector2.left, true, 23, 1.3f);
            env.WindFrame(1.3f);
            Assert.Zero(mat.GetFloat("_StepCount"));
        }

        [Test]
        public void WaterStepsIgnoreDryCellsHiddenWalkersFlightsAndJumps()
        {
            Add("MirePool");
            Add("Grass", X-1, Y);
            var walker = Add("Player");
            using var paint = new Paint(world, zone);
            var ground = paint.Renderer.BgTilemap.gameObject.AddComponent<TilemapRenderer>();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            paint.Step();
            env.TerrainStep(walker, zone, X-1, Y, X-1, Y);
            env.TerrainStep(walker, zone, X-2, Y, X, Y);
            env.TerrainStep(walker, zone, X-2, Y, X-1, Y);
            walker.GetPart<RenderPart>().Visible = false;
            env.TerrainStep(walker, zone, X-1, Y, X, Y);
            walker.GetPart<RenderPart>().Visible = true;
            walker.SetTag("Flying");
            env.TerrainStep(walker, zone, X-1, Y, X, Y);
            env.WindFrame(1);
            env.WindFrame(1.3f);
            Assert.Zero(ground.sharedMaterial.GetFloat("_StepCount"));
        }
    }
}
