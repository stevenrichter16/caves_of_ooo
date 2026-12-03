using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using System.Linq;
using CavesOfOoo.Core;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        private bool _penCompetition;
        private const string PenAddress = "Overworld.12.10.0";
        private static readonly string[] PenChecks = {
            "ordinary_start", "pen_reached_by_keyboard", "gleaner_forecast_read",
            "pen_decision_reloaded", "grain_gathered_on_trip", "returned_to_same_pen",
            "one_public_seed_and_reserve", "earned_seed_planted", "pen_aftermath_reloaded"
        };

        public void InitializePenCompetition(ScenarioContext context)
        {
            _penCompetition = true;
            Initialize(context, connectedBuild: "duelist");
        }

        private Entity PenRole(string role) => DistrictOwner(Zone, "SecondExploration.Role", role);

        private IEnumerator PenCompetitionJourney()
        {
            yield return TravelSurface(PenAddress);
            var row = PenRole("pen-forage");
            var worker = PenRole("pen-seed-gleaner");
            var gate = PenRole("pen-gate");
            var role = worker.GetPart<PenSeedGleanerPart>();
            string rowId = row.ID, workerId = worker.ID, grazerId = PenRole("pen-grazer").ID;
            int due = role.EarliestTick, arrivalTick = WorldClock.CurrentTick;
            bool rainAtEntry = RegionalWeather.Current(Zone, arrivalTick, RegionalWeather.PolicyVersion).Raining;
            var starting = Zone.GetEntityPosition(worker);
            Check("pen_reached_by_keyboard", _mapSteps > 0 && Zone.ZoneID == PenAddress
                && role.Row == row && role.Grazer.ID == grazerId && gate.GetPart<DoorPart>().IsClosed
                && !role.Finished && !row.GetPart<FieldHarvestPart>().Harvested);
            yield return DistrictApproach(worker, 180);
            yield return WorldAction(worker, "Examine");
            yield return ReadPages("pen-01-gleaner-forecast");
            string forecast = NormalizeText(_readerText);
            Check("gleaner_forecast_read", forecast.IndexOf("seed", StringComparison.OrdinalIgnoreCase) >= 0
                && forecast.IndexOf("travellers", StringComparison.OrdinalIgnoreCase) >= 0
                && !role.Finished && gate.GetPart<DoorPart>().IsClosed);
            yield return CloseNormal();
            yield return PenSave();
            int departureTick = WorldClock.CurrentTick;
            yield return Reload(Player);
            row = PenRole("pen-forage");
            role = PenRole("pen-seed-gleaner").GetPart<PenSeedGleanerPart>();
            Check("pen_decision_reloaded", role.ParentEntity.ID == workerId && role.Row.ID == rowId
                && role.Grazer.ID == grazerId && !role.Finished && !row.GetPart<FieldHarvestPart>().Harvested
                && role.EarliestTick == due && WorldClock.CurrentTick == departureTick);

            // Leave the pen closed. Use an established public field at the starting glade
            // for today's provisions, leaving the contested outside row for seed.
            yield return TravelSurface(GleanersDistrict.SurfaceID);
            int grainBefore = Packed("Emberwheat");
            int startingSeeds = Packed("EmberwheatSeed");
            Require(startingSeeds == 2, "Duelist brings two real planting seeds.");
            var gladePlantIds = new List<string>();
            for (int planting = 0; planting < startingSeeds; planting++)
            {
                var provision = Zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "RipeCropRow"
                        && e.GetPart<FieldHarvestPart>()?.Harvested == false)
                    .OrderBy(e => SpatialQuery.Distance(Zone, Player, e)).ThenBy(e => e.ID, StringComparer.Ordinal)
                    .FirstOrDefault(e => PathTo(c => c == Zone.GetEntityCell(e)) != null);
                Require(provision != null, "An ordinary reachable glade row supplies this trip.");
                var plot = Zone.GetEntityCell(provision);
                yield return DistrictApproach(provision, 140);
                yield return Paid(WorldAction(provision, "Harvest"), "local", "glean-provisions-at-glade");
                yield return Paid(WorldAction(provision, "PrepareFieldBed"), "local", "prepare-glade-stubble");
                yield return DistrictWalk(plot, 80);
                yield return ConnectedReplantCurrentBed("EmberwheatSeed", "EmberwheatCrop");
                gladePlantIds.Add(_connectedLastPlantId);
            }
            Check("grain_gathered_on_trip", gladePlantIds.Distinct().Count() == 2
                && gladePlantIds.All(id => CountGraphId(id) == 1) && Packed("EmberwheatSeed") == 0
                && Packed("Emberwheat") == grainBefore + 2);
            yield return Capture("pen-02-food-on-excursion");
            yield return TravelSurface(PenAddress);
            row = PenRole("pen-forage");
            worker = PenRole("pen-seed-gleaner");
            role = worker.GetPart<PenSeedGleanerPart>();
            int returnTick = WorldClock.CurrentTick;
            Check("returned_to_same_pen", row.ID == rowId && worker.ID == workerId && role.EarliestTick == due
                && role.Grazer.ID == grazerId && PenRole("pen-gate").GetPart<DoorPart>().IsClosed);
            // Live actor turns only. The trial neither advances a remote worker nor
            // changes the day band to arrange a favourable arrival.
            yield return DistrictApproach(row, 180);
            int waits = 0;
            while (!role.Finished && waits < 145)
            {
                waits++;
                yield return Paid(Tap(Key.Period), "local", "observe-pen-and-pass-turn");
            }
            var cell = Zone.GetEntityCell(row);
            var seed = cell.Objects.SingleOrDefault(e => e.BlueprintName == "EmberwheatSeed");
            Check("one_public_seed_and_reserve", role.Seeded && role.Finished && seed != null
                && seed.GetPart<SeedPart>()?.CropBlueprint == "EmberwheatCrop" && Units(seed) == 1
                && row.GetPart<FieldHarvestPart>().Harvested && !role.Grazer.GetPart<SpreadGrazerPart>().Fed
                && !PenRole("pen-reserved-row").GetPart<FieldHarvestPart>().Harvested);
            string seedId = seed.ID;
            _observations.Add(new { phase = "pen-seed-round", rowId, workerId, grazerId, seedId,
                forecast, due, arrivalTick, departureTick, returnTick, resolutionTick = WorldClock.CurrentTick, waits, role.Attempts,
                rainAtEntry, rainAtResolution = RegionalWeather.Current(Zone, WorldClock.CurrentTick, RegionalWeather.PolicyVersion).Raining,
                gateKeptClosed = PenRole("pen-gate").GetPart<DoorPart>().IsClosed, gladePlantIds,
                startingSeeds, seedsOnReturn = Packed("EmberwheatSeed"), grainBefore, grainAfterExcursion = Packed("Emberwheat"),
                workerStart = starting.ToString(), workerAfter = Zone.GetEntityPosition(worker).ToString(),
                carriedGrain = Packed("Emberwheat"), seedX = cell.X, seedY = cell.Y });
            yield return WorldAction(row, "Examine");
            yield return ReadPages("pen-03-cut-row-reader");
            string aftermath = NormalizeText(_readerText);
            Require(aftermath.IndexOf("threshed this row", StringComparison.OrdinalIgnoreCase) >= 0,
                "The cut row itself explains the gleaner threshed it for planting seed.");
            yield return CloseNormal();
            yield return Paid(WorldAction(row, "PrepareFieldBed"), "local", "prepare-seed-row");
            yield return DistrictWalk(cell, 100);
            Require(Zone.GetEntityCell(seed) == At && Units(seed) == 1 && Packed("EmberwheatSeed") == 0,
                "The solitary public seed is the only available unit for the third planting.");
            string marker = Mark("pen-earned-seed-pickup");
            yield return Paid(PenPickup(seed), "local", "take-seed-left-for-travellers");
            var pickup = Window(marker).SingleOrDefault(r => r.Kind == "ItemAcquisitionApplied"
                && r.ActorId == Player.ID && r.TargetId == seedId);
            Require(pickup.Kind == "ItemAcquisitionApplied" && (string)JObject.Parse(pickup.PayloadJson)["action"] == "Pickup"
                && (int)JObject.Parse(pickup.PayloadJson)["quantity"] == 1 && Zone.GetEntityCell(seed) == null
                && Packed("EmberwheatSeed") == 1 && Owns(Player, seed), "Exact earned seed acquired and verified from zero carried units.");
            _observations.Add(new { phase = "public-seed-acquired", seedId, pickup = pickup.PayloadJson,
                before = 0, after = Packed("EmberwheatSeed"), aftermath });
            yield return ConnectedReplantCurrentBed("EmberwheatSeed", "EmberwheatCrop");
            string plantId = _connectedLastPlantId;
            Check("earned_seed_planted", cell.Objects.Any(e => e.ID == plantId && e.BlueprintName == "EmberwheatCrop")
                && gladePlantIds.All(id => CountGraphId(id) == 1) && Packed("EmberwheatSeed") == 0
                && CountGraphId(seedId) == 0 && Packed("Emberwheat") == grainBefore + 2);
            yield return PenSave();
            yield return Reload(Player);
            row = PenRole("pen-forage");
            Check("pen_aftermath_reloaded", row.ID == rowId && row.GetPart<FieldHarvestPart>().Harvested
                && Zone.GetEntityCell(row).Objects.Any(e => e.ID == plantId && e.HasPart<CropPart>())
                && PenRole("pen-seed-gleaner").GetPart<PenSeedGleanerPart>().Seeded
                && !PenRole("pen-reserved-row").GetPart<FieldHarvestPart>().Harvested
                && gladePlantIds.All(id => CountGraphId(id) == 1) && Packed("EmberwheatSeed") == 0
                && CountGraphId(seedId) == 0 && Packed("Emberwheat") == grainBefore + 2);
            yield return Capture("pen-04-saved-new-plant");
        }

        private IEnumerator PenPickup(Entity seed)
        {
            yield return Tap(Key.G);
            if (State == "PickupOpen")
            {
                var items = (List<Entity>)Field(_input.PickupUI, "_items");
                int index = items.FindIndex(e => ReferenceEquals(e, seed));
                Require(index >= 0 && Field(_input.PickupUI, "_sourceContainer") == null, "Exact public seed offered on the ground.");
                for (int n = 0; (int)Field(_input.PickupUI, "_cursorIndex") != index; n++)
                {
                    Require(n < 80, "bounded seed selection");
                    yield return Tap((int)Field(_input.PickupUI, "_cursorIndex") < index ? Key.DownArrow : Key.UpArrow);
                }
                yield return Tap(Key.Enter);
            }
            yield return CloseNormal();
        }

        private IEnumerator PenSave()
        {
            yield return Tap(Key.F5);
            yield return Settled();
            Require(MessageLog.GetLast() == "Game saved.", "isolated native pen save");
            _checkpointHash = HashFile(SaveFile());
        }
    }
}
