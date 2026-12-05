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
            Assert.That(WorldInteractionSystem.DescribeCell(cell), Does.Not.Contain("river water"));
            Assert.That(owner.GetPart<ExaminablePart>().BuildWorldExamineLine(zone, cell), Does.Not.Contain("continuous channel"));
            Assert.That(ExamineDocumentBuilder.BuildWorld(owner, zone, cell)?.Title, Is.Not.EqualTo("river water"));
            if (change == "named") Assert.That(seen.Header, Does.EndWith("blackwater river"));
        }

        [Test]
        public void SillRetainsItsOwnRiverDescription()
        {
            Enter(84, 10, 10);
            const int x = 32, y = 19; // The west reach that read as a puddle during native play.
            RevealAround(x, y);
            var water = zone.GetCell(x, y).Objects.Single(e => e.BlueprintName == "WaterPuddle");
            Assert.True(water.HasTag("FlowsEast"));
            var seen = Look(x, y);
            Assert.AreSame(water, seen.PrimaryEntity);
            Assert.That(seen.Header, Does.EndWith("river water"));
            Assert.That(seen.Summary, Does.Contain("channel"));
            Assert.That(seen.DetailLines.Single(l => l.StartsWith("Contents:")), Does.Contain("river water").And.Not.Contain("puddle"));
            Assert.AreEqual("puddle of water", water.GetDisplayName());
        }

        [Test]
        public void SillKeepsItsWellAndOffChannelWaterDistinct()
        {
            Enter(84, 10, 10);
            var well = zone.GetReadOnlyEntities().First(e => e.BlueprintName == "Well");
            var at = zone.GetEntityCell(well);
            RevealAround(at.X, at.Y);
            Assert.That(Look(at.X, at.Y).DetailLines.Single(l => l.StartsWith("Contents:")), Does.Contain(well.GetDisplayName()).IgnoreCase);
            Assert.That(Look(at.X, at.Y).Header, Does.Not.EndWith("river water"));

            var plan = manager.WorldMap.SpreadGeography.At(10, 10);
            var lawn = zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "Grass")
                .Select(zone.GetEntityCell).First(c => !c.IsInterior && c.Objects.Count == 1
                    && plan.TileAt(c.X, c.Y) == SpreadTerrainFeature.None);
            RevealAround(lawn.X, lawn.Y);
            zone.TileState.WriteCoating(lawn.X, lawn.Y, "water", ZoneTileState.Permanent);
            Assert.That(Look(lawn.X, lawn.Y).DetailLines, Does.Contain("On the ground: water"));
            var spill = factory.CreateEntity("WaterPuddle");
            Assert.True(zone.AddEntity(spill, lawn.X, lawn.Y));
            Assert.That(Look(lawn.X, lawn.Y).Header, Does.EndWith("puddle of water"));
        }

        [TestCase("legacy world")] [TestCase("other village")] [TestCase("hidden neighbors")]
        [TestCase("named pool")] [TestCase("replacement spill")]
        public void SillWaterNeedsTheRegionalSiteAndDisclosedOrdinaryChannel(string change)
        {
            Enter(84, 10, 10);
            const int x = 32, y = 19;
            RevealAround(x, y);
            var water = zone.GetCell(x, y).Objects.Single(e => e.BlueprintName == "WaterPuddle");
            switch (change)
            {
                case "legacy world": SetEdition(0); break;
                case "other village": manager.WorldMap.GetPOI(10, 10).Name = "Another village"; break;
                case "hidden neighbors": zone.ForEachCell((c, xx, yy) => c.IsVisible = xx == x && yy == y); break;
                case "named pool": water.GetPart<RenderPart>().DisplayName = "the old millpool"; break;
                case "replacement spill":
                    Assert.True(zone.RemoveEntity(water));
                    Assert.True(zone.AddEntity(factory.CreateEntity("WaterPuddle"), x, y));
                    break;
            }
            var seen = Look(x, y);
            Assert.That(seen.Header + string.Join("\n", seen.DetailLines), Does.Not.Contain("river water"));
            if (change == "named pool") Assert.That(seen.Header, Does.EndWith("the old millpool"));
        }

        [TestCase(1, 9, 10)] [TestCase(2, 6, 7)] [TestCase(3, 6, 7)] [TestCase(4, 6, 7)] [TestCase(5, 6, 7)]
        [TestCase(1, 10, 10)] [TestCase(5, 10, 10)]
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

    public sealed class SpreadRiverInteractionTests : FiftyWorldFixture
    {
        private Cell EnterGantryRiver(out OverworldZoneManager manager)
        {
            manager = OverworldZoneManager.CreateDetached(Factory, 137, true);
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = manager.GetZone(WorldMap.ToZoneID(7, 7));
            manager.SetActiveZone(Zone);
            Assert.True(Zone.AddEntity(Actor, 40, 12));
            Zone.ForEachCell((c, x, y) => c.IsVisible = c.Explored = true);
            return Zone.GetCell(40, 11);
        }

        [Test]
        public void FillRowsAndReceiptsMatchTheSelectedRiverAndCarriedContainers()
        {
            var cell = EnterGantryRiver(out _);
            var source = WorldInteractionSystem.ResolveTarget(cell, Actor);
            Assert.AreEqual("You see the river water.", WorldInteractionSystem.DescribeCell(cell));
            var pool = source.GetPart<LiquidPoolPart>();
            int initialVolume = pool.Volume;
            var skin = Skin(0);
            var single = WorldInteractionSystem.GatherCellActions(source, cell, Actor).Single(row => row.Name == "FillWater");
            Assert.AreEqual("fill the waterskin from the river water (0/3)", single.Display);
            Assert.AreEqual(WaterVesselService.FillSourcePrefix + System.Uri.EscapeDataString(source.ID), single.Command);

            var flask = Carry("LiquidFlask");
            var choices = WorldInteractionSystem.BuildToolGroupActions(cell, Actor, single.Group);
            var fillSkin = choices.Single(row => row.Via == skin);
            var fillFlask = choices.Single(row => row.Via == flask);
            Assert.AreEqual(single.Display, fillSkin.Display);
            Assert.AreEqual(single.Command, fillSkin.Command);
            Assert.AreEqual(ActionTime.OneAction, fillSkin.Time);
            Assert.That(fillFlask.Display, Does.StartWith("fill with water (40,11)"));
            Assert.AreEqual(ActionTime.OneAction, fillFlask.Time);
            Assert.AreEqual(initialVolume, pool.Volume);
            int firstMessage = MessageLog.NextSerialValue;
            Assert.True(Act(fillSkin.Via, fillSkin.Command));
            Assert.AreEqual(3, Units(skin));
            Assert.AreEqual(initialVolume - 3, pool.Volume);
            Assert.True(Act(fillFlask.Via, fillFlask.Command));
            Assert.AreEqual("water", flask.GetPart<LiquidVesselPart>().LiquidId);
            Assert.AreEqual(12, Units(flask));
            Assert.AreEqual(initialVolume - 15, pool.Volume);
            var messages = MessageLog.GetAllEntries().Where(e => e.Serial >= firstMessage).Select(e => e.Text).ToList();
            Assert.That(messages, Does.Contain("You fill the waterskin. (3/3 drinks)"));
            Assert.That(messages, Does.Contain("You fill the flask with water. (12/12)"));
            Assert.That(messages, Has.None.Contains("puddle"));
        }

        [TestCase("unplanned world", "puddle of water")] [TestCase("no visible neighbor", "puddle of water")]
        [TestCase("isolated spill", "puddle of water")] [TestCase("named pool", "willow pool")]
        public void WaterskinFillKeepsThePhysicalSourceNameOutsideARecognizableChannel(string condition, string expected)
        {
            var cell = EnterGantryRiver(out var manager);
            var source = WorldInteractionSystem.ResolveTarget(cell, Actor);
            switch (condition)
            {
                case "unplanned world":
                    typeof(WorldMap).GetMethod("SetSpreadGeographyVersion", BindingFlags.NonPublic | BindingFlags.Instance)
                        .Invoke(manager.WorldMap, new object[] { 0 });
                    break;
                case "no visible neighbor": Zone.ForEachCell((c, x, y) => c.IsVisible = c == cell); break;
                case "isolated spill":
                    cell = Zone.GetEntityCell(Actor);
                    source = Factory.CreateEntity("WaterPuddle");
                    Assert.True(Zone.AddEntity(source, cell.X, cell.Y));
                    break;
                case "named pool": source.GetPart<RenderPart>().DisplayName = expected; break;
            }
            var skin = Skin(1);
            var fill = WorldInteractionSystem.GatherCellActions(source, cell, Actor).Single(row => row.Name == "FillWater");
            Assert.AreEqual("fill the waterskin from the " + expected + " (1/3)", fill.Display);
            Assert.AreSame(skin, fill.Via);
            Assert.AreEqual(WaterVesselService.FillSourcePrefix + System.Uri.EscapeDataString(source.ID), fill.Command);
        }

        [TestCase(84, 10, 10, 32, 19)] [TestCase(137, 7, 7, 34, 11)]
        public void LocalWaterActionsAndBothExamineReadersIdentifyTheSelectedChannel(int seed, int wx, int wy, int x, int y)
        {
            var manager = OverworldZoneManager.CreateDetached(Factory, seed, true);
            var zone = manager.GetZone(WorldMap.ToZoneID(wx, wy));
            manager.SetActiveZone(zone);
            zone.ForEachCell((c, xx, yy) => c.IsVisible = c.Explored = true);
            var cell = zone.GetCell(x, y);
            var water = WorldInteractionSystem.ResolveTarget(cell);
            Assert.AreSame(LookQueryService.BuildSnapshot(null, zone, x, y).PrimaryEntity, water);
            var actor = Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(actor, x, y + 1));
            var examine = water.GetPart<ExaminablePart>();
            Assert.That(WorldInteractionSystem.DescribeCell(cell), Is.EqualTo("You see the river water."));
            string details = examine.BuildWorldExamineLine(zone, cell, actor);
            Assert.That(details, Does.StartWith("You see the river water.").And.Contain("continuous channel"));
            var status = new System.Collections.Generic.List<string>();
            StateReader.CollectMenuStatus(water, zone, cell, actor, status);
            Assert.That(status, Does.Contain("Bring a container that can hold water."));
            var document = ExamineDocumentBuilder.BuildWorld(water, zone, cell, actor);
            Assert.AreEqual("river water", document.Title);
            Assert.That(document.Sections.Single(s => s.Heading == "Description").Text, Does.Contain("continuous channel"));
            var commands = WorldInteractionSystem.GatherCellActions(water, cell, actor).Select(row => row.Command).ToArray();
            Assert.That(commands, Does.Contain("Examine"));
            Assert.That(examine.BuildExamineLine(), Does.StartWith("You see a puddle of water.").And.Not.Contain("continuous channel"));
            Assert.That(examine.BuildWorldExamineLine(zone, zone.GetCell(x, y + 1), actor), Does.StartWith("You see a puddle of water."));

            typeof(WorldMap).GetMethod("SetSpreadGeographyVersion", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(manager.WorldMap, new object[] { 0 });
            Assert.AreEqual("You see the puddle of water.", WorldInteractionSystem.DescribeCell(cell));
            Assert.That(examine.BuildWorldExamineLine(zone, cell, actor), Does.StartWith("You see a puddle of water.").And.Not.Contain("continuous channel"));
            Assert.AreEqual("puddle of water", ExamineDocumentBuilder.BuildWorld(water, zone, cell, actor).Title);
            CollectionAssert.AreEqual(commands, WorldInteractionSystem.GatherCellActions(water, cell, actor).Select(row => row.Command));
        }
    }
}
