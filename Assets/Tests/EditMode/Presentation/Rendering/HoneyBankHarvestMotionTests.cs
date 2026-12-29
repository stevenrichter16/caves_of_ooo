using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class HoneyBankHarvestMotionTests
    {
        [TestCase(24, 6, 7, "Beehive", 0xffbc21)]
        [TestCase(21, 9, 8, "BerryBush", 0xdf3130)]
        public void RaisedHarvestMovesOnlyAfterCommit(int x, int y, int actorY, string source, int color)
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory, 65, true);
            var zone = world.GetZone("Overworld.11.2.0");
            world.SetActiveZone(zone);
            var actor = scope.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(actor, x, actorY, WalkLevel.Upper));
            var origin = zone.GetCell(x, y, WalkLevel.Upper);
            var target = origin.Objects.Single(e => e.BlueprintName == source);
            foreach (var cell in zone.Cells)
            {
                cell.IsVisible = cell.Explored = true;
                if (zone.GetCell(cell.X, cell.Y, WalkLevel.Upper) is { } deck)
                    deck.IsVisible = deck.Explored = true;
            }
            var grid = new GameObject("Honey Bank");
            var old = HarvestablePart.Factory;
            try
            {
                HarvestablePart.Factory = scope.Factory;
                using var air = new RegionalAtmosphere(grid.transform);
                int tick = WorldClock.BandLengthTicks;
                while (tick < 2 * WorldClock.BandLengthTicks
                    && RegionalWeather.Current(zone, tick, RegionalWeather.PolicyVersion).Raining)
                    tick += RegionalWeather.WindowTicks;
                Assert.AreEqual(DayBand.Height, WorldClock.GetBand(tick));
                air.Present(zone, tick, 1, true);
                var mesh = grid.GetComponentInChildren<MeshFilter>().sharedMesh;
                int Mark() => System.Array.FindIndex(mesh.colors32, c => (c.r << 16 | c.g << 8 | c.b) == color);
                var tx = new InventoryTransaction();
                Assert.True(target.GetPart<HarvestablePart>().DoHarvest(actor, zone, tx, new System.Random(1)));
                air.Present(zone, tick, 1.1, true);
                Assert.AreEqual(-1, Mark());
                tx.Commit();
                air.Present(zone, tick, 1.2, true);
                Assert.GreaterOrEqual(Mark(), 0);
                var start = mesh.vertices[Mark()];
                Assert.Greater(start.y * 16, (Zone.Height - y) * 24);
                air.Present(zone, tick, 1.4, false);
                Assert.GreaterOrEqual(Mark(), 0);
                Assert.AreNotEqual(start, mesh.vertices[Mark()]);
                if (source == "Beehive")
                {
                    // Each insect has one gold body pixel (one quad).
                    Assert.GreaterOrEqual(mesh.colors32.Count(c => c.r == 255 && c.g == 192 && c.b == 55), 4 * 4);
                    Assert.True(mesh.colors32.Any(c => c.r == 244 && c.g == 149 && c.b == 33), "Honey thread");
                    air.Present(zone, tick, 1.6, false);
                    Assert.GreaterOrEqual(Mark(), 0);
                    Assert.False(mesh.colors32.Any(c => c.r == 244 && c.g == 149 && c.b == 33), "Thread broke");
                }
                else
                {
                    // The elevated fruit is projected onto the row above. Hiding
                    // the source itself must also stop those still-exposed marks.
                    origin.IsVisible = false;
                    air.Present(zone, tick, 1.45, true);
                    Assert.AreEqual(-1, Mark());
                    origin.IsVisible = true;
                    air.Present(zone, tick, 1.5, true);
                    Assert.AreEqual(-1, Mark(), "No replay on rediscovery");
                }
                air.Present(zone, tick, 2.3, false);
                Assert.AreEqual(-1, Mark());
            }
            finally
            {
                HarvestablePart.Factory = old;
                Object.DestroyImmediate(grid);
            }
        }
    }
}
