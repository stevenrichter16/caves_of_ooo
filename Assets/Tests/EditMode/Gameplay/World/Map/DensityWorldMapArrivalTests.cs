using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class DensityWorldMapArrivalTests
    {
        private EntityFactory factory;
        private ZoneManager manager;
        private Zone map, target;
        private Entity player;

        [SetUp]
        public void Setup()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,
                "Resources/Content/Blueprints/Objects.json")));
            manager = new ZoneManager(factory, 1);
            map = new Zone(WorldMap.WorldMapZoneID);
            target = new Zone(WorldMap.ToZoneID(19, 1, 0));
            manager.CachedZones[target.ZoneID] = target;
            var marker = new Entity { ID = Guid.NewGuid().ToString("N") };
            marker.AddPart(new WorldMapCellPart { WorldX = 19, WorldY = 1 });
            map.AddEntity(marker, 40, 12);
            player = new Entity { ID = Guid.NewGuid().ToString("N") };
            player.Tags["Player"] = "";
            player.Tags["Creature"] = "";
            player.AddPart(new PhysicsPart { Solid = true });
            map.AddEntity(player, 40, 12);
        }

        private Entity Block(int x, int y)
        {
            var blocker = new Entity { ID = Guid.NewGuid().ToString("N") };
            blocker.AddPart(new PhysicsPart { Solid = true });
            target.AddEntity(blocker, x, y);
            return blocker;
        }

        private ZoneTransitionResult Descend() => WorldMapTraversal.Descend(player, map, manager);

        private void AssertClearArrival(ZoneTransitionResult result)
        {
            Assert.IsTrue(result.Success, result.ErrorReason);
            Assert.IsNull(map.GetEntityCell(player));
            Assert.IsTrue(target.CanPlaceFootprint(player, result.NewPlayerX, result.NewPlayerY),
                "Arrival must satisfy the same complete-body collision rule as movement.");
            Assert.AreEqual((result.NewPlayerX, result.NewPlayerY), target.GetEntityPosition(player));
        }

        [Test]
        public void Descend_RealDesertProwlerAtCenter_RemainsSeparateFromPlayer()
        {
            var boss = factory.CreateEntity("DesertProwler");
            Assert.IsTrue(boss.GetPart<PhysicsPart>().Solid);
            Assert.IsFalse(boss.HasTag("Solid"), "this is the actual tag-versus-Physics regression");
            target.AddEntity(boss, 40, 12);
            AssertClearArrival(Descend());
            Assert.AreEqual((40, 12), target.GetEntityPosition(boss), "arrival never relocates the boss");
            Assert.AreNotEqual(target.GetEntityPosition(boss), target.GetEntityPosition(player));
        }

        [Test]
        public void Descend_PhysicsOnlyFurnitureAlsoBlocksArrival()
        {
            var furniture = Block(40, 12);
            AssertClearArrival(Descend());
            Assert.AreNotEqual(target.GetEntityPosition(furniture), target.GetEntityPosition(player));
        }

        [Test]
        public void Descend_FallbackSkipsOccupiedCandidate_KeepingExistingSearchOrder()
        {
            Block(40, 12);
            Block(39, 11);
            var result = Descend();
            AssertClearArrival(result);
            Assert.AreEqual((39, 12), target.GetEntityPosition(player));
        }

        [TestCase(true)] [TestCase(false)]
        public void Descend_SavedLocationUsesSameCollisionRule(bool blocked)
        {
            player.AddPart(new WorldMapPart { LastZoneIDOnSurface = target.ZoneID, LastZoneX = 20, LastZoneY = 9 });
            if (blocked) Block(20, 9);
            AssertClearArrival(Descend());
            Assert.AreEqual(blocked ? (19, 8) : (20, 9), target.GetEntityPosition(player));
        }

        [Test]
        public void Descend_NoCollisionFreeCell_FailsWithoutDetachingPlayer()
        {
            target.ForEachCell((cell, x, y) => Block(x, y));
            var result = Descend();
            Assert.IsFalse(result.Success);
            Assert.AreEqual((40, 12), map.GetEntityPosition(player));
            Assert.IsNull(target.GetEntityCell(player));
        }

        [Test]
        public void Descend_WholePlayerFootprintMustFitBeforeLeavingMap()
        {
            map.RemoveEntity(player);
            player.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;1,0" });
            map.AddEntity(player, 40, 12);
            Block(41, 12);
            var result = Descend();
            AssertClearArrival(result);
            Assert.AreNotEqual((40, 12), target.GetEntityPosition(player));
        }

        [TestCase(false)] [TestCase(true)]
        public void Descend_EmptyCenterAndReservedCenterRemainValid(bool reserved)
        {
            if (reserved) target.GenReservedCells.Add((40, 12));
            AssertClearArrival(Descend());
            Assert.AreEqual((40, 12), target.GetEntityPosition(player),
                "Generation reservations protect arrival sites; they must not prevent travel.");
        }

        [Test]
        public void Descend_NonblockingPoolAndLooseItemKeepExistingArrivalSemantics()
        {
            var pool = factory.CreateEntity("OilSlick");
            var item = factory.CreateEntity("Dagger");
            target.AddEntity(pool, 40, 12);
            target.AddEntity(item, 40, 12);
            AssertClearArrival(Descend());
            Assert.AreEqual((40, 12), target.GetEntityPosition(player));
            Assert.IsTrue(target.GetCell(40, 12).Objects.Contains(pool));
            Assert.IsTrue(target.GetCell(40, 12).Objects.Contains(item));
        }

        private OverworldZoneManager UseSpread(int seed, int x, int y, bool generate = false, int? edition = 4)
        {
            var overworld = OverworldZoneManager.CreateDetached(factory, seed, true);
            if (edition.HasValue)
                typeof(WorldMap).GetMethod("SetSpreadGeographyVersion", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(overworld.WorldMap, new object[] { edition.Value });
            manager = overworld;
            var marker = map.GetCell(40, 12).Objects.Select(o => o.GetPart<WorldMapCellPart>()).First(p => p != null);
            marker.WorldX = x;
            marker.WorldY = y;
            string id = WorldMap.ToZoneID(x, y);
            target = generate ? manager.GetZone(id) : new Zone(id);
            manager.CachedZones[id] = target;
            return overworld;
        }

        private void Ground(int x, int y, bool damp)
        {
            target.AddEntity(factory.CreateEntity("Grass"), x, y);
            if (damp) target.TileState.WriteCoating(x, y, "water", ZoneTileState.Permanent);
        }

        [TestCase(84, 6, 7)]
        [TestCase(137, 7, 7)]
        public void DampRegionalCenterLandsOnWalkableDryGround(int seed, int x, int y)
        {
            var overworld = UseSpread(seed, x, y, generate: true);
            Assert.True(target.TileState.HasCoating(40, 12, "water"));
            var before = target.TileState.ToSaveString();
            var result = Descend();
            AssertClearArrival(result);
            int ax = result.NewPlayerX, ay = result.NewPlayerY;
            bool Dry(int xx, int yy) => target.CanPlaceFootprint(player, xx, yy)
                && !target.TileState.HasCoating(xx, yy, "water")
                && !target.GetCell(xx, yy).Occupants.Any(e => e.GetPart<LiquidPoolPart>()?.Volume > 0);
            Assert.True(Dry(ax, ay));
            Assert.That(Math.Abs(ax - 40) + Math.Abs(ay - 12), Is.InRange(1, 8));
            Assert.True(Dry(ax - 1, ay) || Dry(ax + 1, ay) || Dry(ax, ay - 1) || Dry(ax, ay + 1));
            Assert.AreEqual(before, target.TileState.ToSaveString());
            var region = overworld.WorldMap.SpreadGeography.At(x, y);
            TestContext.WriteLine($"Seed {seed}, chunk [{x},{y}], arrival [{ax},{ay}], {region.TileAt(ax, ay)}, "
                + $"ford {region.IsFordTile(ax, ay)}; ground {string.Join(",", target.GetCell(ax, ay).Objects.Select(e => e.BlueprintName))}");
        }

        [Test]
        public void NewWorldKeepsTheApproachToTheFordOnFoot()
        {
            UseSpread(84, 6, 7, generate: true, edition: null);
            Assert.True(target.TileState.HasCoating(40, 12, "water"));
            AssertClearArrival(Descend());
            Assert.AreEqual((40, 12), target.GetEntityPosition(player));
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void OlderEditionsKeepTheDampCenter(int edition)
        {
            UseSpread(84, 6, 7, edition: edition);
            Ground(40, 12, true);
            Ground(40, 11, false);
            Ground(40, 10, false);
            AssertClearArrival(Descend());
            Assert.AreEqual((40, 12), target.GetEntityPosition(player));
        }

        [TestCase(10, 10)] // Sill
        [TestCase(7, 8)]   // Gantry
        [TestCase(6, 6)]   // Cinderhold
        [TestCase(11, 10)] // authored glade outside the region plan
        public void AuthoredDestinationsKeepTheirLanding(int x, int y)
        {
            UseSpread(84, x, y);
            Ground(40, 12, true);
            Ground(40, 11, false);
            Ground(40, 10, false);
            AssertClearArrival(Descend());
            Assert.AreEqual((40, 12), target.GetEntityPosition(player));
        }

        [TestCase("dry")] [TestCase("spill")] [TestCase("pool")]
        public void OnlyAGeographicWaterMarginShiftsTheLanding(string center)
        {
            UseSpread(84, 6, 7);
            Ground(40, 12, center == "pool");
            Ground(40, 11, false);
            Ground(40, 10, false);
            if (center == "pool") target.AddEntity(factory.CreateEntity("WaterPuddle"), 40, 12);
            if (center == "spill") target.TileState.WriteCoating(40, 12, "water", 10);
            AssertClearArrival(Descend());
            Assert.AreEqual((40, 12), target.GetEntityPosition(player));
        }

        [TestCase("open-water")] [TestCase("solid")] [TestCase("interior")] [TestCase("excluded")]
        [TestCase("isolated")] [TestCase("too-far")]
        public void DryDefaultCannotSkipABarrierOrLandOnAnIsolatedTile(string condition)
        {
            UseSpread(84, 6, 7);
            Ground(40, 12, true);
            Ground(41, 12, condition != "isolated");
            if (condition != "isolated")
            {
                int end = condition == "too-far" ? 50 : 43;
                for (int x = 42; x <= end; x++) Ground(x, 12, x < end - 1);
            }
            if (condition == "solid") Block(41, 12);
            if (condition == "open-water") target.AddEntity(factory.CreateEntity("WaterPuddle"), 41, 12);
            if (condition == "interior") target.GetCell(41, 12).IsInterior = true;
            if (condition == "excluded") target.GetCell(41, 12).Objects.First().SetTag("ExcludeZoneArrival");
            AssertClearArrival(Descend());
            Assert.AreEqual((40, 12), target.GetEntityPosition(player));
        }

        [Test]
        public void RememberedDampSpotWinsEvenWhenThereIsDryGround()
        {
            UseSpread(84, 6, 7);
            Ground(40, 12, true);
            Ground(40, 11, false);
            Ground(40, 10, false);
            player.AddPart(new WorldMapPart { LastZoneIDOnSurface = target.ZoneID, LastZoneX = 40, LastZoneY = 12 });
            AssertClearArrival(Descend());
            Assert.AreEqual((40, 12), target.GetEntityPosition(player));
        }

        [Test]
        public void DryDefaultChecksTheTravelersWholeBody()
        {
            UseSpread(84, 6, 7);
            map.RemoveEntity(player);
            player.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;1,0" });
            Assert.True(map.AddEntity(player, 40, 12));
            for (int x = 40; x <= 41; x++)
                for (int y = 9; y <= 13; y++) Ground(x, y, x == 41 && y >= 11);
            AssertClearArrival(Descend());
            Assert.AreEqual((40, 10), target.GetEntityPosition(player));
        }
    }
}
