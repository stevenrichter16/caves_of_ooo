using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        int DryHeight(BiomeType biome, int x, int y)
        {
            Assert.AreEqual(biome, manager.WorldMap.GetBiome(x, y));
            zone = Attach(WorldMap.ToZoneID(x, y));
            for (int tick = WorldClock.BandLengthTicks; tick < WorldClock.DayLengthTicks; tick += RegionalWeather.WindowTicks)
                if (WorldClock.GetBand(tick) == DayBand.Height &&
                    !RegionalWeather.Current(zone, tick, RegionalWeather.PolicyVersion).Raining) return tick;
            Assert.Fail($"No dry Height window in {zone.ZoneID}");
            return 0;
        }

        [TestCase(BiomeType.Spread, 10, 8)]
        [TestCase(BiomeType.Grovelands, 0, 5)]
        [TestCase(BiomeType.Sodden, 16, 7)]
        [TestCase(BiomeType.Beating, 9, 18)]
        [TestCase(BiomeType.Stump, 3, 2)]
        public void AtmosphereMovesOnPresentationTimeAlone(BiomeType biome, int x, int y)
        {
            int tick = DryHeight(biome, x, y);
            if (biome == BiomeType.Stump) Assert.AreEqual(StumpBand.Summit, StumpBands.BandAt(x, y));
            if (biome == BiomeType.Sodden)
                for (int j = 10; j < 15; j++)
                for (int i = 37; i < 43; i++) Add("MirePool", i, j);
            if (biome is BiomeType.Spread or BiomeType.Grovelands)
                for (int i = 36; i <= 44; i += 4)
                    Add(biome == BiomeType.Spread ? "Beehive" : "MycelialColumn", i, 12);

            var grid = new GameObject("Idle atmosphere");
            try
            {
                int clock = WorldClock.CurrentTick, version = zone.EntityVersion;
                var rng = UnityEngine.Random.state;
                using var air = new RegionalAtmosphere(grid.transform);
                // Some flights have a resting phase. Start the comparison
                // during a visible movement without advancing the world.
                int start = 1;
                air.Present(zone, tick, start, true);
                while (start < 7 && grid.GetComponentInChildren<MeshRenderer>()?.enabled != true)
                    air.Present(zone, tick, ++start, false);
                var view = grid.GetComponentInChildren<MeshRenderer>();
                Assert.IsNotNull(view);
                Assert.True(view.enabled);
                Assert.Greater(view.sortingOrder, 4, "Bees fly above the platform.");
                Assert.Less(view.sortingOrder, AnimatedEntityRenderer.BodySortingOrder);
                var mesh = view.GetComponent<MeshFilter>().sharedMesh;
                var positions = mesh.vertices;
                var colors = mesh.colors32;
                Assert.IsNotEmpty(positions);
                Assert.AreEqual(positions.Length, colors.Length);
                Assert.True(colors.Any(c => c.a > 0));
                air.Present(zone, tick, start + .04, false); // Still in the same 24 Hz frame.
                CollectionAssert.AreEqual(positions, mesh.vertices);
                CollectionAssert.AreEqual(colors, mesh.colors32);

                bool moved = false;
                for (int frame = 1; frame <= 48; frame++)
                {
                    air.Present(zone, tick, start + frame / 24d, false);
                    moved |= view.enabled && !positions.SequenceEqual(mesh.vertices);
                }
                Assert.True(moved, "The idle scene stayed still for two seconds.");
                air.Hide();
                Assert.False(grid.GetComponentsInChildren<Renderer>().Any(v => v.enabled));
                air.Present(zone, tick, start, false);
                Assert.True(view.enabled);
                Assert.AreSame(mesh, view.GetComponent<MeshFilter>().sharedMesh);
                CollectionAssert.AreEqual(positions, mesh.vertices);
                CollectionAssert.AreEqual(colors, mesh.colors32);
                Assert.AreEqual(clock, WorldClock.CurrentTick);
                Assert.AreEqual(version, zone.EntityVersion);
                Assert.AreEqual(rng, UnityEngine.Random.state);
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [Test]
        public void AtmosphereBeesRequireADisclosedUnharvestedHiveInDryDaylight()
        {
            int dry = DryHeight(BiomeType.Spread, 10, 8);
            int wet = RegionalWeather.NextRainWindow(manager.WorldSeed, BiomeType.Spread,
                dry / RegionalWeather.WindowTicks) * RegionalWeather.WindowTicks;
            Assert.AreEqual(DayBand.Height, WorldClock.GetBand(wet));
            Assert.True(RegionalWeather.Current(zone, wet, RegionalWeather.PolicyVersion).Raining);
            var hive = Add("Beehive", 40, 12);
            var stock = hive.GetPart<HarvestablePart>();
            var grid = new GameObject("Hive flights");
            try
            {
                using var air = new RegionalAtmosphere(grid.transform);
                Vector3[] Render(int tick, int second, bool harvested)
                {
                    stock.Harvested = harvested;
                    air.Present(zone, tick, second, true);
                    var view = grid.GetComponentInChildren<MeshRenderer>();
                    return view && view.enabled ? view.GetComponent<MeshFilter>().sharedMesh.vertices
                        : System.Array.Empty<Vector3>();
                }

                // Compare with the spent hive in identical weather. Other
                // atmospheric motion can remain in either shot.
                bool Bees(int tick) => Enumerable.Range(1, 7).Any(s =>
                    !Render(tick, s, true).SequenceEqual(Render(tick, s, false)));
                Assert.True(Bees(dry));
                Assert.False(Bees(wet));
                hive.GetPart<RenderPart>().Visible = false;
                Assert.False(Bees(dry));
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [Test]
        public void AtmosphereRechecksExposureEvenWithinTheSameFrame()
        {
            int tick = DryHeight(BiomeType.Beating, 9, 18);
            var grid = new GameObject("Atmosphere exposure");
            try
            {
                using var air = new RegionalAtmosphere(grid.transform);
                air.Present(zone, tick, 1, true);
                var view = grid.GetComponentInChildren<MeshRenderer>();
                var mesh = view.GetComponent<MeshFilter>().sharedMesh;
                foreach (var cell in zone.Cells)
                {
                    if (cell.X >= 64) cell.Explored = false;
                    else if (cell.X >= 48) cell.IsVisible = false;
                    else if (cell.X >= 32) cell.IsInterior = true;
                }
                air.Present(zone, tick, 1, true);
                Assert.True(view.enabled);
                Assert.True(mesh.vertices.All(v => v.x >= 0 && v.x <= 32 && v.y >= 0 && v.y <= Zone.Height * 1.5f));

                // Cover a pixel that was actually drawn, independent of the gust's path.
                var points = mesh.vertices;
                var tri = mesh.triangles;
                var p = (points[tri[0]] + points[tri[1]] + points[tri[2]]) / 3f;
                int x = Mathf.FloorToInt(p.x);
                int y = Mathf.FloorToInt(Zone.Height - p.y / 1.5f);
                var awning = content.Factory.CreateEntity("CampAwning");
                awning.AddPart(new InstallationMarkerPart { InstallationId = "player:" + awning.ID,
                    Origin = HeldFixtureActions.PlayerOrigin, RetainZone = true });
                var fixture = awning.GetPart<InstallablePart>();
                if (fixture == null) awning.AddPart(fixture = new InstallablePart());
                fixture.Mode = InstallablePart.Portable;
                fixture.State = InstallablePart.Installed;
                Assert.True(zone.AddEntity(awning, x, y));
                Assert.True(ShadePart.VisibleFixtureFromAbove(zone, zone.GetCell(x, y)));
                air.Present(zone, tick, 1, true);
                Assert.False(mesh.vertices.Any(v => v.x > x - 1 && v.x < x + 2 &&
                    v.y > (Zone.Height - y - 2) * 1.5f && v.y < (Zone.Height - y + 1) * 1.5f));
                foreach (var cell in zone.Cells) cell.IsInterior = true;
                air.Present(zone, tick, 1, true);
                Assert.False(view.enabled);
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [Test]
        public void PassingCloudsKeepOnlyTheCurrentExposureAndNeverUploadWhileIdle()
        {
            int tick = DryHeight(BiomeType.Stump, 3, 2);
            var grid = new GameObject("Cloud window");
            try
            {
                using var air = new RegionalAtmosphere(grid.transform);
                zone.GetCell(X, Y).IsInterior = true;
                air.Present(zone, tick, 1, true);
                var view = grid.GetComponentInChildren<SpriteRenderer>();
                Assert.True(view.enabled && view.sharedMaterial.shader.isSupported);
                var mask = view.sprite.texture;
                Assert.AreEqual(0, mask.GetPixel(X, Zone.Height - Y - 1).a);
                Assert.AreEqual(1, mask.GetPixel(X + 1, Zone.Height - Y - 1).a);
                uint uploads = mask.updateCount;
                float before = view.sharedMaterial.GetFloat("_Seconds");
                air.Present(zone, tick, 2, false);
                Assert.Greater(view.sharedMaterial.GetFloat("_Seconds"), before);
                Assert.AreEqual(uploads, mask.updateCount);
                air.Present(Attach("Overworld.16.7.1"), tick, 3, true);
                Assert.False(view.enabled);
                air.Present(Attach("Overworld.3.2.0"), tick, 4, true);
                Assert.True(view.enabled);
                Assert.AreEqual(1, mask.GetPixel(X, Zone.Height - Y - 1).a,
                    "A cave between two summits must not leave a hole from the last roof.");
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [TestCase("SimaSteward")]
        [TestCase("CaveBat")]
        [TestCase("SariSnake")]
        [TestCase("PrickleBrowGecko")]
        public void SummitCloudFollowsOnlyTheVisibleWildlifeOwner(string name)
        {
            int tick = DryHeight(BiomeType.Stump, 3, 2);
            var grid = new GameObject("Passing summit cloud");
            try
            {
                using var air = new RegionalAtmosphere(grid.transform);
                var actor = Add(name);
                var at = zone.GetCell(X, Y);
                var render = actor.GetPart<RenderPart>();
                air.Present(zone, tick, 1, true);
                var mask = grid.GetComponentInChildren<SpriteRenderer>().sprite.texture;
                Color Sample(int dx = 0) => mask.GetPixel(X + dx, Zone.Height - Y - 1);
                float low = name == "PrickleBrowGecko" ? 1f : 0f;
                float Reach() => grid.GetComponentInChildren<SpriteRenderer>(true)
                    .sharedMaterial.GetVector("_Wind").w;
                Assert.AreEqual(low, Reach());
                Assert.AreEqual(low, Sample().g);
                Assert.AreEqual(1f, Sample().b);
                Assert.AreEqual(1f, Sample().a);
                Assert.AreEqual(0f, Sample(1).b);
                var uploads = mask.updateCount;
                actor.SetIntProperty("WildlifeStudy", 3);
                air.Present(zone, tick, 2, false);
                air.Present(zone, tick, 3, true);
                Assert.AreEqual(uploads, mask.updateCount, "A pose change cannot repaint the cloud mask");

                at.IsVisible = false;
                air.Present(zone, tick, 4, true);
                Assert.AreEqual(0f, Reach());
                Assert.AreEqual(0f, Sample().b);
                Assert.AreEqual(0f, Sample().g);
                Assert.AreEqual(0f, Sample().a);
                at.IsVisible = true;
                render.Visible = false;
                air.Present(zone, tick, 5, true);
                Assert.AreEqual(0f, Sample().b);
                Assert.AreEqual(0f, Sample().g);
                Assert.AreEqual(1f, Sample().a);
                render.Visible = true;
                air.Present(zone, tick, 6, true);
                Assert.AreEqual(low, Reach());
                Assert.AreEqual(1f, Sample().b);
                zone.RemoveEntity(actor);
                Add("Furrowstalker");
                air.Present(zone, tick, 7, true);
                Assert.AreEqual(0f, Reach());
                Assert.AreEqual(0f, Sample().b);
                Assert.AreEqual(0f, Sample().g);
                Assert.True(zone.AddEntity(actor, X + 1, Y));
                air.Present(zone, tick, 8, true);
                Assert.AreEqual(1f, Sample(1).b);
                Assert.AreEqual(low, Sample(1).g);
                air.Present(Attach("Overworld.3.2.0"), tick, 9, true);
                Assert.AreEqual(0f, Sample(1).b);
                Assert.AreEqual(0f, Sample(1).g);
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [TestCase("MirePool", 16, 7)]
        [TestCase("SprayPool", 2, 5)]
        public void DrainingAPoolRemovesItsMotionWithoutWaitingForTheClock(string blueprint, int x, int y)
        {
            int tick = DryHeight(blueprint == "MirePool" ? BiomeType.Sodden : BiomeType.Stump, x, y);
            var grid = new GameObject("Pool surface");
            try
            {
                using var air = new RegionalAtmosphere(grid.transform);
                var pool = Add(blueprint).GetPart<LiquidPoolPart>();
                int volume = pool.Volume;
                int Vertices(int second, int amount)
                {
                    pool.Volume = amount;
                    air.Present(zone, tick, second, true);
                    return grid.GetComponentInChildren<MeshFilter>().sharedMesh.vertexCount;
                }
                Assert.True(Enumerable.Range(1, 26).Any(i => Vertices(i, volume) > Vertices(i, 0)));
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [TestCase("Overworld.1.11.0")]
        [TestCase("Overworld.16.7.1")]
        public void AtmosphereLeavesNoSurfaceLayersInTheOverwritOrEmptyCaves(string destination)
        {
            int tick = DryHeight(BiomeType.Stump, 3, 2);
            var grid = new GameObject("Atmosphere zone change");
            try
            {
                using var air = new RegionalAtmosphere(grid.transform);
                air.Present(zone, tick, 1, true);
                Assert.True(grid.GetComponentInChildren<MeshRenderer>().enabled);
                air.Present(Attach(destination), tick, 1, false);
                Assert.False(grid.GetComponentsInChildren<Renderer>().Any(v => v.enabled));
            }
            finally { Object.DestroyImmediate(grid); }
        }
    }
}
