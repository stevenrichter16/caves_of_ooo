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
        public void WeatherBatchRainMatchesAllOriginsAcrossHiddenRowsAndZoneEdges()
        {
            int tick = RegionalWeather.NextRainWindow(manager.WorldSeed, BiomeType.Sodden, 0)
                * RegionalWeather.WindowTicks;
            for (int y = 0; y < Zone.Height; ++y)
            for (int x = 0; x < Zone.Width; ++x)
                zone.GetCell(x, y).IsVisible = (x == 0 && y == 0)
                    || (x == Zone.Width - 1 && y == Zone.Height - 1)
                    || (y >= 8 && y <= 10 && x >= 17 && x < 33 && x != 26);
            Add("MirePool", 20, 10);
            var grid = new GameObject("Rain rows");
            var fullGrid = new GameObject("All rain origins");
            try
            {
                using var rain = new RegionalRain(grid.transform);
                using var full = new RegionalRain(fullGrid.transform);
                rain.Present(zone, tick, 0, true);
                full.Present(zone, tick, 0, true);
                var first = (int[])Read(full, "firstDrop");
                var end = (int[])Read(full, "endDrop");
                Assert.GreaterOrEqual(first[6], end[6]);
                Assert.AreEqual(14 * Zone.Width + 15, first[14], "A tail can cross four rows and two columns.");
                for (int row = 0; row < Zone.Height; ++row)
                {
                    first[row] = row * Zone.Width;
                    end[row] = first[row] + Zone.Width;
                }
                var actual = grid.GetComponentInChildren<MeshFilter>().sharedMesh;
                var expected = fullGrid.GetComponentInChildren<MeshFilter>().sharedMesh;
                for (int frame = 1; frame <= 100; frame++)
                {
                    double time = (frame + .5) / 30;
                    rain.Present(zone, tick, time, false);
                    full.Present(zone, tick, time, false);
                    CollectionAssert.AreEqual(expected.vertices, actual.vertices, $"Origins at frame {frame}");
                    CollectionAssert.AreEqual(expected.colors32, actual.colors32, $"Tints at frame {frame}");
                }

                Reveal(zone);
                rain.Present(zone, tick, 4, true);
                full.Present(zone, tick, 4, true);
                CollectionAssert.AreEqual(expected.vertices, actual.vertices);
            }
            finally
            {
                Object.DestroyImmediate(grid);
                Object.DestroyImmediate(fullGrid);
            }
        }

        [Test]
        public void WeatherBatchShelterMatchesDirectFixtureQueriesOnBothLevels()
        {
            var plan = new UpperLevelLayout();
            Assert.True(plan.TryAddSurface(X, Y, UpperSupport.Solid));
            Assert.True(plan.TryAddSurface(X + 1, Y, UpperSupport.Solid));
            Assert.True(zone.TryInstallUpperLevel(plan));
            foreach (var top in zone.UpperCells)
                top.IsVisible = top.Explored = true;
            Entity Install(int x, int y, WalkLevel level)
            {
                var owner = content.Factory.CreateEntity("CampAwning");
                owner.AddPart(new InstallationMarkerPart { InstallationId = "player:" + owner.ID,
                    Origin = HeldFixtureActions.PlayerOrigin, RetainZone = true });
                var fixture = owner.GetPart<InstallablePart>();
                if (fixture == null) owner.AddPart(fixture = new InstallablePart());
                fixture.Mode = InstallablePart.Portable;
                fixture.State = InstallablePart.Installed;
                owner.GetPart<ShadePart>().Radius = ShadePart.MaxRadius + 1;
                Assert.True(zone.AddEntity(owner, x, y, level));
                return owner;
            }

            var ground = Install(0, 0, WalkLevel.Ground);
            var deck = Install(X, Y, WalkLevel.Upper);
            var shelter = new byte[Zone.Width * Zone.Height];
            void Compare(bool includeDecks)
            {
                RegionalRain.ProjectShelter(zone, shelter, includeDecks);
                for (int y = 0; y < Zone.Height; y++)
                for (int x = 0; x < Zone.Width; x++)
                {
                    var upper = zone.GetCell(x, y, WalkLevel.Upper);
                    bool expected = ShadePart.VisibleFixtureFromAbove(zone, zone.GetCell(x, y))
                        || (includeDecks && upper != null && ShadePart.VisibleFixtureFromAbove(zone, upper));
                    Assert.AreEqual(expected, shelter[y * Zone.Width + x] != 0, $"Cell {x},{y}");
                }
            }
            Compare(false);
            Compare(true);
            Assert.AreEqual(1, shelter[Y * Zone.Width + X + 1]);
            Assert.AreEqual(1, shelter[0]);
            zone.GetEntityCell(deck).IsVisible = false;
            ground.GetPart<RenderPart>().Visible = false;
            Compare(true);
            Assert.Zero(shelter[Y * Zone.Width + X + 1]);
            Assert.Zero(shelter[0]);
        }
    }
}
