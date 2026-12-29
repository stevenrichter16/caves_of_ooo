using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [Test]
        public void SoddenLightingFollowsOpenWaterUnderWalkersAndDropsItOnDrain()
        {
            var pool = Add("MirePool").GetPart<LiquidPoolPart>();
            var cold = Add("MirePool", X + 1, Y).GetPart<ThermalPart>();
            cold.Temperature = cold.FreezeTemperature;
            using var paint = new Paint(world, zone);
            paint.Renderer.BgTilemap.gameObject.AddComponent<UnityEngine.Tilemaps.TilemapRenderer>();
            paint.Step();
            var mask = paint.Renderer.transform.Find("Passing sky").GetComponent<SpriteRenderer>().sprite.texture;
            Color32 Surface(int x) => mask.GetPixel(x, Zone.Height - 1 - Y);
            Assert.AreEqual(255, Surface(X).r);
            Assert.Zero(Surface(X + 1).r);
            Assert.AreEqual(255, Surface(X + 1).a);

            Add("Player").GetPart<RenderPart>().RenderLayer = 100;
            paint.Dirty(X, Y);
            paint.Step();
            Assert.AreEqual(255, Surface(X).r);
            var uploads = mask.updateCount;
            pool.Volume = 0;
            paint.Dirty(X, Y);
            paint.Step();
            Assert.AreEqual(255, Surface(X).a);
            Assert.Zero(Surface(X).r);
            Assert.Greater(mask.updateCount, uploads);
        }

        [Test]
        public void SoddenLightingClipsReflectionsAtSightShelterAndSpans()
        {
            Add("MirePool");
            using var paint = new Paint(world, zone);
            paint.Step();
            var air = (RegionalAtmosphere)Read(paint.Renderer, "_atmosphere");
            var mask = paint.Renderer.transform.Find("Passing sky").GetComponent<SpriteRenderer>().sprite.texture;
            var ground = zone.GetCell(X, Y);
            void Check(int exposure, int water)
            {
                air.Present(zone, 3010, 1, true);
                Color32 pixel = mask.GetPixel(X, Zone.Height - 1 - Y);
                Assert.AreEqual(exposure, pixel.a);
                Assert.AreEqual(water, pixel.r);
            }

            // Keep the submitted pool in place while the visibility mask changes.
            Check(255, 255);
            ground.IsVisible = false;
            Check(0, 0);
            ground.IsVisible = true;
            ground.IsInterior = true;
            Check(0, 0);
            ground.IsInterior = false;
            Check(255, 255);
            var span = new UpperLevelLayout();
            Assert.True(span.TryAddSurface(X, Y, UpperSupport.Span));
            Assert.True(zone.TryInstallUpperLevel(span));
            var top = zone.GetCell(X, Y, WalkLevel.Upper);
            top.IsVisible = top.Explored = true;
            Check(255, 0);
        }

        [Test]
        public void SoddenLightingUsesOnlyDisclosedSilhouettesAndBurningFires()
        {
            Add("DeadTree", X - 1, Y);
            Add("Reeds");
            var fire = Add("Campfire", X + 1, Y);
            var grid = new GameObject("Marsh sources");
            try
            {
                using var air = new RegionalAtmosphere(grid.transform);
                air.Present(zone, 9010, 0, true);
                var mask = grid.GetComponentInChildren<SpriteRenderer>().sprite.texture;
                Color32 Here(int x) => mask.GetPixel(x, Zone.Height - 1 - Y);
                Assert.AreEqual(255, Here(X - 1).g);
                Assert.AreEqual(255, Here(X).g);
                Assert.Greater(Here(X + 1).b, 0);
                zone.GetCell(X - 1, Y).IsVisible = false;
                zone.GetCell(X, Y).IsInterior = true;
                fire.GetPart<FuelPart>().FuelMass = 0;
                air.Present(zone, 9010, 1, true);
                Assert.Zero(Here(X - 1).g);
                Assert.Zero(Here(X).g);
                Assert.Zero(Here(X + 1).b);
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [Test]
        public void SoddenLightingKeepsMistTravelAcrossFullscreenPagesAfterRainStarts()
        {
            int dry = DryHeight(BiomeType.Sodden, 16, 7);
            int wet = RegionalWeather.NextRainWindow(manager.WorldSeed, BiomeType.Sodden,
                dry / RegionalWeather.WindowTicks) * RegionalWeather.WindowTicks;
            using var paint = new Paint(world, zone);
            paint.Step();
            var air = (RegionalAtmosphere)Read(paint.Renderer, "_atmosphere");
            air.Hide();
            air.Present(zone, dry, 120, true);
            air.Present(zone, wet, 120, true);
            air.Present(zone, wet, 120.5, false);
            var sky = paint.Renderer.transform.Find("Passing sky").GetComponent<SpriteRenderer>();
            var material = sky.sharedMaterial;
            Vector2 Drift()
            {
                var light = material.GetVector("_FenLight");
                return new Vector2(light.z, light.w);
            }
            var start = Drift();
            float cover = material.GetVector("_Wind").z;
            Assert.That(cover, Is.GreaterThan(0f).And.LessThan(1f));
            paint.Renderer.Paused = true;
            paint.Step();
            paint.Step();
            Assert.False(sky.enabled);
            paint.Renderer.Paused = false;
            air.Present(zone, wet, 120.5, false);
            Assert.True(sky.enabled);
            Assert.AreEqual(start, Drift());
            Assert.AreEqual(cover, material.GetVector("_Wind").z);
            air.Present(zone, wet, 121.5, false);
            Assert.AreEqual(4.2f, Vector2.Distance(start, Drift()), .001f);
            Assert.AreEqual(1, material.GetVector("_Wind").z);
        }

        [Test]
        public void SoddenLightingWindTurnsWithoutMovingTheMistAtTheInstantOfChange()
        {
            var grid = new GameObject("Wind shift");
            try
            {
                using var air = new RegionalAtmosphere(grid.transform);
                zone.CurrentWindSpeed = 35;
                zone.CurrentWindDirection = "E";
                air.Present(zone, 6110, 900, true);
                var material = grid.GetComponentInChildren<SpriteRenderer>().sharedMaterial;
                var east = material.GetVector("_FenLight");
                zone.CurrentWindDirection = "N";
                air.Present(zone, 6110, 900, true);
                Assert.AreEqual(east, material.GetVector("_FenLight"));
                air.Present(zone, 6110, 901, false);
                var north = material.GetVector("_FenLight");
                Assert.AreEqual(east.z, north.z);
                Assert.Less(north.w, east.w);
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [Test]
        public void SoddenLightingEasesRainBetweenTurnsAndFollowsTheTerrainClock()
        {
            int dry = DryHeight(BiomeType.Sodden, 16, 7);
            int rain = RegionalWeather.NextRainWindow(manager.WorldSeed, BiomeType.Sodden,
                dry / RegionalWeather.WindowTicks) * RegionalWeather.WindowTicks;
            var grid = new GameObject("Fen sky");
            try
            {
                using var air = new RegionalAtmosphere(grid.transform);
                air.Present(zone, dry, 1, true);
                var sky = grid.GetComponentInChildren<SpriteRenderer>();
                var material = sky.sharedMaterial;
                var mask = sky.sprite.texture;
                var uploads = mask.updateCount;
                Assert.AreEqual(5, material.GetVector("_Air").x);
                Assert.Zero(material.GetVector("_Wind").z);
                air.Present(zone, rain, 1, false);
                Assert.Zero(material.GetVector("_Wind").z);
                air.Present(zone, rain, 1.5, false);
                Assert.That(material.GetVector("_Wind").z, Is.GreaterThan(0f).And.LessThan(1f));
                air.Present(zone, rain, 4, false);
                Assert.AreEqual(1, material.GetVector("_Wind").z);
                Assert.AreEqual(4, material.GetFloat("_Seconds"));
                Assert.AreEqual(uploads, mask.updateCount);

                foreach (int tick in new[] { 3010, 6010, 6310, 9010 })
                {
                    air.Present(zone, tick, 4, true);
                    Assert.True(sky.enabled);
                    Assert.AreEqual(PeatWorksRelief.LightStep(tick) / (float)PeatWorksRelief.DuskSteps,
                        material.GetVector("_FenLight").x, .0001f);
                }
                zone = Attach("Overworld.0.5.0");
                Add("MycelialColumn");
                air.Present(zone, 9010, 4, false);
                Assert.AreEqual(3, material.GetVector("_Air").x);
                Assert.AreEqual(Vector4.zero, material.GetVector("_FenLight"));
                Assert.AreEqual(1, mask.GetPixel(X, Zone.Height - 1 - Y).r);
                air.Present(Attach(Crossing), 9010, 4, false);
                Assert.Zero(mask.GetPixel(X, Zone.Height - 1 - Y).r, "A former column cannot become a pool.");
            }
            finally { Object.DestroyImmediate(grid); }
        }
    }
}
