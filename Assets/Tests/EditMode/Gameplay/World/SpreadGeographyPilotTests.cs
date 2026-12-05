using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SpreadGeographyPilotTests
    {
        const SpreadTerrainFeature Connections = SpreadTerrainFeature.River | SpreadTerrainFeature.Road;

        [TestCase(101)]
        [TestCase(107)]
        [TestCase(119)]
        public void SharedRiverAndRoadEdgesMeetAtTheSameGroundTile(int seed)
        {
            var manager = OverworldZoneManager.CreateDetached(null, seed, true);
            var plan = manager.WorldMap.SpreadGeography;
            int wetEdges = 0, pavedEdges = 0;
            void Compare(SpreadTerrainFeature a, SpreadTerrainFeature b, int x, int y)
            {
                Assert.That(a & Connections, Is.EqualTo(b & Connections), $"Chunk {x},{y}");
                if ((a & SpreadTerrainFeature.River) != 0) wetEdges++;
                if ((a & SpreadTerrainFeature.Road) != 0) pavedEdges++;
            }
            for (int y = 0; y < WorldMap.Height; y++)
            for (int x = 0; x < WorldMap.Width; x++)
            {
                var cell = plan.At(x, y);
                if (cell == null) continue;
                var east = x + 1 < WorldMap.Width ? plan.At(x + 1, y) : null;
                var south = y + 1 < WorldMap.Height ? plan.At(x, y + 1) : null;
                if (east != null)
                    for (int i = 0; i < Zone.Height; i++)
                        Compare(cell.TileAt(Zone.Width - 1, i), east.TileAt(0, i), x, y);
                if (south != null)
                    for (int i = 0; i < Zone.Width; i++)
                        Compare(cell.TileAt(i, Zone.Height - 1), south.TileAt(i, 0), x, y);
            }
            Assert.Positive(wetEdges);
            Assert.Positive(pavedEdges);
            Assert.Zero(manager.CachedZoneCount, "Examining regional geography must leave the ground ungenerated.");
        }

        [Test]
        public void OnePuddleDoesNotMakeARiverOrAWetland()
        {
            Assert.That(SpreadRegionCell.Classify(false, 1, 0, 0, 0, 0), Is.EqualTo(SpreadTerrainFeature.None));
        }

        [TestCase(101)]
        [TestCase(107)]
        [TestCase(119)]
        [TestCase(11)]
        [TestCase(64)]
        [TestCase(83)]
        [TestCase(317)]
        [TestCase(2057)]
        public void GeneratedGroundSupportsTheIndicatedFactorsAndKeepsTownServices(int seed)
        {
            using var scope = new HotbarSaveFixture(false, false);
            var manager = OverworldZoneManager.CreateDetached(GrovelandsCompositionTests.Factory(), seed, true);
            var plan = manager.WorldMap.SpreadGeography;
            int mixed = 0;
            for (int y = 8; y <= 11; y++)
            for (int x = 7; x <= 10; x++)
            {
                var cell = plan.At(x, y);
                if (cell == null) continue;
                var id = WorldMap.ToZoneID(x, y, 0);
                var zone = manager.GetZone(id);
                Assert.NotNull(zone, id);
                AssertGroundFactors(zone, cell);
                int mask = (int)cell.Features;
                if ((mask & (mask - 1)) != 0) mixed++;
            }
            Assert.Positive(mixed);
            Assert.AreEqual("Sill", manager.WorldMap.GetPOI(10, 10).Name);
            Assert.AreEqual("Gantry", manager.WorldMap.GetPOI(7, 8).Name);
            var sill = manager.GetZone(WorldMap.ToZoneID(10,10,0));
            Assert.True(sill.GetAllEntities().Any(e => e.HasPart<OvenSitePart>()), "Sill retains its village oven.");
            var stairs = sill.GetAllEntities().Where(e => e.HasPart<StairsDownPart>()).Select(sill.GetEntityCell).ToArray();
            var links = manager.GetConnections(sill.ZoneID).Where(c => c.SourceZoneID == sill.ZoneID && c.Type == "StairsDown").ToArray();
            Assert.AreEqual(stairs.Length, links.Length, "Every rolled entrance should have exactly one connection.");
            var reachable = ConnectivityBuilder.FloodFill(sill, 36, 12);
            foreach (var stair in stairs)
            {
                Assert.False(sill.TileState.HasCoating(stair.X, stair.Y, "water"), "The stairs landed in the river.");
                Assert.True(reachable[stair.X, stair.Y], "The stairs are cut off from the square.");
                Assert.True(links.Any(c => c.SourceX == stair.X && c.SourceY == stair.Y
                    && c.TargetZoneID == WorldMap.GetZoneBelow(sill.ZoneID) && c.TargetX == stair.X && c.TargetY == stair.Y));
            }
        }

        internal static void AssertGroundFactors(Zone zone, SpreadRegionCell cell)
        {
            int wet = 0, channel = 0, trees = 0, fields = 0, paving = 0, ford = 0;
            for (int j = 0; j < Zone.Height; j++)
            for (int i = 0; i < Zone.Width; i++)
            {
                var flags = cell.TileAt(i, j);
                var objects = zone.GetCell(i, j).Objects;
                bool river = (flags & SpreadTerrainFeature.River) != 0;
                bool crossing = (flags & SpreadTerrainFeature.Crossing) != 0;
                bool water = zone.TileState.HasCoating(i, j, "water");
                if (river && !crossing && water) channel++;
                if (!river && water) wet++;
                if (objects.Any(e => e.BlueprintName == "Tree")) trees++;
                if (objects.Any(e => e.BlueprintName == "CropRow" || e.BlueprintName == "RipeCropRow")) fields++;
                bool paved = objects.Any(e => e.BlueprintName == "RoadStone" || e.BlueprintName == "Cobblestone");
                if (paved) paving++;
                if (crossing && paved && !water) ford++;
            }
            var actual = SpreadRegionCell.Classify(channel > 0, wet, trees, fields, paving, ford);
            Assert.That(cell.Features, Is.EqualTo(actual),
                $"{zone.ZoneID} promised {cell.Features}, found {actual} (wet ground {wet}, trees {trees}, crops {fields}, ford {ford}).");
        }

        [TestCase(101)]
        [TestCase(119)]
        public void ActualTerrainSurvivesContinueAndChangingVisitOrder(int seed)
        {
            using var scope = new HotbarSaveFixture(false, false);
            var factory = GrovelandsCompositionTests.Factory();
            var forward = OverworldZoneManager.CreateDetached(factory, seed, true);
            var reverse = OverworldZoneManager.CreateDetached(factory, seed, true);
            const string first = "Overworld.9.10.0", second = "Overworld.10.11.0";
            var visited = forward.GetZone(first);
            forward.SetActiveZone(visited);
            var actor = new Entity { ID = "walker", BlueprintName = "Player" };
            actor.SetTag("Player");
            Assert.True(visited.AddEntity(actor, 0, 0));
            var destination = reverse.GetZone(second);
            var origin = reverse.GetZone(first);

            using var stream = new MemoryStream();
            GameSessionState.Capture("walk", "pilot", forward, null, actor).Save(new SaveWriter(stream));
            stream.Position = 0;
            var resumed = GameSessionState.Load(new SaveReader(stream, factory)).ZoneManager;
            Assert.AreEqual(1, resumed.CachedZoneCount);
            AssertSameTerrain(origin, resumed.GetZone(first), "visited ground after Continue");
            AssertSameTerrain(destination, resumed.GetZone(second), "first visit after Continue");
        }

        internal static void AssertSameTerrain(Zone expected, Zone actual, string context)
        {
            var before = MaterialSignature(expected);
            var after = MaterialSignature(actual);
            for (int i = 0; i < before.Length; i++)
            {
                if (before[i] == after[i]) continue;
                int x = i % Zone.Width, y = i / Zone.Width;
                string Describe(Zone z) => string.Join(", ", z.GetCell(x,y).Objects.Select(e => e.BlueprintName))
                    + " / " + string.Join(", ", z.TileState.Get(x,y)?.Coatings.Select(c => c.Id + " " + c.Turns) ?? new string[0]);
                Assert.Fail($"{context} in {expected.ZoneID} at {x},{y}: {Describe(expected)} => {Describe(actual)}");
            }
        }

        static byte[] MaterialSignature(Zone zone)
        {
            var result = new byte[Zone.Width * Zone.Height];
            for (int y = 0; y < Zone.Height; y++)
            for (int x = 0; x < Zone.Width; x++)
            {
                int material = zone.TileState.HasCoating(x, y, "water") ? 1 : 0;
                foreach (var entity in zone.GetCell(x, y).Objects)
                    switch (entity.BlueprintName)
                    {
                        case "WaterPuddle": material |= 2; break;
                        case "Tree": material |= 4; break;
                        case "RoadStone": material |= 8; break;
                        case "CropRow": case "RipeCropRow": material |= 16; break;
                    }
                result[y * Zone.Width + x] = (byte)material;
            }
            return result;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ContinueKeepsTheGenerationRulesForUnvisitedAndVisitedGround(bool newRules)
        {
            using var scope = new HotbarSaveFixture(false, false);
            var manager = OverworldZoneManager.CreateDetached(null, 101, newRules);
            var visited = new Zone("Overworld.10.10.0");
            var actor = new Entity { ID = "traveler", BlueprintName = "Player" };
            actor.SetTag("Player");
            visited.AddEntity(actor, 15, 11);
            manager.SetActiveZone(visited);
            var resident = new Entity { ID = "remembered-oven", BlueprintName = "Oven" };
            visited.AddEntity(resident, 12, 11);
            var loaded = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("region", "pilot", manager, null, actor));
            var map = loaded.ZoneManager.WorldMap;
            Assert.AreEqual(newRules, map.SpreadGeography != null);
            if (newRules)
            {
                Assert.AreEqual(WorldMap.CurrentSpreadGeographyVersion, loaded.World.GetIntProperty("SpreadRegionalGeographyVersion"));
                Assert.AreEqual(Signature(manager.WorldMap.SpreadGeography), Signature(map.SpreadGeography));
            }
            Assert.AreEqual(1, loaded.ZoneManager.CachedZoneCount);
            Assert.AreEqual("remembered-oven", loaded.ZoneManager.ActiveZone.GetCell(12, 11).Objects.Single().ID);
        }

        static int Signature(SpreadRegionalGeography plan)
        {
            int hash = 17;
            for (int y = 8; y <= 11; y++)
            for (int x = 7; x <= 10; x++)
            {
                var cell = plan.At(x, y);
                if (cell == null) continue;
                for (int j = 0; j < Zone.Height; j++)
                for (int i = 0; i < Zone.Width; i++)
                    hash = unchecked(hash * 31 + (int)cell.TileAt(i, j));
            }
            return hash;
        }
    }
}
