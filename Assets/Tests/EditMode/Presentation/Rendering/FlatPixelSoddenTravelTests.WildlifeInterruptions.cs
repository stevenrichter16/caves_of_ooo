using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("Riverwarden")]
        [TestCase("GlasspaneFrog")]
        public void WildlifeSwimmingKeepsTheDisclosedGorgeBedAndItsNeighbors(string swimmer)
        {
            zone = Attach("Overworld.3.1.0");
            Assert.True(PeatWorksRelief.IsGorge(zone));
            Add("TepuiStone");
            Add("TepuiStone", X + 1);
            var pool = Add("SprayPool");
            Add("SprayPool", X + 1);
            var liquid = pool.GetPart<LiquidPoolPart>();
            int volume = liquid.Volume;
            Assert.Greater(volume, 0);
            using var paint = new Paint(world, zone);
            int Frame(int x)
            {
                var sprite = paint.GroundAt(x, Y).sprite;
                Assert.AreEqual("Peat Works relief", sprite.texture.name);
                return PeatWorksPalette.LocalFrame(sprite.rect);
            }
            void AssertWater(int x, int mask)
            {
                int frame = Frame(x);
                Assert.That(frame, Is.InRange(PeatWorksPalette.Spray, PeatWorksPalette.QuietSpray - 1));
                Assert.AreEqual(mask, (frame - PeatWorksPalette.Spray) / 4 % 16);
                Assert.AreEqual(SeenTerrain.CaveBasin, zone.LastSeenTerrain[Y * Zone.Width + x]);
            }
            void UpdatePool()
            {
                paint.Dirty(X, Y);
                paint.Step();
            }

            paint.Step();
            AssertWater(X, 13);
            AssertWater(X + 1, 7);
            var before = zone.TileState.ToSaveString();
            var creature = Add(swimmer);
            UpdatePool();
            Assert.NotNull(paint.At(X, Y));
            AssertWater(X, 13);
            AssertWater(X + 1, 7);
            paint.Renderer.MarkDirty();
            paint.Step();
            AssertWater(X, 13);
            AssertWater(X + 1, 7);

            zone.GetCell(X, Y).IsVisible = false;
            UpdatePool();
            AssertWater(X + 1, 15);
            liquid.Volume = 0;
            UpdatePool();
            AssertWater(X + 1, 15);
            Assert.AreEqual(SeenTerrain.CaveBasin, zone.LastSeenTerrain[Y * Zone.Width + X]);
            zone.GetCell(X, Y).IsVisible = true;
            UpdatePool();
            Assert.AreEqual(PeatWorksPalette.QuietSpray + 13, Frame(X));
            Assert.AreEqual(SeenTerrain.CaveBasin, zone.LastSeenTerrain[Y * Zone.Width + X]);
            AssertWater(X + 1, 7);
            liquid.Volume = volume;
            Assert.True(zone.RemoveEntity(creature));
            UpdatePool();
            AssertWater(X, 13);
            AssertWater(X + 1, 7);
            Assert.AreEqual(before, zone.TileState.ToSaveString());

            // Remember the material, independent of the animal or stock.
            var saved = PeatWorksMap.BindForSave(manager, null);
            Assert.NotNull(saved);
            zone.LastSeenTerrain = null;
            PeatWorksMap.Restore(manager, saved);
            Assert.AreEqual(SeenTerrain.CaveBasin, zone.LastSeenTerrain[Y * Zone.Width + X]);
            Assert.AreEqual(SeenTerrain.CaveBasin, zone.LastSeenTerrain[Y * Zone.Width + X + 1]);
        }

        [Test]
        public void WildlifeRiverwardenRespondsToTheRealBedWithoutMoving()
        {
            zone = Attach("Overworld.16.8.0");
            Add("Grass");
            var pool = Add("WaterPuddle").GetPart<LiquidPoolPart>();
            var animal = Add("Riverwarden");
            using var paint = new Paint(world, zone);
            paint.Step();
            var rest = paint.At(X, Y);
            var sample = WildlifeSampler(paint);
            int step = 100000;

            void CheckBed(params int[] allowed)
            {
                var seen = new HashSet<int>();
                sample(++step);
                Assert.AreSame(rest, paint.At(X, Y), "Changing the bed must interrupt a pose");
                for (int i = 0; i < 1900; ++i)
                {
                    sample(++step);
                    var tile = paint.At(X, Y);
                    if (tile == rest) continue;
                    int index = WildlifeIndex(tile);
                    seen.Add(index / 36);
                    if (seen.Count >= allowed.Length && index % 36 == 18) break;
                }
                CollectionAssert.AreEquivalent(allowed, seen);
                Assert.AreSame(zone.GetCell(X, Y), zone.GetEntityCell(animal));
            }

            int full = pool.Volume;
            CheckBed(0, 1, 2, 3, 4, 5, 6, 7, 8, 9);
            pool.Volume = 0;
            CheckBed(0, 3, 4, 5, 7, 9);
            pool.Volume = full;
            CheckBed(0, 1, 2, 3, 4, 5, 6, 7, 8, 9);
            zone.TileState.AddCold(X, Y, 1);
            CheckBed(0, 3, 4, 5, 7, 9);
        }

        [Test]
        public void WildlifeCloverTugLeavesFoodForOneRealGraze()
        {
            zone = Attach("Overworld.11.3.0");
            Add("Grass");
            var animal = Add("ReedbackGrazer");
            var meal = Add("RipeCropRow", X + 1, Y);
            var reserve = Add("RipeCropRow", X + 2, Y);
            var grazer = animal.GetPart<SpreadGrazerPart>();
            Assert.True(grazer.ConfigureForage(zone, meal, reserve));
            using var paint = new Paint(world, zone);
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            typeof(EnvironmentSpriteRenderer).GetMethod("OnEnable", I).Invoke(env, null);
            var respond = typeof(EnvironmentSpriteRenderer).GetMethod("AdvanceWildlife", I);
            var sample = WildlifeSampler(paint);
            var rest = paint.At(X, Y);
            int step = 100000;
            animal.SetIntProperty("WildlifeStudy", 1);
            for (int i = 0; i < 55; ++i) sample(++step);
            Assert.AreEqual(18, WildlifeIndex(paint.At(X, Y)));
            Assert.False(grazer.Fed);
            Assert.False(meal.GetPart<FieldHarvestPart>().Harvested);
            Assert.True(grazer.TakeIdleAction(animal.GetPart<BrainPart>(), zone));
            Assert.True(grazer.Fed);
            Assert.True(meal.GetPart<FieldHarvestPart>().Harvested);
            animal.SetIntProperty("WildlifeStudy", 0, removeIfZero: true);
            respond.Invoke(env, new object[] { .22f });
            sample(++step);
            Assert.AreEqual("Wildlife pose", paint.At(X, Y).sprite.texture.name);
            respond.Invoke(env, new object[] { .9f });
            sample(++step);
            Assert.AreSame(rest, paint.At(X, Y));
            Assert.False(reserve.GetPart<FieldHarvestPart>().Harvested);
        }

        [TestCase("cell")]
        [TestCase("full")]
        [TestCase("pause")]
        [TestCase("zone")]
        public void WildlifeUninterruptedRepaintKeepsTimeButRediscoveryRestarts(string interruption)
        {
            zone = Attach("Overworld.2.3.0");
            Add("Grass");
            var animal = Add("CaveBat");
            using var paint = new Paint(world, zone);
            paint.Step();
            var sample = WildlifeSampler(paint);
            // Align a known mid-gesture frame with the painter's clock. An
            // arbitrary future step would hide stale playback by rewinding it.
            int now = AfflictionPose.ClockStep;
            sample(now - 19);
            animal.SetIntProperty("WildlifeStudy", 3);
            for (int t = now - 18; t <= now; ++t) sample(t);
            var before = paint.At(X, Y);
            Assert.AreEqual(2 * 36 + 18, WildlifeIndex(before));

            void Repaint()
            {
                if (interruption == "full") paint.Renderer.MarkDirty();
                else paint.Dirty(X, Y);
                paint.Step();
            }

            Repaint();
            Assert.AreSame(before, paint.At(X, Y), "Repainting a visible actor must preserve its phase");
            if (interruption == "zone")
            {
                var home = zone;
                zone = Attach("Overworld.6.5.0");
                Add("Grass");
                var other = Add("GiantSpider");
                paint.Renderer.SetZone(zone);
                paint.Step();
                Assert.AreSame(other, View().Owner);
                Assert.AreEqual("wild_giant_spider", paint.At(X, Y).sprite.texture.name);
                manager.SetActiveZone(home);
                zone = home;
                paint.Renderer.SetZone(zone);
            }
            else if (interruption == "pause")
            {
                paint.Renderer.Paused = true;
                paint.Step();
                Assert.IsNull(paint.At(X, Y));
                paint.Renderer.Paused = false;
            }
            else
            {
                zone.GetCell(X, Y).IsVisible = false;
                Repaint();
                Assert.AreNotSame(before, paint.At(X, Y));
                zone.GetCell(X, Y).IsVisible = true;
            }

            Repaint();
            Assert.AreSame(animal, View().Owner);
            Assert.AreEqual(2 * 36, WildlifeIndex(paint.At(X, Y)));
        }

        [Test]
        public void WildlifeDisabledRendererDoesNotReuseAPoseBeforeTheNextPaint()
        {
            zone = Attach("Overworld.2.3.0");
            Add("Grass");
            Add("CaveBat").SetIntProperty("WildlifeStudy", 3);
            using var paint = new Paint(world, zone);
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var sample = WildlifeSampler(paint);
            int now = AfflictionPose.ClockStep;
            for (int step = now - 18; step <= now - 4; ++step) sample(step);
            Assert.AreEqual(86, WildlifeIndex(paint.At(X, Y)));
            typeof(EnvironmentSpriteRenderer).GetMethod("OnDisable", I).Invoke(env, null);
            typeof(EnvironmentSpriteRenderer).GetMethod("OnEnable", I).Invoke(env, null);
            sample(now - 3);
            Assert.AreEqual(72, WildlifeIndex(paint.At(X, Y)));
            sample(now);
            Assert.AreEqual(75, WildlifeIndex(paint.At(X, Y)));
            paint.Dirty(X, Y);
            paint.Step();
            Assert.AreEqual(75, WildlifeIndex(paint.At(X, Y)));
        }

        [Test]
        public void WildlifeInjuryTargetAndMovementInterruptThePose()
        {
            zone = Attach("Overworld.2.3.0");
            Add("Grass");
            Add("Grass", X + 1, Y);
            var animal = Add("PrickleBrowGecko");
            var foe = Add("Player", X + 3, Y);
            using var paint = new Paint(world, zone);
            paint.Step();
            var sample = WildlifeSampler(paint);
            var rest = paint.At(X, Y);
            var hp = animal.GetStat("Hitpoints");
            var brain = animal.GetPart<BrainPart>();
            int step = 100000;
            animal.SetIntProperty("WildlifeStudy", 4);
            void AtMidpoint()
            {
                for (int i = 0; i <= 18; ++i) sample(++step);
                Assert.AreEqual(3 * 36 + 18, WildlifeIndex(paint.At(X, Y)));
            }
            AtMidpoint();
            hp.BaseValue = 1;
            sample(++step);
            Assert.AreEqual("Wounded pose", paint.At(X, Y).sprite.texture.name);
            hp.BaseValue = hp.Max;
            AtMidpoint();
            brain.Target = foe;
            sample(++step);
            Assert.AreSame(rest, paint.At(X, Y));
            brain.Target = null;
            AtMidpoint();
            Assert.True(zone.MoveEntity(animal, X + 1, Y));
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            env.MoveTileActor(animal, zone, X, Y, X + 1, Y, false);
            var replacement = Add("SimaSteward");
            paint.Dirty(X, Y);
            paint.Dirty(X + 1, Y);
            paint.Step();
            Assert.AreSame(rest, paint.At(X + 1, Y), "A travelling body cannot perform an idle");
            Assert.AreSame(replacement, View().Owner);
            Assert.AreEqual("wild_sima_steward", paint.At(X, Y).sprite.texture.name);
        }
    }
}
