using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class StoneFordPresentationTests
    {
        [TestCase(84, 6, 7, true)]
        [TestCase(84, 6, 8, false)]
        [TestCase(137, 7, 7, false)]
        public void LocalStonesAndLookFollowOnlyTheQualifiedPaving(int seed, int wx, int wy, bool qualifies)
        {
            using var scope = new HotbarSaveFixture(false, false);
            using var art = new FlatPixelGreyboxCatalog();
            var manager = OverworldZoneManager.CreateDetached(GrovelandsCompositionTests.Factory(), seed, true);
            var region = manager.WorldMap.SpreadGeography.At(wx, wy);
            var zone = manager.GetZone(WorldMap.ToZoneID(wx, wy));
            manager.SetActiveZone(zone);
            var pavingAtWater = zone.Cells.Cast<Cell>().First(c => (region.TileAt(c.X, c.Y) & SpreadTerrainFeature.Crossing) != 0);
            var crossing = qualifies ? zone.GetCell(44,12) : pavingAtWater;
            var bank = zone.Cells.Cast<Cell>().First(c => region.TileAt(c.X, c.Y) == SpreadTerrainFeature.Road);
            void Check(Cell cell, bool ford)
            {
                cell.Explored = cell.IsVisible = true;
                var road = cell.Objects.Single(e => e.BlueprintName == "RoadStone");
                Assert.AreEqual(ford, region.IsFordTile(cell.X, cell.Y));
                Assert.AreEqual(ford ? road : null, SpreadRegionalGeography.ObservedFordStone(cell));
                Assert.AreEqual(ford, road.GetDisplayName() == "stone ford");
                Assert.AreEqual(ford, road.GetPart<ExaminablePart>().GetDescriptionText().Contains("shallows"));
                var focus = LookQueryService.BuildSnapshot(null, zone, cell.X, cell.Y);
                Assert.AreEqual(ford, focus.Header.Contains("stone ford") || focus.DetailLines.Any(s => s.Contains("stone ford")));
                Assert.True(art.TryResolvePresentation(zone, cell.X, cell.Y, out var view));
                Assert.AreEqual(ford, view.GroundTile.name.Contains("FordSlabs"));
                if (ford)
                {
                    Assert.False(road.GetPart<PhysicsPart>().Solid);
                    Assert.False(zone.TileState.HasCoating(cell.X,cell.Y,"water"));
                    Assert.True(art.TryGetPresentationSubjectSprite(zone, road, cell.X, cell.Y, out var portrait, out _));
                    Assert.AreSame(view.GroundTile.sprite, portrait);
                }
            }
            Check(crossing, qualifies);
            Check(bank, false);
            crossing.IsVisible = false;
            Assert.Null(SpreadRegionalGeography.ObservedFordStone(crossing));
            if (art.TryResolvePresentation(zone, crossing.X, crossing.Y, out var remembered))
                Assert.False(remembered.GroundTile.name.Contains("FordSlabs"));
        }

        [Test]
        public void ContinueUsesTheSameVisiblePavingWithoutRewritingSavedFloorObjects()
        {
            using var scope = new HotbarSaveFixture(false, false);
            var factory = GrovelandsCompositionTests.Factory();
            var manager = OverworldZoneManager.CreateDetached(factory, 84, true);
            var zone = manager.GetZone(WorldMap.ToZoneID(6,7));
            manager.SetActiveZone(zone);
            var tile = zone.GetCell(44,12);
            tile.IsVisible = tile.Explored = true;
            var stone = SpreadRegionalGeography.ObservedFordStone(tile);
            Assert.NotNull(stone);
            string id = stone.ID;
            var player = factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(player,44,12));
            Assert.That(LookQueryService.BuildSnapshot(player,zone,44,12).DetailLines, Does.Contain("Underfoot: stone ford."));
            using var stream = new MemoryStream();
            GameSessionState.Capture("ford", "study", manager, null, player).Save(new SaveWriter(stream));
            stream.Position = 0;
            var restored = GameSessionState.Load(new SaveReader(stream, factory));
            var seen = restored.ZoneManager.ActiveZone.GetCell(44,12);
            seen.IsVisible = seen.Explored = true;
            var sameStone = SpreadRegionalGeography.ObservedFordStone(seen);
            Assert.NotNull(sameStone);
            Assert.AreEqual(id, sameStone.ID);
            Assert.AreEqual("RoadStone", sameStone.BlueprintName);
            Assert.AreEqual("stone ford", sameStone.GetDisplayName());
            sameStone.GetPart<RenderPart>().Visible = false;
            Assert.Null(SpreadRegionalGeography.ObservedFordStone(seen));
        }
    }
}
