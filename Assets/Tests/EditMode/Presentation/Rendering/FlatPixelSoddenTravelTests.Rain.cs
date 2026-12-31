using System;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase(BiomeType.Sodden)]
        [TestCase(BiomeType.Spread)]
        [TestCase(BiomeType.Grovelands)]
        [TestCase(BiomeType.Beating)]
        public void RegionalShowerDampensAllBiomesWithoutRepaintingWhileIdle(BiomeType biome)
        {
            string id = null;
            for (int y = 1; y < WorldMap.Height && id == null; y++)
                for (int x = 1; x < WorldMap.Width; x++)
                    if (manager.WorldMap.GetBiome(x, y) == biome)
                    { id = WorldMap.ToZoneID(x, y); break; }
            Assert.NotNull(id);
            var z = Attach(id);
            int wet = RegionalWeather.NextRainWindow(manager.WorldSeed, biome, 0);
            int dry = wet + 1;
            while (RegionalWeather.IsRainWindow(manager.WorldSeed, biome, dry)) dry++;
            int tick = wet * RegionalWeather.WindowTicks;
            var type = typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.RegionalRain");
            var grid = new GameObject("Rain surface test");
            var rain = (IDisposable)Activator.CreateInstance(type, I, null, new object[] { grid.transform }, null);
            try
            {
                void Show(int at, double seconds, bool changed) =>
                    type.GetMethod("Present", I).Invoke(rain, new object[] { z, at, seconds, changed });
                var cell = z.GetCell(X, Y);
                cell.IsInterior = true;
                z.GetCell(X+1, Y).IsVisible = false;
                z.AddEntity(content.Factory.CreateEntity("MirePool"), X-1, Y);
                Show(tick, 1, true);
                var sheet = grid.GetComponentInChildren<SpriteRenderer>();
                Assert.IsNotNull(sheet);
                Assert.True(sheet.enabled);
                Assert.True(sheet.sharedMaterial.shader.isSupported);
                Assert.Less(sheet.sortingOrder, AnimatedEntityRenderer.BodySortingOrder);
                var mask = sheet.sprite.texture;
                Assert.AreEqual(Zone.Width, mask.width);
                Assert.AreEqual(Zone.Height, mask.height);
                Color Read(int x, int y) => mask.GetPixel(x, Zone.Height - 1 - y);
                Assert.Zero(Read(X, Y).a);
                Assert.Zero(Read(X + 1, Y).a);
                Assert.AreEqual(1, Read(X, Y+1).a);
                Assert.AreNotEqual(Read(X, Y+1), Read(X-1, Y));
                uint uploads = mask.updateCount;
                for (int i = 1; i < 24; i++) Show(tick, 1 + i / 30d, false);
                Show(tick+1, 2, true);
                Assert.AreEqual(uploads, mask.updateCount);
                cell.IsInterior = false;
                Show(tick+1, 2.01, true);
                Assert.AreEqual(1, Read(X,Y).a);
                Assert.Greater(mask.updateCount, uploads);
                Show(dry * RegionalWeather.WindowTicks, 2.02, false);
                Assert.False(sheet.enabled);
                Show(tick, 2.04, false);
                Assert.True(sheet.enabled);
                type.GetMethod("Hide", I).Invoke(rain, null);
                Assert.False(sheet.enabled);
            }
            finally { rain.Dispose(); Object.DestroyImmediate(grid); }
        }

        [Test]
        public void RegionalShowerMovesWithoutTurnsAndStopsAtDryWeatherOrUnderground()
        {
            int wet = RegionalWeather.NextRainWindow(manager.WorldSeed, BiomeType.Sodden, 0);
            int dry = wet + 1;
            while (RegionalWeather.IsRainWindow(manager.WorldSeed, BiomeType.Sodden, dry)) dry++;
            wet = dry - 1;
            int tick = wet * RegionalWeather.WindowTicks;
            Assert.True(RegionalWeather.Current(zone, tick, RegionalWeather.PolicyVersion).Raining);
            var type = typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.RegionalRain");
            Assert.NotNull(type);
            var grid = new GameObject("Shower test");
            var rain = (IDisposable)Activator.CreateInstance(type, I, null, new object[] { grid.transform }, null);
            try
            {
                void Present(Zone z, int at, double time) =>
                    type.GetMethod("Present", I).Invoke(rain, new object[] { z, at, time, false });
                var before = WorldClock.CurrentTick;
                var rng = UnityEngine.Random.state;
                Present(zone, tick, 1);
                var view = grid.GetComponentInChildren<MeshRenderer>();
                Assert.True(view.enabled);
                Assert.Less(view.sortingOrder, AnimatedEntityRenderer.BodySortingOrder);
                var mesh = view.GetComponent<MeshFilter>().sharedMesh;
                var first = mesh.vertices;
                Assert.IsNotEmpty(first);
                Present(zone, tick, 1.001);
                CollectionAssert.AreEqual(first, mesh.vertices);
                Present(zone, tick, 1.24);
                CollectionAssert.AreNotEqual(first, mesh.vertices, "A stationary traveler still sees rain.");
                Assert.AreEqual(before, WorldClock.CurrentTick);
                Assert.AreEqual(rng, UnityEngine.Random.state);
                Present(zone, dry * RegionalWeather.WindowTicks, 1.241);
                Assert.False(view.enabled);
                Present(zone, tick, 1.25);
                Assert.True(view.enabled);
                Assert.AreSame(mesh, view.GetComponent<MeshFilter>().sharedMesh);
                Present(Attach("Overworld.16.7.1"), tick, 1.251);
                Assert.False(view.enabled);
            }
            finally { rain.Dispose(); Object.DestroyImmediate(grid); }
        }

        [Test]
        public void RegionalShowerSidebarTracksAllFourSeasonsAndHidesBelowGround()
        {
            var clock = typeof(SidebarStateBuilder).GetMethod("TimeAndWeather", Static);
            Assert.NotNull(clock);
            string Read(int tick) => (string)clock.Invoke(null, new object[] { zone, tick });
            for (int i = 0; i < RegionalWeather.CycleWindows; i++)
            {
                int tick = i * RegionalWeather.WindowTicks;
                var weather = RegionalWeather.Current(zone, tick, RegionalWeather.PolicyVersion);
                StringAssert.Contains(weather.Raining ? "Rain" : "Dry", Read(tick));
                StringAssert.EndsWith(new[] {"Flourishing", "High Sun", "Gathering", "Stillness"}[weather.Season], Read(tick));
                Assert.LessOrEqual(Read(tick).Length, 28, "Keep the longest name on the weather line.");
            }
            zone = Attach("Overworld.16.7.1");
            Assert.AreEqual("TIME Bright", Read(0));
        }

        [Test]
        public void RegionalShowerRechecksTheLiveFloorBeforeEveryImpact()
        {
            zone = Attach("Overworld.14.3.0");
            var cell = zone.GetCell(X, Y);
            var grass = Add("Grass");
            var check = typeof(RegionalRain).GetMethod("SurfaceAt", Static);
            string Kind() => check.Invoke(null, new object[] { zone, cell }).ToString();
            Assert.AreEqual("Ground", Kind());
            zone.TileState.WriteCoating(X, Y, "water", 3);
            Assert.AreEqual("Water", Kind());
            cell.IsVisible = false;
            Assert.AreEqual("Hidden", Kind());
            zone.TileState.Clear(X, Y);
            cell.IsVisible = true;
            Assert.AreEqual("Ground", Kind());
            var board = Add("Duckboard");
            Assert.AreEqual("Hard", Kind());
            Assert.True(zone.RemoveEntity(board));
            var timber = new MaterialPart { MaterialID = "Wood" };
            grass.AddPart(timber);
            Assert.AreEqual("Hard", Kind());
            Assert.True(grass.RemovePart(timber));
            Assert.AreEqual("Ground", Kind());
        }

        [Test]
        public void RegionalShowerOnlySplashesOnExposedVisibleSurfaces()
        {
            var type = typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.RegionalRain");
            Assert.NotNull(type);
            var cell = zone.GetCell(X,Y);
            string Kind() => type.GetMethod("SurfaceAt", Static).Invoke(null, new object[] { zone, cell }).ToString();
            Assert.AreEqual("Ground", Kind());
            var pool = content.Factory.CreateEntity("MirePool");
            zone.AddEntity(pool, X, Y);
            Assert.AreEqual("Water", Kind());
            cell.IsInterior = true;
            Assert.AreEqual("Hidden", Kind());
            cell.IsInterior = false;
            cell.IsVisible = false;
            Assert.AreEqual("Hidden", Kind());
            cell.IsVisible = true;
            cell.Explored = false;
            Assert.AreEqual("Hidden", Kind());
            cell.Explored = true;
            var awning = content.Factory.CreateEntity("CampAwning");
            awning.AddPart(new InstallationMarkerPart { InstallationId = "player:" + awning.ID,
                Origin = HeldFixtureActions.PlayerOrigin, RetainZone = true });
            var fixture = awning.GetPart<InstallablePart>();
            if (fixture == null) awning.AddPart(fixture = new InstallablePart());
            fixture.Mode = InstallablePart.Portable;
            fixture.State = InstallablePart.Installed;
            Assert.True(zone.AddEntity(awning, X + 1, Y));
            Assert.AreEqual("Hidden", Kind());
            zone.GetCell(X + 1, Y).IsVisible = false;
            Assert.AreEqual("Water", Kind(), "A hidden awning cannot disclose itself.");
            zone.RemoveEntity(awning);
            pool.GetPart<LiquidPoolPart>().Volume = 0;
            Assert.AreEqual("Ground", Kind());
        }
    }
}
