using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SpreadWaterLookTests
    {
        private EntityFactory factory;
        private OverworldZoneManager manager;
        private Zone zone;

        private void SetEdition(int edition) => typeof(WorldMap)
            .GetMethod("SetSpreadGeographyVersion", BindingFlags.NonPublic | BindingFlags.Instance)
            .Invoke(manager.WorldMap, new object[] { edition });

        private void Enter(int seed, int wx, int wy, int? edition = null)
        {
            factory = GrovelandsCompositionTests.Factory();
            manager = OverworldZoneManager.CreateDetached(factory, seed, true);
            if (edition.HasValue) SetEdition(edition.Value);
            zone = manager.GetZone(WorldMap.ToZoneID(wx, wy));
            manager.SetActiveZone(zone);
        }

        private LookSnapshot Look(int x, int y) => LookQueryService.BuildSnapshot(null, zone, x, y);

        private void RevealAround(int x, int y)
        {
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    var cell = zone.GetCell(x + dx, y + dy);
                    if (cell != null) cell.Explored = cell.IsVisible = true;
                }
        }

        [TestCase(84, 6, 7, 49, 17)] // The bend seen from the stone ford.
        [TestCase(137, 7, 7, 34, 11)] // The blue ribbon east of the traveler's roadside stop.
        public void LocalInspectionDistinguishesChannelAndWaterloggedGrass(int seed, int wx, int wy, int x, int y)
        {
            Enter(seed, wx, wy);
            RevealAround(x, y);
            var pool = zone.GetCell(x, y).Objects.Single(e => e.BlueprintName == "WaterPuddle");
            int volume = pool.GetPart<LiquidPoolPart>().Volume;
            var stream = Look(x, y);
            Assert.That(stream.Header, Does.EndWith("river water"));
            Assert.That(stream.Summary, Does.Contain("channel"));
            Assert.That(stream.DetailLines.Single(l => l.StartsWith("Contents:")), Does.Contain("river water").And.Not.Contain("puddle"));
            Assert.AreSame(pool, stream.PrimaryEntity);
            Assert.AreEqual(volume, pool.GetPart<LiquidPoolPart>().Volume);
            Assert.AreEqual("puddle of water", pool.GetDisplayName(), "Only the local inspection has geographical context.");

            var traveler = factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(traveler, x, y));
            var occupied = Look(x, y);
            Assert.AreSame(traveler, occupied.PrimaryEntity);
            Assert.That(occupied.DetailLines.Single(l => l.StartsWith("Contents:")), Does.Contain("river water"));

            RevealAround(40, 12);
            Assert.That(Look(40, 12).DetailLines, Does.Contain("On the ground: waterlogged ground"));
            var spill = factory.CreateEntity("WaterPuddle");
            Assert.True(zone.AddEntity(spill, 40, 12));
            Assert.That(Look(40, 12).Header, Does.EndWith("puddle of water"));
            Assert.That(Look(40, 12).DetailLines, Does.Contain("On the ground: water"));
        }

        [TestCase("no visible neighbor")] [TestCase("owner hidden")] [TestCase("fog")] [TestCase("named")]
        [TestCase("fish pond")] [TestCase("ice")] [TestCase("empty")] [TestCase("mixed")]
        [TestCase("overlap")] [TestCase("detached")] [TestCase("inactive")] [TestCase("edition zero")]
        public void OnlyAnObservedOrdinaryStreamGetsARiverTitle(string change)
        {
            Enter(84, 6, 7);
            const int x = 49, y = 17;
            var cell = zone.GetCell(x, y);
            RevealAround(x, y);
            var owner = cell.Objects.Single(e => e.BlueprintName == "WaterPuddle");
            Assert.That(Look(x, y).Header, Does.EndWith("river water"));
            switch (change)
            {
                case "no visible neighbor":
                    zone.ForEachCell((c, xx, yy) => c.IsVisible = c == cell);
                    break;
                case "owner hidden": owner.GetPart<RenderPart>().Visible = false; break;
                case "fog": cell.IsVisible = false; break;
                case "named": owner.GetPart<RenderPart>().DisplayName = "blackwater river"; break;
                case "fish pond": owner.SetTag(FishPond.FishTag); break;
                case "ice": zone.TileState.WriteCoating(x, y, "ice", 20); break;
                case "empty": owner.GetPart<LiquidPoolPart>().Volume = 0; break;
                case "mixed": zone.TileState.WriteCoating(x, y, "oil", 5); break;
                case "overlap": Assert.True(zone.AddEntity(factory.CreateEntity("WaterPuddle"), x, y)); break;
                case "detached": Assert.True(zone.RemoveEntity(owner)); break;
                case "inactive": manager.SetActiveZone(new Zone(WorldMap.WorldMapZoneID)); break;
                case "edition zero": SetEdition(0); break;
            }
            var seen = Look(x, y);
            Assert.That(seen.Header + string.Join("\n", seen.DetailLines), Does.Not.Contain("river water"));
            if (change == "named") Assert.That(seen.Header, Does.EndWith("blackwater river"));
        }

        [Test]
        public void SillRetainsItsOwnRiverDescription()
        {
            Enter(84, 10, 10);
            var townWater = zone.GetReadOnlyEntities().First(e => e.BlueprintName == "WaterPuddle" && (e.HasTag("FlowsEast") || e.HasTag("FlowsSouth")));
            var cell = zone.GetEntityCell(townWater);
            RevealAround(cell.X, cell.Y);
            Assert.That(Look(cell.X, cell.Y).Header, Does.Not.EndWith("river water"));
        }

        [TestCase(1, 9, 10)] [TestCase(2, 6, 7)] [TestCase(3, 6, 7)] [TestCase(4, 6, 7)] [TestCase(5, 6, 7)]
        public void ContinueKeepsThePhysicalRiverOwnerInEachPlannedEdition(int edition, int wx, int wy)
        {
            using var scope = new HotbarSaveFixture(false, false);
            Enter(84, wx, wy, edition);
            var original = zone.GetReadOnlyEntities().First(e =>
            {
                if (e.BlueprintName != "WaterPuddle") return false;
                var at = zone.GetEntityCell(e);
                return zone.GetCell(at.X + 1, at.Y)?.Objects.Any(adjacent => adjacent.BlueprintName == "WaterPuddle") == true;
            });
            var water = zone.GetEntityCell(original);
            RevealAround(water.X, water.Y);
            Assert.That(Look(water.X, water.Y).Header, Does.EndWith("river water"));
            var actor = factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(actor, 48, 17));
            using var stream = new MemoryStream();
            GameSessionState.Capture("river", "test", manager, null, actor).Save(new SaveWriter(stream));
            stream.Position = 0;
            var restored = GameSessionState.Load(new SaveReader(stream, factory));
            zone = restored.ZoneManager.ActiveZone;
            int zonesBefore = restored.ZoneManager.CachedZoneCount;
            RevealAround(water.X, water.Y);
            var seen = Look(water.X, water.Y);
            Assert.That(seen.Header, Does.EndWith("river water"));
            Assert.AreEqual(original.ID, seen.PrimaryEntity.ID);
            Assert.AreEqual(original.GetDisplayName(), seen.PrimaryEntity.GetDisplayName());
            Assert.AreEqual(zonesBefore, restored.ZoneManager.CachedZoneCount);
        }
    }
}
