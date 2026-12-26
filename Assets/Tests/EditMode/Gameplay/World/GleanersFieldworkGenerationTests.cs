using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class GleanersFieldworkGenerationTests
    {
        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        HaulingContentScope content;
        [SetUp] public void Setup() { content = new HaulingContentScope(); content.Seed(64); }
        [TearDown] public void Cleanup() { content.Dispose(); }

        const string DryBranch = "GleanersDryBranch";
        const string Timber = "SalvagedTimber";

        [Test]
        public void GleanersDryBranchFromTheToolKeepsItsWeatherAndSpentChecks()
        {
            WithDryBranch((_, zone, actor, branch, clock) =>
            {
                clock.AdvanceClock(BranchWeatherTick(zone, 0, false));
                var tool = content.Factory.CreateEntity("Hatchet");
                var pack = actor.GetPart<InventoryPart>();
                Assert.True(pack.AddObject(tool));
                InventoryAction[] Offers() => InventorySystem.GetActions(actor, tool)
                    .Where(a => a.Command?.StartsWith("CutTimber|", StringComparison.Ordinal) == true).ToArray();
                var row = Offers().Single();
                Assert.True(InventorySystem.PerformAction(actor, tool, row.Command, zone));
                Assert.That(zone.GetEntityCell(branch), Is.SameAs(zone.GetCell(43, 8)));
                Assert.True(branch.GetPart<HarvestablePart>().Harvested);
                Assert.IsEmpty(Offers());
                Assert.That(pack.Objects.Count(item => item.BlueprintName == Timber), Is.EqualTo(1));
            });
        }

        [Test]
        public void GleanersDryBranchFreshFieldworkKeepsOneFixedOwnerAndOneOrdinaryYield()
        {
            WithDryBranch((manager, zone, actor, branch, clock) =>
            {
                var site = zone.GetCell(43, 8);
                Assert.That(zone.GetEntityCell(branch), Is.SameAs(site));
                Assert.False(site.IsInterior);
                Assert.False(branch.GetPart<PhysicsPart>().Takeable);
                Assert.False(branch.GetPart<PhysicsPart>().Solid);
                Assert.That(manager.GetZone(GleanersDistrict.SurfaceID), Is.SameAs(zone));
                Assert.That(zone.GetReadOnlyEntities().Where(owner => owner.BlueprintName == DryBranch).Single(), Is.SameAs(branch));

                clock.AdvanceClock(BranchWeatherTick(zone, season: 0, raining: false));
                var hatchet = content.Factory.CreateEntity("Hatchet");
                var pack = actor.GetPart<InventoryPart>();
                Assert.True(pack.AddObject(hatchet));
                var row = OpenBranchHarvestRows(zone, actor).Single();
                Assert.That(UseGuides.SectionText(hatchet, zone, null, actor), Does.Contain(row.Display));
                var before = BranchReader(branch, zone, actor);
                Assert.That(before, Is.Not.Empty);
                Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(row.Via ?? branch, row.Command), actor, zone).Success);

                var timber = pack.Objects.Single(owner => owner.BlueprintName == Timber);
                Assert.That(timber.GetPart<PhysicsPart>().InInventory, Is.SameAs(actor));
                Assert.False(timber.HasEffect<WetEffect>());
                Assert.That(timber.GetPart<StackerPart>()?.StackCount ?? 1, Is.EqualTo(1));
                Assert.That(pack.Objects, Does.Contain(hatchet));
                Assert.That(zone.GetEntityCell(branch), Is.SameAs(site));
                Assert.True(branch.GetPart<HarvestablePart>().Harvested);
                Assert.That(UseGuides.SectionText(hatchet, zone, null, actor), Does.Not.Contain(row.Display));
                Assert.That(BranchReader(branch, zone, actor), Is.Not.EqualTo(before));
                Assert.That(OpenBranchHarvestRows(zone, actor), Is.Empty);
                Assert.False(InventorySystem.PerformAction(actor, branch, "Harvest", zone));
                Assert.That(pack.Objects.Count(owner => owner.BlueprintName == Timber), Is.EqualTo(1));
            });
        }

        [TestCase("none", 0, false)]
        [TestCase("Dagger", 0, false)]
        [TestCase("Hatchet", 0, true)]
        [TestCase("Hatchet", 1, false)]
        public void GleanersDryBranchNeedsTheDrySeasonAndARealWoodTool(string tool, int season, bool raining)
        {
            WithDryBranch((_, zone, actor, branch, clock) =>
            {
                clock.AdvanceClock(BranchWeatherTick(zone, season, raining));
                var pack = actor.GetPart<InventoryPart>();
                if (tool != "none") Assert.True(pack.AddObject(content.Factory.CreateEntity(tool)));
                if (tool == "Hatchet")
                    Assert.That(UseGuides.SectionText(pack.Objects.Single(o => o.BlueprintName == tool), zone, null, actor),
                        Does.Not.Contain("cut one salvaged timber"));
                if (tool == "Hatchet") Assert.False(InventorySystem.GetActions(actor, pack.Objects.Single(o => o.BlueprintName == tool))
                    .Any(row => row.Command?.StartsWith("CutTimber|") == true));
                int tick = clock.TickCount;
                Assert.That(OpenBranchHarvestRows(zone, actor), Is.Empty);
                Assert.False(InventorySystem.PerformAction(actor, branch, "Harvest", zone));
                Assert.False(branch.GetPart<HarvestablePart>().Harvested);
                Assert.That(pack.Objects.Any(owner => owner.BlueprintName == Timber), Is.False);
                Assert.That(clock.TickCount, Is.EqualTo(tick));
            });
        }

        [Test] public void GleanersDryBranchUsesLocalDryFootingAsWellAsRegionalWeather()
        {
            WithDryBranch((_, zone, actor, branch, clock) =>
            {
                clock.AdvanceClock(BranchWeatherTick(zone, 0, false));
                Assert.True(actor.GetPart<InventoryPart>().AddObject(content.Factory.CreateEntity("Hatchet")));
                Assert.That(OpenBranchHarvestRows(zone, actor), Has.Length.EqualTo(1));
                var ready = BranchReader(branch, zone, actor);
                zone.TileState.WriteCoating(43, 8, "water", 10);
                Assert.That(OpenBranchHarvestRows(zone, actor), Is.Empty);
                Assert.That(BranchReader(branch, zone, actor), Is.Not.EqualTo(ready));
                Assert.False(InventorySystem.PerformAction(actor, branch, "Harvest", zone));
                Assert.False(branch.GetPart<HarvestablePart>().Harvested);
                Assert.True(zone.TileState.RemoveCoating(43, 8, "water"));
                Assert.That(OpenBranchHarvestRows(zone, actor), Has.Length.EqualTo(1));
            });
        }

        void WithDryBranch(Action<OverworldZoneManager, Zone, Entity, Entity, TurnManager> use)
        {
            var previousClock = TurnManager.Active;
            var previousFactory = HarvestablePart.Factory;
            var previousActiveZone = SettlementRuntime.ActiveZone;
            try
            {
                var manager = OverworldZoneManager.CreateDetached(content.Factory, 64, true);
                var zone = manager.GetZone(GleanersDistrict.SurfaceID);
                var branch = zone.GetReadOnlyEntities().SingleOrDefault(owner => owner.BlueprintName == DryBranch);
                Assert.NotNull(branch, "The normal freshly generated Gleaners fieldwork should contain its optional branch.");
                manager.SetActiveZone(zone);
                SettlementRuntime.ActiveZone = zone;
                var actor = content.Factory.CreateEntity("Player");
                Assert.True(zone.AddEntity(actor, 43, 9));
                foreach (var cell in new[] { zone.GetCell(43, 8), zone.GetCell(43, 9) })
                {
                    cell.IsVisible = true;
                    cell.Explored = true;
                }
                HarvestablePart.Factory = content.Factory;
                use(manager, zone, actor, branch, new TurnManager());
            }
            finally
            {
                HarvestablePart.Factory = previousFactory;
                SettlementRuntime.ActiveZone = previousActiveZone;
                typeof(TurnManager).GetField("<Active>k__BackingField", All).SetValue(null, previousClock);
            }
        }

        static int BranchWeatherTick(Zone zone, int season, bool raining)
            => Enumerable.Range(0, RegionalWeather.CycleWindows).Select(window => window * RegionalWeather.WindowTicks)
                .First(tick =>
                {
                    var weather = RegionalWeather.Current(zone, tick, RegionalWeather.PolicyVersion);
                    return weather.Valid && weather.Season == season && weather.Raining == raining;
                });

        static InventoryAction[] OpenBranchHarvestRows(Zone zone, Entity actor)
        {
            var site = zone.GetCell(43, 8);
            var target = WorldInteractionSystem.ResolveTarget(site, actor);
            return WorldInteractionSystem.GatherCellActions(target, site, actor)
                .Where(row => !row.IsDisabled && row.Command == "Harvest").ToArray();
        }

        static string[] BranchReader(Entity branch, Zone zone, Entity actor)
        {
            var lines = new List<string>();
            StateReader.Collect(branch, true, zone, zone.GetEntityCell(branch), actor, lines);
            return lines.ToArray();
        }

        bool BuildGlade(Zone zone, bool fieldwork, int seed = 64)
        {
            var constructor = typeof(ReferenceGladeBuilder).GetConstructor(new[] { typeof(int), typeof(bool) });
            Assert.NotNull(constructor, "The old constructor must remain legacy; fresh fieldwork requires explicit admission.");
            return ((IZoneBuilder)constructor.Invoke(new object[] { seed, fieldwork })).BuildZone(zone, content.Factory, new Random(1));
        }

        [TestCase(64)]
        [TestCase(1729)]
        [TestCase(729490642)]
        public void NewPlanChangesOnlyTheWicketBedAndWorkerBeforeOwnersExist(int seed)
        {
            var legacy = new Zone(ReferenceGladePlan.ZoneID);
            var fresh = new Zone(ReferenceGladePlan.ZoneID);
            Assert.True(BuildGlade(legacy, false, seed));
            Assert.True(BuildGlade(fresh, true, seed));
            var original = legacy.GetAllEntities().Single(e => e.BlueprintName == "Villager");
            var worker = fresh.GetAllEntities().Single(e => e.BlueprintName == "Villager");
            Assert.AreEqual((38, 21), legacy.GetEntityPosition(original));
            Assert.AreEqual((37, 17), fresh.GetEntityPosition(worker));
            Assert.False(original.GetPart<BrainPart>().Passive);
            Assert.True(worker.GetPart<BrainPart>().Passive);
            for (int y = 0; y < Zone.Height; y++)
                for (int x = 0; x < Zone.Width; x++)
                {
                    if ((x == 46 && y == 4) || (x == 46 && y == 6)) continue;
                    CollectionAssert.AreEqual(legacy.GetCell(x, y).Objects.Where(e => e != original).Select(e => e.BlueprintName).ToArray(),
                        fresh.GetCell(x, y).Objects.Where(e => e != worker).Select(e => e.BlueprintName).ToArray(), "Unrelated owner specification changed at " + x + "," + y);
                }
            Assert.AreEqual(legacy.TileState.ToSaveString(), fresh.TileState.ToSaveString());
            CollectionAssert.AreEquivalent(legacy.GenReservedCells, fresh.GenReservedCells);
        }

        [TestCase("GleanersBuckledWicket")]
        [TestCase("DrawgourdCrop")]
        public void MissingNewContentRefusesFreshPacketButLeavesLegacyBuilderUsable(string blueprint)
        {
            content.Factory.Blueprints.Remove(blueprint);
            var fresh = new Zone(ReferenceGladePlan.ZoneID);
            Assert.False(BuildGlade(fresh, true));
            Assert.Zero(fresh.EntityCount);
            Assert.Zero(fresh.GenReservedCells.Count);
            Assert.True(BuildGlade(new Zone(ReferenceGladePlan.ZoneID), false));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ControlledPassageVariantConsumesOnlyItsExactOriginalHedge(bool buckled)
        {
            var zone = new Zone("Overworld.13.11.0");
            var terrain = new SpreadCompositionBuilder(64) { FormationOverride = Formation.Hedgerow, Topology = SpreadExplorationTopology.BrokenEnclosures };
            typeof(SpreadCompositionBuilder).GetField("CapturePassageSources", All).SetValue(terrain, true);
            Assert.True(terrain.BuildZone(zone, content.Factory, new Random(64)));
            var before = zone.GetReadOnlyEntities().ToArray();
            var positions = before.ToDictionary(e => e, zone.GetEntityPosition);
            var method = typeof(SpreadExplorationPassage).GetMethod("TryPlace", All, null,
                new[] { typeof(Zone), typeof(EntityFactory), typeof(SpreadCompositionBuilder), typeof(Entity), typeof(Func<bool>), typeof(bool), typeof(Entity).MakeByRefType(), typeof(Func<bool>).MakeByRefType() }, null);
            Assert.NotNull(method, "The repair variant must share the exact-source passage composer.");
            Entity source = null, gate = null;
            foreach (var hedge in before.Where(e => e.BlueprintName == "Hedge").OrderBy(e => positions[e].y).ThenBy(e => positions[e].x))
            {
                object[] args = { zone, content.Factory, terrain, hedge, new Func<bool>(() => true), buckled, null, null };
                if (!(bool)method.Invoke(null, args)) continue;
                source = hedge; gate = (Entity)args[6];
                Assert.True(((Func<bool>)args[7])());
                break;
            }
            Assert.NotNull(gate, "The same controlled hedgerow used by prior passage tests supplies a useful source.");
            Assert.AreEqual(buckled ? "GleanersBuckledWicket" : "SpreadFieldGate", gate.BlueprintName);
            Assert.AreEqual(buckled, gate.HasPart<RepairablePart>());
            Assert.AreEqual(before.Length, zone.EntityCount);
            Assert.Null(zone.GetEntityCell(source));
            Assert.AreEqual(positions[source], zone.GetEntityPosition(gate));
            foreach (var owner in before.Where(e => e != source))
            {
                Assert.AreSame(zone.GetCell(positions[owner].x, positions[owner].y), zone.GetEntityCell(owner));
                Assert.AreEqual(positions[owner], zone.GetEntityPosition(owner));
            }
        }

        [TestCase(64)]
        [TestCase(1729)]
        public void NewCellarPalletLeavesActualReturnAndBothSourceApproachesReachable(int seed)
        {
            var manager = OverworldZoneManager.CreateDetached(content.Factory, seed, true);
            manager.GetZone(ReferenceGladePlan.ZoneID);
            var zone = manager.GetZone(GleanersCellarBuilder.ZoneID);
            var pallet = zone.GetReadOnlyEntities().SingleOrDefault(e => e.BlueprintName == "GleanersTimberPallet");
            Assert.NotNull(pallet);
            var from = zone.GetEntityPosition(pallet);
            Assert.AreEqual((65, seed == 64 ? 8 : 16), from);
            var path = FindPath.Search(zone, 40, 12, from.x + 1, from.y);
            Assert.True(path.Usable, "Recover overflow after dismantling without occupying the original pallet.");
            var actor = content.Factory.CreateEntity("Player");
            actor.GetStat("Strength").BaseValue = 12;
            Assert.True(zone.AddEntity(actor, from.x + 1, from.y));
            Assert.AreEqual(DragVerdict.Ok, DragSystem.TryGrab(actor, pallet, zone));
            Assert.True(MovementSystem.TryMove(actor, zone, 0, -1));
            DragSystem.Release(actor);
            Assert.AreEqual((from.x + 1, from.y), zone.GetEntityPosition(pallet));
            Assert.False(zone.GetCell(from.x, from.y).BlocksMovement());
            Assert.True(FindPath.Search(zone, 40, 12, from.x, from.y).Usable);
        }

        [Test]
        public void OpenedWicketAndPreparedGardenSurviveRealSaveGraphReplacement()
        {
            var manager = OverworldZoneManager.CreateDetached(content.Factory, 64, true);
            var zone = manager.GetZone(ReferenceGladePlan.ZoneID);
            var gate = zone.GetReadOnlyEntities().SingleOrDefault(e => e.BlueprintName == "GleanersBuckledWicket");
            Assert.NotNull(gate);
            var actor = content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(actor, 46, 7));
            for (int i = 0; i < 2; i++) Assert.True(actor.GetPart<InventoryPart>().AddObject(content.Factory.CreateEntity("SalvagedTimber")));
            Assert.True(gate.GetPart<RepairablePart>().TryRepair(actor, zone));
            Assert.True(gate.GetPart<DoorPart>().TrySetOpen(actor, zone, true));
            manager.SetActiveZone(zone);
            var session = GameSessionState.Capture("fieldwork", "controlled-native-commands", manager, null, actor);
            GameSessionState saved;
            using (var bytes = new MemoryStream())
            {
                session.Save(new SaveWriter(bytes)); bytes.Position = 0;
                saved = GameSessionState.Load(new SaveReader(bytes, content.Factory));
            }
            var returned = saved.ZoneManager.ActiveZone;
            Assert.AreNotSame(zone, returned);
            var restored = returned.GetReadOnlyEntities().Single(e => e.ID == gate.ID);
            Assert.AreNotSame(gate, restored);
            Assert.True(restored.GetPart<RepairablePart>().Repaired);
            Assert.True(restored.GetPart<DoorPart>().IsOpen);
            Assert.True(CultivatedSoilPart.IsCultivated(returned, returned.GetCell(46, 4)));
            Assert.AreEqual(2, FindPath.Search(returned, 46, 7, 46, 5).Steps.Count);
        }
    }
}
