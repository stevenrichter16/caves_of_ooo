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
            Assert.That(here.DetailLines.Single(line => line.StartsWith("Seen here:")), Is.EqualTo("Seen here: well"));
            Assert.That(here.DetailLines.Any(line => line.StartsWith("Terrain:") && line.Contains("river")));
            var adjacent = strategic.GetCell(x - 1, y);
            adjacent.IsVisible = adjacent.Explored = true;
            Assert.That(LookQueryService.BuildSnapshot(restored.Player, strategic, x - 1, y).DetailLines
                .Any(line => line.StartsWith("Seen here:")), Is.False);
            Assert.AreEqual(cached, restored.ZoneManager.CachedZoneCount);
        }
    }
}
