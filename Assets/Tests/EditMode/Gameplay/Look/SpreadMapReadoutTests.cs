using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SpreadMapReadoutTests
    {
        [Test]
        public void OnlyObservedLandmarksSurviveContinueAndOnlyTheirOwnMapCellRecallsThem()
        {
            using var session = new HotbarSaveFixture(false, false);
            var manager = OverworldZoneManager.CreateDetached(null, 311, true);
            var home = new Zone("Overworld.10.10.0");
            manager.SetActiveZone(home);
            var actor = new Entity { ID = "reader", BlueprintName = "Player" };
            actor.SetTag("Player");
            home.AddEntity(actor, 21, 9);
            var well = new Entity { ID = "spring", BlueprintName = "Well" };
            well.AddPart(new PhysicsPart());
            well.AddPart(new RenderPart { Visible = true });
            well.AddPart(new WellPart());
            home.AddEntity(well, 20, 9);
            var stairs = new Entity { ID = "steps", BlueprintName = "StairsDown" };
            stairs.AddPart(new PhysicsPart());
            stairs.AddPart(new RenderPart { Visible = true });
            stairs.AddPart(new StairsDownPart());
            home.AddEntity(stairs, 24, 9);
            home.GetEntityCell(well).Explored = home.GetEntityCell(well).IsVisible = true;
            home.GetEntityCell(stairs).Explored = true;
            SpreadMapReadout.Observe(actor, home, home.GetEntityCell(well));
            SpreadMapReadout.Observe(actor, home, home.GetEntityCell(stairs));

            var strategic = new Zone(WorldMap.WorldMapZoneID);
            var (x, y) = WorldMap.WorldCellToZoneCell(10, 10);
            Assert.True(home.TryTransferEntityTo(actor, strategic, x, y));
            manager.SetActiveZone(strategic);
            var restored = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("reader", "test", manager, null, actor));
            strategic = restored.ZoneManager.ActiveZone;
            int cached = restored.ZoneManager.CachedZoneCount;
            var tile = strategic.GetCell(x, y);
            tile.IsVisible = tile.Explored = true;
            var here = LookQueryService.BuildSnapshot(restored.Player, strategic, x, y);
            Assert.That(here.DetailLines[0], Does.StartWith("Terrain:").And.Contain("river"));
            Assert.AreEqual("Seen here: well", here.DetailLines[1], "Keep the earned landmark above the survey status.");
            Assert.AreEqual("Ground: charted on foot", here.DetailLines[2]);
            var adjacent = strategic.GetCell(x - 1, y);
            adjacent.IsVisible = adjacent.Explored = true;
            var other = LookQueryService.BuildSnapshot(restored.Player, strategic, x - 1, y);
            Assert.That(other.DetailLines.Any(line => line.StartsWith("Seen here:")), Is.False);
            CollectionAssert.Contains(other.DetailLines, "Ground: uncharted");
            Assert.AreEqual(cached, restored.ZoneManager.CachedZoneCount);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MapLookUsesExploredSurfaceCellsOutsideThePlannedRegionWithoutGeneratingGround(bool generated)
        {
            var manager = OverworldZoneManager.CreateDetached(null, 84, generated);
            var chart = new Zone(WorldMap.WorldMapZoneID);
            manager.SetActiveZone(chart);
            var player = new Entity { BlueprintName = "Player" };
            player.SetTag("Player");
            var (x, y) = WorldMap.WorldCellToZoneCell(1, 1);
            chart.AddEntity(player, x, y);
            var tile = chart.GetCell(x, y);
            tile.IsVisible = tile.Explored = true;
            var ground = new Zone(WorldMap.ToZoneID(1, 1));
            Assert.Null(manager.WorldMap.SpreadGeography?.At(1, 1));
            Assert.False(manager.CachedZones.ContainsKey(ground.ZoneID));
            var absent = LookQueryService.BuildSnapshot(player, chart, x, y);
            CollectionAssert.Contains(absent.DetailLines, "Ground: uncharted");
            Assert.AreEqual(1, manager.CachedZoneCount);

            manager.CachedZones.Add(ground.ZoneID, ground);
            var unseen = LookQueryService.BuildSnapshot(player, chart, x, y);
            CollectionAssert.Contains(unseen.DetailLines, "Ground: uncharted");
            ground.GetCell(Zone.Width - 1, Zone.Height - 1).Explored = true;
            Assert.False(manager.WorldMap.IsVisited(1, 1), "Walking across an edge can leave the travel flag unset.");
            var explored = LookQueryService.BuildSnapshot(player, chart, x, y);
            CollectionAssert.Contains(explored.DetailLines, "Ground: charted on foot");
            Assert.False(explored.DetailLines.Any(line => line.StartsWith("Seen here:")));
            Assert.AreEqual(2, manager.CachedZoneCount);
        }
    }
}
