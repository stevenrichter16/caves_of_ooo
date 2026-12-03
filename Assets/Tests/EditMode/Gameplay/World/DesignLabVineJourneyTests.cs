using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    // Command-level comparison. The initial position is assisted, and a controlled
    // clock interval downstairs stands in for time adventuring. No NPC turns or
    // retrospective rain are simulated. Each arm loads the identical starting bytes.
    public sealed class DesignLabVineJourneyTests : FiftyWorldFixture
    {
        private const string Pick = "PickRipeProduce";
        private const string Shell = "DrawgourdShell";
        private const string SeedName = "DrawgourdSeed";
        private OverworldZoneManager manager;
        private int steps;

        [Test]
        public void SameVineSameBasinAndCellarTrip_RootedWateredOrDryVersusReplanted()
        {
            byte[] start = StartAtGeneratedGarden();
            foreach (string arm in new[] { "keep-water", "replant-water", "keep-dry" })
            {
                Load(start);
                steps = 0;
                var plant = Garden();
                string rootId = plant.ID;
                var bed = Zone.GetEntityCell(plant);
                Walk(bed.X, bed.Y);
                bool keep = arm != "replant-water";
                Select(plant, keep ? Pick : "GatherCrop");
                if (keep) TakeDroppedShell(bed);
                else
                {
                    var seed = Pack.Objects.Single(e => e.BlueprintName == SeedName);
                    Select(seed, "PlantSeed");
                    plant = Garden();
                    Assert.AreNotEqual(rootId, plant.ID);
                }
                string workingId = plant.ID;
                var shell = Pack.Objects.Single(e => e.BlueprintName == Shell);
                string shellId = shell.ID;
                FillAtBasin(shell);

                Walk(bed.X, bed.Y);
                bool waterEarly = arm != "keep-dry";
                if (waterEarly) Select(plant, "WaterCrop|" + Id(shell));
                Assert.AreEqual(waterEarly ? 2 : 3, Units(shell));
                int interval = plant.GetPart<CropPart>().TicksPerStage * CropTime.WorldTicksPerUnit;
                int departed = Clock.TickCount;
                GoDown();
                var downstairs = Zone.ZoneID;
                Clock.AdvanceClock(interval / 2);
                var oldPlayer = Actor;
                Load(Save());
                Assert.AreNotSame(oldPlayer, Actor);
                Assert.AreEqual(downstairs, Zone.ZoneID);
                Assert.AreEqual(departed + interval / 2, Clock.TickCount);
                Clock.AdvanceClock(interval - interval / 2);
                Stairs(false);
                Assert.AreEqual(ReferenceGladePlan.ZoneID, Zone.ZoneID);
                Assert.AreEqual(departed + interval, Clock.TickCount);

                Walk(bed.X, bed.Y);
                var returned = Garden();
                var growth = returned.GetPart<CropPart>();
                Assert.AreEqual(workingId, returned.ID);
                Assert.AreNotSame(plant, returned);
                CropTime.ReconcileZone(Zone, Clock.TickCount);
                var storedShell = Pack.Objects.Single(e => e.ID == shellId);
                Assert.AreEqual(waterEarly ? 2 : 3, Units(storedShell));
                Assert.AreEqual(keep && waterEarly ? 2 : 1, growth.GrowthStage);
                Assert.Zero(growth.TicksInStage);
                bool canPick = Actions(returned).Any(a => a.Command == Pick);
                Assert.AreEqual(keep && waterEarly, canPick);
                TestContext.WriteLine($"arm={arm}, cellar={downstairs}, clock={departed}->{Clock.TickCount}, steps={steps}, " +
                    $"sameRoot={rootId == returned.ID}, returnStage={growth.GrowthStage}, returnPick={canPick}, remainingWater={Units(storedShell)}");
                if (canPick)
                {
                    Select(returned, Pick);
                    TakeDroppedShell(Zone.GetEntityCell(returned));
                    Assert.AreEqual(2, Pack.Objects.Count(e => e.BlueprintName == Shell));
                    Assert.False(Pack.Objects.Any(e => e.BlueprintName == SeedName));
                }
                if (!waterEarly)
                {
                    Select(returned, "WaterCrop|" + Id(storedShell));
                    Clock.AdvanceClock(interval);
                    CropTime.ReconcileZone(Zone, Clock.TickCount);
                    Assert.AreEqual(2, growth.GrowthStage, "An unwet trip can be recovered with the saved water and another wet interval.");
                    Select(returned, Pick);
                    TakeDroppedShell(Zone.GetEntityCell(returned));
                    Assert.AreEqual(2, Units(storedShell));
                }
            }
        }

        [Test]
        public void UprootingMovesNextHarvestToAnotherPreparedField_KeepingRootsLeavesNoPortableSeed()
        {
            byte[] start = StartAtGeneratedGarden();
            foreach (bool uproot in new[] { false, true })
            {
                Load(start);
                steps = 0;
                var source = Garden();
                var sourceCell = Zone.GetEntityCell(source);
                Walk(sourceCell.X, sourceCell.Y);
                Select(source, uproot ? "GatherCrop" : Pick);
                if (!uproot) TakeDroppedShell(sourceCell);
                var shell = Pack.Objects.Single(e => e.BlueprintName == Shell);
                FillAtBasin(shell);
                var field = Zone.GetCell(44, 10).Objects.Single(e => e.BlueprintName == "RipeCropRow");
                Walk(44, 10);
                Select(field, "Harvest");
                Select(field, "PrepareFieldBed");
                var seed = Pack.Objects.SingleOrDefault(e => e.BlueprintName == SeedName);
                Assert.AreEqual(uproot, seed != null);
                if (uproot)
                {
                    Select(seed, "PlantSeed");
                    var relocated = Zone.GetCell(44, 10).Objects.Single(e => e.BlueprintName == "DrawgourdCrop");
                    Assert.AreNotEqual(source.ID, relocated.ID);
                    Select(relocated, "WaterCrop|" + Id(shell));
                    Assert.IsFalse(sourceCell.HasObjectWithPart<CropPart>());
                }

                GoDown();
                Load(Save());
                Stairs(false);
                var oldBed = Zone.GetCell(sourceCell.X, sourceCell.Y);
                Assert.AreEqual(!uproot, oldBed.Objects.Any(e => e.ID == source.ID && e.HasPart<CropPart>()));
                var newBed = Zone.GetCell(44, 10);
                Assert.IsTrue(CultivatedSoilPart.IsCultivated(Zone, newBed));
                Assert.AreEqual(uproot, newBed.HasObjectWithPart<CropPart>());
                TestContext.WriteLine($"arm={(uproot ? "relocate" : "keep")}, steps={steps}, establishedAtOriginal={!uproot}, plantedInCutGrainBed={uproot}");
            }
        }

        [Test]
        public void ClaspbeanFullHarvestTreatsTwoBleedingTravellersNow_PickingTreatsOneAndKeepsTheRoot()
        {
            Load(StartAtGeneratedGarden());
            // The seed, party membership and two injuries are controlled setup.
            // Prepare a real grain field, water the planted seed from the basin,
            // and let the authored crop grow. Neither arm starts with any pulp.
            var beanSeed = Carry("ClaspbeanSeed");
            Walk(44, 10);
            var field = Zone.GetCell(44, 10).Objects.Single(e => e.BlueprintName == "RipeCropRow");
            Select(field, "Harvest");
            Select(field, "PrepareFieldBed");
            Select(beanSeed, "PlantSeed");
            var plant = Zone.GetCell(44, 10).Objects.Single(e => e.BlueprintName == "ClaspbeanCrop");
            var crop = plant.GetPart<CropPart>();
            Walk(37, 10);
            var skin = Zone.GetCell(37, 10).Objects.Single(e => e.BlueprintName == "Waterskin");
            Assert.True(InventorySystem.Pickup(Actor, skin, Zone));
            Walk(36, 9);
            Select(skin, "FillWaterskin");
            Walk(44, 10);
            Select(plant, "WaterCrop|" + Id(skin));
            Clock.AdvanceClock(2 * crop.TicksPerStage * CropTime.WorldTicksPerUnit);
            CropTime.ReconcileZone(Zone, Clock.TickCount);
            Assert.AreEqual(2, crop.GrowthStage);
            var companion = Place("MarlbackScrabbler", 45, 10);
            Assert.True(companion.GetPart<BrainPart>().SetPartyLeader(Actor));
            Assert.True(Actor.ApplyEffect(new BleedingEffect()));
            Assert.True(companion.ApplyEffect(new BleedingEffect()));
            byte[] start = Save();

            foreach (bool uproot in new[] { false, true })
            {
                Load(start);
                FieldOfView.Compute(Zone, 44, 10, 8);
                var bed = Zone.GetCell(44, 10);
                var rooted = bed.Objects.Single(e => e.ID == plant.ID);
                var patient = Zone.GetCell(45, 10).Objects.Single(e => e.ID == companion.ID);
                Assert.True(Actor.HasEffect<BleedingEffect>());
                Assert.True(patient.HasEffect<BleedingEffect>());
                Assert.AreEqual(0, Count("ClaspbeanPulp"));
                Select(rooted, uproot ? "GatherCrop" : Pick);
                if (!uproot)
                    Assert.True(InventorySystem.Pickup(Actor, bed.Objects.Single(e => e.BlueprintName == "ClaspbeanPulp"), Zone));
                int doses = Pack.Objects.Where(e => e.BlueprintName == "ClaspbeanPulp")
                    .Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1);
                Assert.AreEqual(uproot ? 2 : 1, doses);

                Entity NextDose() => Pack.Objects.FirstOrDefault(e => e.BlueprintName == "ClaspbeanPulp");
                var first = NextDose();
                Select(first, "ApplyTonic");
                Assert.False(Actor.HasEffect<BleedingEffect>());
                var second = NextDose();
                if (uproot)
                {
                    Assert.NotNull(second);
                    string care = Choice(second, "TreatCompanion|", a => a.Command.Split('|')[4] == Id(patient));
                    Select(second, care);
                    Assert.True(Pack.Objects.Any(e => e.BlueprintName == "ClaspbeanSeed"));
                }
                else
                {
                    Assert.Null(second);
                    Assert.AreEqual(1, rooted.GetPart<CropPart>().GrowthStage);
                    Assert.False(Pack.Objects.Any(e => e.BlueprintName == "ClaspbeanSeed"));
                }
                Assert.AreEqual(!uproot, patient.HasEffect<BleedingEffect>());
                Assert.AreEqual(!uproot, bed.Objects.Contains(rooted));
                Assert.AreEqual(0, Count("ClaspbeanPulp"));
                TestContext.WriteLine($"claspbean arm={(uproot ? "whole" : "pick")}, harvestedDoses={doses}, " +
                    $"actorBleeding={Actor.HasEffect<BleedingEffect>()}, companionBleeding={patient.HasEffect<BleedingEffect>()}, " +
                    $"rootPresent={bed.Objects.Contains(rooted)}");
            }
        }

        private byte[] StartAtGeneratedGarden()
        {
            manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = manager.GetZone(ReferenceGladePlan.ZoneID);
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            Assert.True(Zone.AddEntity(Actor, ReferenceGladePlan.StartX, ReferenceGladePlan.StartY));
            Clock.AddEntity(Actor);
            Assert.AreEqual(2, Garden().GetPart<CropPart>().GrowthStage);
            Assert.AreEqual(0, Garden().GetPart<CropPart>().MoistureTicks);
            Assert.False(Pack.Objects.Any(e => e.BlueprintName == Shell || e.BlueprintName == SeedName));
            return Save();
        }

        private Entity Garden() => Zone.GetCell(46, 4).Objects.Single(e => e.BlueprintName == "DrawgourdCrop");

        private void TakeDroppedShell(Cell bed)
        {
            var shell = bed.Objects.Single(e => e.BlueprintName == Shell);
            Assert.True(InventorySystem.Pickup(Actor, shell, Zone));
        }

        private void Select(Entity target, string command)
        {
            var row = Actions(target).SingleOrDefault(a => a.Command == command);
            Assert.NotNull(row, $"{target.BlueprintName} at {Zone.GetEntityPosition(Actor)} should offer {command}.");
            Assert.True(Act(row.Via ?? target, row.Command), command);
        }

        private void FillAtBasin(Entity shell)
        {
            var basin = Zone.GetCell(36, 9).Objects.Single(e => e.BlueprintName == "SpreadDrawPoint");
            int before = basin.GetPart<LiquidPoolPart>().Volume;
            Walk(36, 9);
            Assert.Zero(Units(shell));
            Select(shell, "FillWaterskin");
            Assert.AreEqual(3, Units(shell));
            Assert.AreEqual(before - 3, basin.GetPart<LiquidPoolPart>().Volume);
        }

        private void Walk(int x, int y)
        {
            var from = Zone.GetEntityPosition(Actor);
            var path = FindPath.Search(Zone, from.x, from.y, x, y);
            Assert.True(path.Usable, $"Path from {from} to ({x},{y}).");
            foreach (var step in path.Steps)
            {
                Assert.True(MovementSystem.TryMove(Actor, Zone, step.dx, step.dy),
                    $"Walk from {Zone.GetEntityPosition(Actor)} by {step}.");
                steps++;
            }
            Assert.AreEqual((x, y), Zone.GetEntityPosition(Actor));
            FieldOfView.Compute(Zone, x, y, 8);
        }

        private void GoDown()
        {
            Walk(GleanersDistrict.EntranceX, GleanersDistrict.EntranceY);
            Stairs(true);
            Assert.AreEqual(GleanersCellarBuilder.ZoneID, Zone.ZoneID);
        }

        private void Stairs(bool down)
        {
            var at = Zone.GetEntityPosition(Actor);
            var departure = Zone.GetCell(at.x, at.y);
            Assert.True(down ? departure.HasObjectWithPart<StairsDownPart>() : departure.HasObjectWithPart<StairsUpPart>());
            var result = ZoneTransitionSystem.TransitionPlayerVertical(Actor, Zone, down, at.x, at.y, manager);
            Assert.True(result.Success, result.ErrorReason);
            Zone = result.NewZone;
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
        }

        private byte[] Save()
        {
            using var bytes = new MemoryStream();
            var session = GameSessionState.Capture("vine-journey", "controlled-command-route", manager, Clock, Actor);
            session.Save(new SaveWriter(bytes));
            return bytes.ToArray();
        }

        private void Load(byte[] bytes)
        {
            using var stream = new MemoryStream(bytes);
            var loaded = GameSessionState.Load(new SaveReader(stream, Factory));
            manager = loaded.ZoneManager;
            Zone = manager.ActiveZone;
            SettlementRuntime.ActiveZone = Zone;
            Actor = loaded.Player;
            Clock = loaded.TurnManager;
        }
    }
}
