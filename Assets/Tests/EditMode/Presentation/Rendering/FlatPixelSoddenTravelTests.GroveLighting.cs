using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [Test]
        public void GroveLightingFollowsTheTerrainClockAndResetsOnLeavingTheForest()
        {
            Assert.AreEqual(BiomeType.Grovelands, manager.WorldMap.GetBiome(0, 5));
            zone = Attach("Overworld.0.5.0");
            int clock = WorldClock.CurrentTick, version = zone.EntityVersion;
            var grid = new GameObject("Grove light cycle");
            try
            {
                using var air = new RegionalAtmosphere(grid.transform);
                void Check(int tick, DayBand band, bool rain)
                {
                    Assert.AreEqual(band, WorldClock.GetBand(tick));
                    Assert.AreEqual(rain, RegionalWeather.Current(zone, tick, RegionalWeather.PolicyVersion).Raining);
                    air.Present(zone, tick, 1, true);
                    var sky = grid.GetComponentInChildren<SpriteRenderer>();
                    Assert.True(sky.enabled, $"No grove sky at tick {tick}");
                    var material = sky.sharedMaterial;
                    Assert.AreEqual(3f, material.GetVector("_Air").x);
                    var light = material.GetVector("_GroveLight");
                    Assert.AreEqual(PeatWorksRelief.LightStep(tick) / (float)PeatWorksRelief.DuskSteps, light.x, .0001f);
                    Assert.AreEqual(rain ? 1f : 0f, light.y);
                    Assert.AreEqual(band is DayBand.Height or DayBand.Dusk ? 1f : 0f, light.z);
                }

                // Seed 65. Both twilight samples are in the same weather window.
                Check(3010, DayBand.Height, false);
                Check(5410, DayBand.Height, true);
                Check(6010, DayBand.Dusk, false);
                Check(6310, DayBand.Dusk, false);
                Check(9010, DayBand.Dark, false);
                Assert.AreEqual(clock, WorldClock.CurrentTick);
                Assert.AreEqual(version, zone.EntityVersion);

                var view = grid.GetComponentInChildren<SpriteRenderer>();
                air.Present(Attach("Overworld.10.8.0"), 6010, 1, false);
                Assert.True(view.enabled);
                Assert.AreEqual(Vector4.zero, view.sharedMaterial.GetVector("_GroveLight"));
                Assert.AreNotEqual(3f, view.sharedMaterial.GetVector("_Air").x);
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [Test]
        public void GroveCanopyKeepsItsPositionAcrossRainBoundariesAndChangesSpeedAfterward()
        {
            zone = Attach("Overworld.0.5.0");
            var grid = new GameObject("Passing shower");
            try
            {
                using var air = new RegionalAtmosphere(grid.transform);
                float Travel(int tick, double time, bool wet)
                {
                    air.Present(zone, tick, time, false);
                    var light = grid.GetComponentInChildren<SpriteRenderer>().sharedMaterial.GetVector("_GroveLight");
                    Assert.AreEqual(wet ? 1f : 0f, light.y);
                    return light.w;
                }

                // A long idle session must not amplify a change of speed.
                float dry = Travel(3590, 120, false);
                Assert.Greater(dry, 0);
                Assert.AreEqual(dry, Travel(3600, 120, true));
                float wet = Travel(3600, 121, true);
                Assert.AreEqual(4.2f, wet - dry, .001f);
                Assert.AreEqual(wet, Travel(4200, 121, false));
                Assert.AreEqual(2.4f, Travel(4200, 122, false) - wet, .001f);
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [Test]
        public void GroveLightingEasesCloudCoverOnThePresentationClockEvenWhenRainReverses()
        {
            zone = Attach("Overworld.0.5.0");
            var grid = new GameObject("Passing cloud");
            try
            {
                using var air = new RegionalAtmosphere(grid.transform);
                air.Present(zone, 3590, 120, true);
                var sky = grid.GetComponentInChildren<SpriteRenderer>();
                var mask = sky.sprite.texture;
                float Cloud(int tick, double time)
                {
                    air.Present(zone, tick, time, false);
                    return sky.sharedMaterial.GetVector("_Wind").z;
                }

                Assert.Zero(Cloud(3590, 120));
                Assert.Zero(Cloud(3600, 120));
                var uploads = mask.updateCount;
                float halfway = Cloud(3600, 120.625);
                Assert.That(halfway, Is.InRange(.45f, .55f));
                Assert.AreEqual(uploads, mask.updateCount);
                Assert.AreEqual(halfway, Cloud(4200, 120.625));
                Assert.Less(Cloud(4200, 120.875), halfway);
                Assert.Zero(Cloud(4200, 122));

                // A new view in steady rain starts overcast. A clock reset
                // also discards the prior transition instead of replaying it.
                air.Hide();
                Assert.AreEqual(1, Cloud(3600, 123));
                Assert.AreEqual(1, Cloud(4200, 123));
                Assert.Zero(Cloud(4200, 124.5));
                Assert.AreEqual(1, Cloud(3600, 1));
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [Test]
        public void GroveColumnMatchesLightMapThroughWallsAndSmokeWithoutProbingUnseenCells()
        {
            zone = Attach("Overworld.0.5.0");
            Add("MycelialColumn");
            var wall = Add("StoneWall", X + 1, Y);
            zone.TileState.WriteCloud(X - 1, Y, "smoke", 4);
            var map = new LightMap();
            map.Compute(zone);
            var grid = new GameObject("Column shadows");
            try
            {
                using var air = new RegionalAtmosphere(grid.transform);
                void Refresh() => air.Present(zone, 9010, 1, true);
                Refresh();
                var mask = grid.GetComponentInChildren<SpriteRenderer>().sprite.texture;
                float Light(int dx, int dy) => mask.GetPixel(X + dx, Zone.Height - 1 - Y - dy).r;
                // Include diagonal ties and the face of the obstacle itself.
                for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                    Assert.AreEqual(map.GetBrightness(X + dx, Y + dy) > map.AmbientLevel,
                        Light(dx, dy) > 0, $"Offset ({dx},{dy})");

                var middle = zone.GetCell(X + 1, Y);
                middle.IsVisible = false;
                Refresh();
                Assert.Zero(Light(2, 0));
                Assert.True(zone.RemoveEntity(wall));
                Refresh();
                Assert.Zero(Light(2, 0), "A hidden change of geometry must not alter a visible shadow.");
                middle.IsVisible = true;
                Refresh();
                Assert.Greater(Light(2, 0), 0);
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [Test]
        public void GroveLightingMovesAtNightWithoutUploadingTheMaskAndStopsUnderCover()
        {
            zone = Attach("Overworld.0.5.0");
            const int night = 9010;
            var grid = new GameObject("Moonlit clearing");
            try
            {
                using var air = new RegionalAtmosphere(grid.transform);
                foreach (var cell in zone.Cells) cell.IsVisible = false;
                var clearing = zone.GetCell(X, Y);
                clearing.IsVisible = true;
                air.Present(zone, night, 1, true);
                var sky = grid.GetComponentInChildren<SpriteRenderer>();
                Assert.True(sky.enabled);
                var mask = sky.sprite.texture;
                Assert.AreEqual(1f, mask.GetPixel(X, Zone.Height - Y - 1).a);
                Assert.AreEqual(0f, mask.GetPixel(X + 1, Zone.Height - Y - 1).a);
                uint uploads = mask.updateCount;
                float before = sky.sharedMaterial.GetFloat("_Seconds");
                air.Present(zone, night, 2, false);
                Assert.Greater(sky.sharedMaterial.GetFloat("_Seconds"), before);
                Assert.AreEqual(uploads, mask.updateCount);
                clearing.IsInterior = true;
                air.Present(zone, night, 2, true);
                Assert.False(sky.enabled);
                clearing.IsInterior = false;
                clearing.Explored = false;
                air.Present(zone, night, 2, true);
                Assert.False(sky.enabled);
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [Test]
        public void GroveLightingFollowsLampRadiusAndPowerOnTheVisibleGround()
        {
            zone = Attach("Overworld.0.5.0");
            var lamp = Add("MycelialColumn").GetPart<LightSourcePart>();
            var grid = new GameObject("Reflected light");
            try
            {
                using var air = new RegionalAtmosphere(grid.transform);
                void Refresh() => air.Present(zone, 9010, 1, true);
                Refresh();
                var mask = grid.GetComponentInChildren<SpriteRenderer>().sprite.texture;
                float Light(int dx) => mask.GetPixel(X + dx, Zone.Height - 1 - Y).r;
                Assert.AreEqual(1, Light(0));
                Assert.Greater(Light(1), Light(2));
                Assert.Greater(Light(2), 0);
                Assert.AreEqual(0, Light(3));
                var uploads = mask.updateCount;
                Refresh();
                Assert.AreEqual(uploads, mask.updateCount);
                lamp.Intensity = .25f;
                lamp.Radius = 2;
                Refresh();
                Assert.AreEqual(.5f, Light(0), .005f);
                Assert.AreEqual(0, Light(2));
                zone.GetCell(X + 1, Y).IsInterior = true;
                Refresh();
                Assert.AreEqual(0, Light(1));
                Assert.Greater(Light(-1), 0);
                zone.GetCell(X, Y).IsVisible = false;
                Refresh();
                Assert.AreEqual(0, Light(-1));
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [Test]
        public void GroveLightingDropsTheColumnGlowWhenTheSourceIsHiddenColdOrSplit()
        {
            zone = Attach("Overworld.0.5.0");
            // Rain suppresses drifting spores and moths, isolating the column.
            const int wet = 5410;
            Assert.True(RegionalWeather.Current(zone, wet, RegionalWeather.PolicyVersion).Raining);
            var column = Add("MycelialColumn");
            var lamp = column.GetPart<LightSourcePart>();
            var stem = column.GetPart<DestructiblePart>();
            var grid = new GameObject("Living column");
            try
            {
                using var air = new RegionalAtmosphere(grid.transform);
                bool Glowing()
                {
                    air.Present(zone, wet, 1, true);
                    var mask = grid.GetComponentInChildren<SpriteRenderer>().sprite.texture;
                    return mask.GetPixel(X, Zone.Height - 1 - Y).r > 0;
                }

                Assert.True(Glowing());
                zone.GetCell(X, Y).IsVisible = false;
                Assert.False(Glowing());
                zone.GetCell(X, Y).IsVisible = true;
                Assert.True(Glowing());
                lamp.Enabled = false;
                Assert.False(Glowing());
                lamp.Enabled = true;
                stem.HP = stem.MaxHP / 3;
                Assert.False(Glowing());
            }
            finally { Object.DestroyImmediate(grid); }
        }
    }
}
