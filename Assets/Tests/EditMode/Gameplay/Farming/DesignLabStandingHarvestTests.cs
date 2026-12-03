using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabStandingHarvestTests : CultivatedCropTestBase
    {
        private const string Pick = "PickRipeProduce";
        private static readonly FieldInfo ActiveClock = typeof(TurnManager).GetField(
            "<Active>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static);
        private TurnManager priorClock, clock;

        [SetUp]
        public void PrepareBedAndClock()
        {
            priorClock = TurnManager.Active;
            clock = new TurnManager();
            Cultivate();
        }

        [TearDown]
        public void RestoreClock() => ActiveClock.SetValue(null, priorClock);

        private Entity PlantRipe(string species, int waterLeft = 0)
        {
            var seed = Factory.CreateEntity(species + "Seed");
            Assert.True(Actor.GetPart<InventoryPart>().AddObject(seed));
            Assert.True(Plant(seed).Success, "Plant the actual authored seed.");
            var owner = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == species + "Crop");
            var crop = owner.GetPart<CropPart>();
            int growingUnits = 2 * crop.TicksPerStage;
            crop.Water(growingUnits + waterLeft);
            Advance(owner, growingUnits * CropTime.WorldTicksPerUnit);
            Assert.AreEqual(2, crop.GrowthStage);
            Assert.AreEqual(waterLeft, crop.MoistureTicks);
            return owner;
        }

        private void Advance(Entity owner, int ticks)
        {
            clock.AdvanceClock(ticks);
            Assert.True(CropTime.Reconcile(owner.GetPart<CropPart>(), Zone, clock.TickCount));
        }

        private bool Offered(Entity owner, string command) =>
            WorldInteractionSystem.GatherActions(owner, Actor).Any(action => action.Command == command);

        private bool Execute(Entity owner, string command) => InventorySystem.ExecuteCommand(
            new PerformInventoryActionCommand(owner, command), Actor, Zone).Success;

        [TestCase("Claspbean")]
        [TestCase("Pitchpod")]
        [TestCase("Drawgourd")]
        public void PickingProducesOneOrdinaryUnitAndLeavesTheSameLivingPlant(string species)
        {
            var owner = PlantRipe(species, 7);
            var crop = owner.GetPart<CropPart>();
            var cell = Zone.GetEntityCell(owner);
            Assert.True(Offered(owner, Pick), "The ripe crop should offer the player a standing harvest.");
            Assert.True(Offered(owner, "HarvestCultivatedCrop"));
            clock.AdvanceClock(20);
            Assert.True(Execute(owner, Pick));
            Assert.AreSame(cell, Zone.GetEntityCell(owner));
            Assert.AreEqual(1, crop.GrowthStage);
            Assert.Zero(crop.TicksInStage);
            Assert.AreEqual(5, crop.MoistureTicks, "The elapsed ripe interval still dried the soil.");
            Assert.AreEqual(clock.TickCount, crop.LastGrowthWorldTick);
            Assert.AreEqual(crop.GlyphForStage(1).ToString(), owner.GetPart<RenderPart>().RenderString);
            var product = cell.Objects.Single(e => e.BlueprintName == crop.YieldBlueprint);
            Assert.True(product.GetPart<PhysicsPart>().Takeable);
            Assert.Zero(Count(crop.SeedYieldBlueprint));
            Assert.False(Offered(owner, Pick));
            Assert.False(Execute(owner, Pick));
            Assert.AreEqual(1, Count(crop.YieldBlueprint));
        }

        [Test]
        public void DryRootWaitsThroughAbsenceAndLoadThenRipensAfterOneWetStage()
        {
            var original = PlantRipe("Pitchpod");
            Assert.True(Execute(original, Pick), "A ripe crop can be picked when the ground is dry.");
            Advance(original, 1000);
            var loaded = PartRoundTripHelper.RoundTripEntityViaTokenGraph(original);
            Assert.AreEqual(original.ID, loaded.ID);
            Assert.True(Zone.RemoveEntity(original));
            Assert.True(Zone.AddEntity(loaded, 5, 5));
            var crop = loaded.GetPart<CropPart>();
            Assert.AreEqual(1, crop.GrowthStage);
            Assert.Zero(crop.TicksInStage);
            Assert.Zero(crop.MoistureTicks);
            Assert.False(Offered(loaded, Pick));
            crop.Water(crop.TicksPerStage);
            Advance(loaded, CropTime.WorldTicksPerUnit * crop.TicksPerStage - 1);
            Assert.False(Offered(loaded, Pick));
            Advance(loaded, 1);
            Assert.True(Offered(loaded, Pick));
            Assert.AreEqual(1, Count(crop.YieldBlueprint), "No automatic yield should appear during the trip.");
            Assert.True(Harvest(loaded).Success);
            Assert.AreEqual(1 + crop.YieldCount, Count(crop.YieldBlueprint));
            Assert.AreEqual(crop.SeedYieldCount, Count(crop.SeedYieldBlueprint));
            Assert.IsNull(Zone.GetEntityCell(loaded));
        }

        [TestCase("Wickrush")]
        [TestCase("Marlroot")]
        public void OtherMatureSpeciesStillOfferOnlyTheirOrdinaryHarvest(string species)
        {
            var owner = PlantRipe(species);
            var crop = owner.GetPart<CropPart>();
            Assert.False(Offered(owner, Pick));
            Assert.False(Execute(owner, Pick));
            Assert.True(Offered(owner, "HarvestCultivatedCrop"));
            Assert.True(Harvest(owner).Success);
            Assert.AreEqual(crop.YieldCount, Count(crop.YieldBlueprint));
            Assert.AreEqual(crop.SeedYieldCount, Count(crop.SeedYieldBlueprint));
        }

        [Test]
        public void UprootingImmediatelyYieldsTheWholeCropAndASeedWithoutASecondPick()
        {
            var owner = PlantRipe("Claspbean");
            var crop = owner.GetPart<CropPart>();
            Assert.True(Harvest(owner).Success);
            Assert.False(Execute(owner, Pick));
            Assert.AreEqual(2, Count(crop.YieldBlueprint));
            Assert.AreEqual(1, Count(crop.SeedYieldBlueprint));
        }

        [Test]
        public void WalkingAwayAfterInspectingTheChoicePreventsRemotePicking()
        {
            var owner = PlantRipe("Drawgourd");
            Assert.True(Offered(owner, Pick));
            Assert.True(Zone.AddEntity(Actor, 10, 10));
            Assert.False(Execute(owner, Pick));
            Assert.AreEqual(2, owner.GetPart<CropPart>().GrowthStage);
            Assert.Zero(Count("DrawgourdShell"));
        }

        [Test]
        public void OutputCreationMayChangeTheRootWithoutSpendingItOrPublishingAUnit()
        {
            var owner = PlantRipe("Pitchpod", 3);
            var crop = owner.GetPart<CropPart>();
            bool changed = false;
            Factory.Blueprints[crop.YieldBlueprint].Parts["CultivatedCropCreationProbe"] =
                new Dictionary<string, string>();
            CultivatedCropCreationProbe.Created = product =>
            {
                changed = true;
                crop.MoistureTicks = 8;
            };
            Assert.False(Execute(owner, Pick));
            Assert.True(changed, "The production output initializer was reached.");
            Assert.AreEqual(8, crop.MoistureTicks, "Keep the independent change.");
            Assert.AreEqual(2, crop.GrowthStage);
            Assert.Zero(Count(crop.YieldBlueprint));
        }

        [Test]
        public void RefusedFinalActionRestoresRipeLookMoistureAndExactRootAndRemovesTheOutput()
        {
            var owner = PlantRipe("Drawgourd", 4);
            var crop = owner.GetPart<CropPart>();
            var render = owner.GetPart<RenderPart>();
            var cell = Zone.GetEntityCell(owner);
            string ripeGlyph = render.RenderString, ripeColor = render.ColorString;
            var probe = new RejectAfterStandingHarvest { Crop = crop };
            Actor.AddPart(probe);
            Assert.False(Execute(owner, Pick));
            Assert.True(probe.SawPendingSprout, "Fault injection must be after the standing harvest changed the plant.");
            Assert.AreSame(cell, Zone.GetEntityCell(owner));
            Assert.AreEqual(2, crop.GrowthStage);
            Assert.Zero(crop.TicksInStage);
            Assert.AreEqual(4, crop.MoistureTicks);
            Assert.AreEqual(ripeGlyph, render.RenderString);
            Assert.AreEqual(ripeColor, render.ColorString);
            Assert.Zero(Count(crop.YieldBlueprint));
            Assert.Zero(Count(crop.SeedYieldBlueprint));

            // Removing the fault allows the exact restored root to be picked.
            Actor.RemovePart(probe);
            Assert.True(Execute(owner, Pick));
            Assert.AreEqual(1, Count(crop.YieldBlueprint));
        }

        [Test]
        public void PartialRipeIntervalCannotAdvanceRegrowthOrIncreaseRemainingWater()
        {
            var owner = PlantRipe("Claspbean", 3);
            var crop = owner.GetPart<CropPart>();
            clock.AdvanceClock(9);
            Assert.True(Execute(owner, Pick));
            Assert.AreEqual(2, crop.MoistureTicks, "A started ripe moisture unit cannot be reused for a fresh stage.");
            Assert.Zero(crop.GrowthWetTickRemainder);
            Advance(owner, 1);
            Assert.Zero(crop.TicksInStage, "Nine ripe ticks cannot ripen the next crop early.");
            Advance(owner, 9);
            Assert.AreEqual(1, crop.TicksInStage);
            Assert.AreEqual(1, crop.MoistureTicks);
        }

        [Test]
        public void RefusedPickPreservesAnIndependentWateringDuringFinalNotification()
        {
            var owner = PlantRipe("Claspbean");
            var crop = owner.GetPart<CropPart>();
            var probe = new RejectAfterWatering { Crop = crop };
            Actor.AddPart(probe);
            Assert.False(Execute(owner, Pick));
            Assert.True(probe.Watered, "Watering happened while the pending root was a sprout.");
            Assert.AreEqual(2, crop.GrowthStage, "The refused harvest restores its ripe plant.");
            Assert.AreEqual(13, crop.MoistureTicks, "The independent watering still belongs to the same plant.");
            Assert.AreEqual(CropPart.WET_SOIL_BG, owner.GetPart<RenderPart>().BackgroundColor);
            Assert.Zero(Count(crop.YieldBlueprint));
        }

        private sealed class RejectAfterWatering : Part
        {
            internal CropPart Crop;
            internal bool Watered;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction")
                {
                    Crop.Water(13);
                    Watered = Crop.MoistureTicks == 13 && Crop.GrowthStage == 1;
                    throw new System.InvalidOperationException("Reject the pick after watering the root.");
                }
                return true;
            }
        }

        private sealed class RejectAfterStandingHarvest : Part
        {
            internal CropPart Crop;
            public bool SawPendingSprout;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction")
                {
                    SawPendingSprout = Crop.GrowthStage == 1;
                    throw new System.InvalidOperationException("Reject the pending standing harvest.");
                }
                return true;
            }
        }
    }

    public sealed class DesignLabStandingHarvestReserveTests : ConnectedReserveTestBase
    {
        [TestCase(false)]
        [TestCase(true)]
        public void PickingOneResinHonorsPermissionAndTheExactClaimedBed(bool permitted)
        {
            if (permitted) Assert.True(Act("pay"));
            var owner = Factory.CreateEntity("PitchpodCrop");
            owner.GetPart<CropPart>().GrowthStage = 2;
            var cell = Reserve.GetEntityCell(SoilA);
            cell.IsVisible = true;
            cell.Explored = true;
            Assert.True(Reserve.AddEntity(owner, cell.X, cell.Y));
            const string command = "PickRipeProduce";
            var row = WorldInteractionSystem.GatherActions(owner, Player).SingleOrDefault(a => a.Command == command);
            Assert.NotNull(row, "A claimed crop still presents the choice.");
            Assert.AreEqual(!permitted, row.Display.Contains("reserve"), "Warn about the actual local claim before picking.");
            Assert.True(InventorySystem.ExecuteCommand(
                new PerformInventoryActionCommand(owner, command), Player, Reserve).Success);
            var product = cell.Objects.Single(e => e.BlueprintName == "PitchpodResin");
            var marker = product.GetPart<ReserveYieldPart>();
            if (permitted) Assert.IsNull(marker);
            else
            {
                Assert.NotNull(marker);
                Assert.AreSame(Keeper, marker.Keeper);
                Assert.AreSame(SoilA, marker.Soil);
                Assert.AreSame(Player, marker.AlreadyWitnessedPlayer);
            }
            Assert.AreEqual(permitted ? "Granted" : "Suspended", State());
            Assert.AreSame(cell, Reserve.GetEntityCell(owner));
            Assert.AreEqual(1, owner.GetPart<CropPart>().GrowthStage);
        }
    }
}
