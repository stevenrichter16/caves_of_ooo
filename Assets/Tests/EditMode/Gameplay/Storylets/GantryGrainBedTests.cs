using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class GantryGrainBedTests
    {
        HotbarSaveFixture scope;
        EntityFactory factory;
        OverworldZoneManager manager;
        Zone town;
        Entity actor, merchant, plant;
        RegionalRequestPart job;
        Cell bed;

        [SetUp]
        public void SetUp()
        {
            scope = new HotbarSaveFixture(false, false);
            CinderholdCompositionTests.LoadLoot();
            factory = GantryCompositionTests.Factory();
            SeedPart.Factory = CropSystem.Factory = factory;
            StoryletPart.Current = new StoryletPart();
            StoryletPart.LocalPlayer = actor = factory.CreateEntity("Player");
            actor.GetPart<InventoryPart>().MaxWeight = -1;
            NarrativeStatePart.Current = new NarrativeStatePart();
        }

        [TearDown]
        public void TearDown()
        {
            scope?.Dispose();
            LootTableRegistry.ResetForTests();
        }

        void Arrive(int seed = 64)
        {
            manager = OverworldZoneManager.CreateDetached(factory, seed);
            town = manager.GetZone(GantryCompositionPlan.ZoneID);
            manager.SetActiveZone(town);
            SettlementRuntime.ActiveZone = town;
            merchant = town.GetReadOnlyEntities().Single(e => e.GetPart<RegionalRequestPart>()?.DefinitionId == "gantry-grain");
            job = merchant.GetPart<RegionalRequestPart>();
            plant = town.GetReadOnlyEntities().Single(e => e.BlueprintName == "EmberwheatCrop");
            bed = town.GetEntityCell(plant);
            ByCounter();
        }

        void ByCounter()
        {
            var at = town.GetEntityCell(merchant);
            var next = CinderholdCompositionTests.Neighbors(at.X, at.Y).Select(p => town.GetCell(p.x, p.y))
                .First(c => c != null && !c.BlocksMovement());
            if (actor.SpatialZone != null) Assert.True(town.RemoveEntity(actor));
            Assert.True(town.AddEntity(actor, next.X, next.Y));
        }

        string Read()
        {
            AnnouncementDocument page = null;
            var command = new PerformInventoryActionCommand(merchant, "RegionalRequest:read") { OnReading = doc => page = doc };
            Assert.True(InventorySystem.ExecuteCommand(command, actor, town).Success);
            return page.ToPlainText();
        }

        [TestCase(64)] [TestCase(1729)] [TestCase(729490642)]
        public void VisibleOfferNamesTheActualOutdoorPlotWithoutPromisingItsCondition(int seed)
        {
            Arrive(seed);
            Assert.True(CultivatedSoilPart.IsCultivated(town, bed));
            Assert.False(bed.IsInterior || bed.BlocksMovement() || town.GenReservedCells.Contains((bed.X, bed.Y)));
            Assert.That(bed.Objects.Single(e => e.HasTag("Terrain")).BlueprintName, Is.EqualTo("Grass"));
            string spot = $"[{bed.X},{bed.Y}]";
            Assert.That(Read(), Does.Contain(spot).And.Contain("roots dry").And.Contain("anywhere"));
            Assert.That(job.TalkTerms(actor, town, out _), Does.Contain(spot));
            Assert.False(job.Accepted);
            Assert.IsEmpty(RegionalSituationNotes.Read(actor));
            Assert.False(manager.CachedZones.ContainsKey(RegionalSituations.Find("gantry-grain").SourceZoneId));
            Assert.True(town.RemoveEntity(plant));
            RegionalSituations.OnZoneGenerated(town, manager);
            Assert.False(town.GetReadOnlyEntities().Any(e => e.BlueprintName == "EmberwheatCrop"));
            Assert.That(Read(), Does.Contain("I sowed").And.Contain(spot));
            merchant.Properties.Remove(RegionalSituations.ExchangeBed); // Older worlds have no planting record.
            Assert.That(Read(), Does.Not.Contain("I sowed"));
        }

        void Grow(int rounds)
        {
            TurnManager.Active.AdvanceClock(rounds * CropTime.WorldTicksPerUnit);
            CropTime.ReconcileZone(town, WorldClock.CurrentTick);
        }

        [TestCase(false)] [TestCase(true)]
        public void LeavingTownPreservesAnEmptyBedOrThePlayersOwnNextCrop(bool replant)
        {
            Arrive();
            Assert.True(town.RemoveEntity(plant));
            Assert.True(town.RemoveEntity(actor));
            Assert.True(town.AddEntity(actor, bed.X, bed.Y));
            Entity replacement = null;
            if (replant)
            {
                var seed = factory.CreateEntity("CandyCarrotSeed");
                Assert.True(actor.GetPart<InventoryPart>().AddObject(seed));
                Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(seed, "PlantSeed"), actor, town).Success);
                replacement = bed.Objects.Single(e => e.HasPart<CropPart>());
                Assert.Zero(replacement.GetIntProperty(CropPart.PublicCrop));
            }
            Assert.True(town.RemoveEntity(actor));
            manager.SetActiveZone(new Zone("Overworld.7.7.0"));
            manager.UnloadZone(town.ZoneID);
            Assert.AreSame(town, manager.GetZone(town.ZoneID));
            Assert.AreSame(replacement, bed.Objects.SingleOrDefault(e => e.HasPart<CropPart>()));
        }

        [TestCase(true)] [TestCase(false)]
        public void AShortSplashGrowsTheGrainButOnlyAWitnessSeesThePauseAndHarvest(bool visible)
        {
            Arrive();
            var crop = plant.GetPart<CropPart>();
            bed.IsVisible = bed.Explored = true;
            Assert.That(crop.DescribeGrowth(town, bed), Does.Contain("vessel").And.Not.Contain("Conjure Rain"));
            var cells = new System.Collections.Generic.List<Cell> { bed };
            Assert.AreEqual(1, CropWateringService.Splash(town, cells, CropWateringService.SplashRounds, true));
            Assert.That(crop.DescribeGrowth(town, bed), Does.Contain("10 of 15"));
            bed.IsVisible = visible;
            MessageLog.Clear();
            Grow(16);
            Assert.AreEqual(5, crop.TicksPerStage - crop.TicksInStage);
            Assert.Zero(crop.MoistureTicks);
            Assert.AreEqual(visible, string.Join(" ", MessageLog.GetMessages()).Contains("5 more moist rounds"));
            CropWateringService.Splash(town, cells, CropWateringService.SplashRounds, true);
            Grow(5);
            Assert.AreEqual(visible, string.Join(" ", MessageLog.GetMessages()).Contains("harvest lies on the ground"));
            Assert.AreEqual(2, bed.Objects.Count(e => e.BlueprintName == "Emberwheat"));
            Assert.False(job.Accepted || job.Completed);
        }

        [Test]
        public void TheDryBedWaitsAndOnlyHandingOverBothSheavesEarnsPayment()
        {
            Arrive();
            Assert.True(job.TryAct(actor, town, "accept"));
            Assert.That(RegionalSituationNotes.Read(actor).Single(), Does.Contain("I sowed"));
            string address = merchant.GetProperty(RegionalSituations.ExchangeBed);
            merchant.Properties.Remove(RegionalSituations.ExchangeBed);
            Assert.That(RegionalSituationNotes.ReadForJournal(actor).Single(), Does.Contain("Public plot · Gantry " + address));
            var skin = TradeSystem.GetTraderStock(merchant).Single(e => e.BlueprintName == "Waterskin");
            var container = skin.GetPart<WaterskinPart>();
            Assert.Zero(container.Charges);
            TradeSystem.SetDrams(actor, 50);
            Assert.True(TradeSystem.BuyFromTrader(actor, merchant, skin, out var reason), reason);
            int drams = TradeSystem.GetDrams(actor);
            Assert.Less(drams, 50);
            RegionalSituations.OnZoneGenerated(town, manager);
            Assert.False(TradeSystem.GetTraderStock(merchant).Any(e => e.BlueprintName == "Waterskin"));
            var well = town.GetReadOnlyEntities().First(e => e.HasPart<WellPart>());
            var waterAt = town.GetEntityCell(well);
            waterAt.IsVisible = waterAt.Explored = true;
            var beside = CinderholdCompositionTests.Neighbors(waterAt.X, waterAt.Y).Select(c => town.GetCell(c.x, c.y))
                .First(c => c != null && !c.BlocksMovement());
            Assert.True(town.RemoveEntity(actor));
            Assert.True(town.AddEntity(actor, beside.X, beside.Y));
            var fill = WorldInteractionSystem.GatherCellActions(well, waterAt, actor)
                .Single(a => a.Command == WaterVesselService.FillSourcePrefix + Uri.EscapeDataString(well.ID));
            Assert.AreSame(skin, fill.Via);
            Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(fill.Via, fill.Command), actor, town).Success);
            int filled = container.Charges;
            Assert.Greater(filled, 0);
            Assert.True(town.RemoveEntity(actor));
            Assert.True(town.AddEntity(actor, bed.X, bed.Y));
            bed.IsVisible = bed.Explored = true;
            var crop = plant.GetPart<CropPart>();
            Grow(0);
            Grow(40);
            Assert.That(crop.DescribeGrowth(town, bed), Does.Contain("15 moist rounds"));
            var water = WorldInteractionSystem.GatherActions(plant, actor)
                .Single(a => a.Command == "WaterCrop|" + Uri.EscapeDataString(skin.ID));
            Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(plant, water.Command), actor, town).Success);
            Assert.AreEqual(filled - 1, container.Charges);
            Grow(14);
            Assert.That(crop.DescribeGrowth(town, bed), Does.Contain("harvest in 1 growing round"));
            Grow(1);
            Assert.IsNull(plant.SpatialZone);
            var sheaves = bed.Objects.Where(e => e.BlueprintName == "Emberwheat").ToArray();
            Assert.AreEqual(2, sheaves.Length);
            foreach (var item in sheaves)
                Assert.True(InventorySystem.ExecuteCommand(new PickupCommand(item), actor, town).Success);
            Assert.False(job.Completed);
            Assert.AreEqual(drams, TradeSystem.GetDrams(actor));
            ByCounter();
            Assert.True(job.TryAct(actor, town, "deliver"));
            Assert.AreEqual(drams + 6, TradeSystem.GetDrams(actor));
            Assert.False(actor.Properties.ContainsKey(RegionalSituationNotes.PlotKey(job.InstanceId)));
            Assert.False(job.TryAct(actor, town, "deliver"));
            Assert.That(RegionalSituationNotes.Read(actor).Single(), Does.Not.Contain("I sowed"));
            Grow(40);
            Assert.False(bed.Objects.Any(e => e.BlueprintName is "EmberwheatCrop" or "Emberwheat"));
        }
    }
}
