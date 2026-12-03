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
        private bool _penCompetition, _observeGrazerRoute;
        private int _lastGrazerSampleTick = -1;
        private const string PenAddress = "Overworld.12.10.0";
        private static readonly string[] PenChecks = {
            "ordinary_start", "pen_reached_by_keyboard", "gleaner_forecast_read", "gate_tally_read",
            "gate_opened_after_public_grain", "grazer_ate_unreserved_row", "hoofprint_evidence_read",
            "pen_decision_reloaded", "grain_gathered_on_trip", "returned_to_same_pen",
            "one_public_seed_and_reserve", "earned_seed_planted", "pen_aftermath_reloaded"
        };

        private static readonly string[] PenEvidence = {
            "pen-01-gleaner-forecast-page-0", "pen-gate-tally-page-0", "pen-open-gate-choice", "pen-open-hoofprints-page-0",
            "pen-02-food-on-excursion", "pen-03-cut-row-reader-page-0", "pen-04-saved-new-plant"
        };

        private bool PenEvidenceComplete => PenEvidence.All(name =>
            _screenshots.Any(path => System.IO.Path.GetFileNameWithoutExtension(path) == name));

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
            int baselineGrain = Packed("Emberwheat"), baselineSeed = Packed("EmberwheatSeed");
            yield return PenOpenComparison(departureTick, baselineGrain, baselineSeed);
            yield return Reload(Player);
            row = PenRole("pen-forage");
            role = PenRole("pen-seed-gleaner").GetPart<PenSeedGleanerPart>();
            Check("pen_decision_reloaded", role.ParentEntity.ID == workerId && role.Row.ID == rowId
                && role.Grazer.ID == grazerId && !role.Finished && !row.GetPart<FieldHarvestPart>().Harvested
                && role.EarliestTick == due && WorldClock.CurrentTick == departureTick
                && PenRole("pen-gate").GetPart<DoorPart>().IsClosed && !role.Grazer.GetPart<SpreadGrazerPart>().Fed
                && !PenRole("pen-reserved-row").GetPart<FieldHarvestPart>().Harvested
                && Packed("Emberwheat") == baselineGrain && Packed("EmberwheatSeed") == baselineSeed);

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

        private IEnumerator PenOpenComparison(int startTick, int startGrain, int startSeeds)
        {
            var food = PenRole("pen-forage");
            var southern = PenRole("pen-reserved-row");
            var animal = PenRole("pen-grazer");
            var grazer = animal.GetPart<SpreadGrazerPart>();
            var gleaner = PenRole("pen-seed-gleaner").GetPart<PenSeedGleanerPart>();
            var gate = PenRole("pen-gate");
            yield return DistrictApproach(southern, 100);
            yield return Paid(WorldAction(southern, "Harvest"), "local", "cut-southern-traveller-row");
            yield return DistrictApproach(gate, 100);
            _observeGrazerRoute = true;
            SampleGrazerRoute("before-opening");
            yield return WorldAction(gate, "Examine");
            yield return ReadPages("pen-gate-tally");
            string tally = NormalizeText(_readerText);
            Check("gate_tally_read", tally.IndexOf("open early", StringComparison.OrdinalIgnoreCase) >= 0
                && tally.IndexOf("Nearby people scare it away", StringComparison.OrdinalIgnoreCase) >= 0);
            yield return CloseNormal();
            var open = WorldInteractionSystem.GatherActions(gate, Player).Single(a => a.Command == DoorPart.OpenCommand);
            yield return Paid(FieldworkAction(gate, open.Command, open.Display, "pen-open-gate-choice"), "local", "release-pen-grazer");
            int opened = WorldClock.CurrentTick;
            Check("gate_opened_after_public_grain", southern.GetPart<FieldHarvestPart>().Harvested
                && Packed("Emberwheat") == startGrain + 1 && !gate.GetPart<DoorPart>().IsClosed);

            // Withdraw from both the hungry animal and its destination. Nearby
            // footsteps still frighten it even after the hinge has opened.
            yield return DistrictReach(c => SpatialQuery.DistanceToCell(Zone, food, c.X, c.Y) >= 5
                && SpatialQuery.DistanceToCell(Zone, animal, c.X, c.Y) >= 6, 60);
            int withdrawal = WorldClock.CurrentTick;
            int waits = 0;
            while (!grazer.Fed && waits < 32)
            {
                waits++;
                yield return Paid(Tap(Key.Period), "local", "stand-clear-of-grazing");
            }
            var ground = Zone.GetEntityCell(food);
            Check("grazer_ate_unreserved_row", grazer.Fed && food.GetPart<FieldHarvestPart>().Harvested
                && !gleaner.Seeded && ground.Objects.All(e => e.BlueprintName != "EmberwheatSeed")
                && Packed("EmberwheatSeed") == startSeeds && Packed("Emberwheat") == startGrain + 1);
            int observedAt = WorldClock.CurrentTick;
            _observeGrazerRoute = false;
            yield return DistrictApproach(food, 100);
            yield return WorldAction(food, "Examine");
            yield return ReadPages("pen-open-hoofprints");
            string hoofprints = NormalizeText(_readerText);
            Check("hoofprint_evidence_read", hoofprints.IndexOf("Hoofprints", StringComparison.OrdinalIgnoreCase) >= 0
                && hoofprints.IndexOf("grazer ate", StringComparison.OrdinalIgnoreCase) >= 0);
            yield return CloseNormal();
            _observations.Add(new { phase = "open-gate-after-cutting-southern-row", startTick, opened, withdrawal,
                observedAt, waits, grazer.ApproachAttempts, grazer = animal.ID, grazer.Fed, row = food.ID, southern = southern.ID,
                southernSpent = southern.GetPart<FieldHarvestPart>().Harvested, groundSeeds = ground.Objects.Count(e => e.BlueprintName == "EmberwheatSeed"),
                startGrain, endGrain = Packed("Emberwheat"), startSeeds, endSeeds = Packed("EmberwheatSeed"),
                gleaner.Seeded, hoofprints });
            WriteReport();
        }

        // Snapshot only after a native key has settled. Read-only path queries compare the
        // grazer's production routing policy with physical occupancy at that instant.
        private void SampleGrazerRoute(string phase)
        {
            if (!_observeGrazerRoute || Zone?.ZoneID != PenAddress || _lastGrazerSampleTick == WorldClock.CurrentTick)
                return;
            _lastGrazerSampleTick = WorldClock.CurrentTick;
            var animal = PenRole("pen-grazer");
            var grazer = animal.GetPart<SpreadGrazerPart>();
            var brain = animal.GetPart<BrainPart>();
            var here = Zone.GetEntityCell(animal);
            var gate = PenRole("pen-gate");
            var food = Zone.GetEntityCell(grazer.Food);
            var gateAt = Zone.GetEntityCell(gate);
            string Facts(Entity e) => e.ID + "/" + e.BlueprintName + (e.HasTag("Solid") ? "/solid-tag" : "")
                + (e.GetPart<PhysicsPart>()?.Solid == true ? "/physical-solid" : "")
                + (e.GetPart<DoorPart>() is DoorPart door ? door.IsClosed ? "/closed" : "/open" : "");
            object Tile(Cell c) => c == null ? null : new {
                c.X, c.Y, passable = c.IsPassable(), blockedForAnimal = c.BlocksMovement(animal),
                physicalPlacement = Zone.CanPlaceFootprint(animal, c.X, c.Y),
                owners = c.Occupants.Select(Facts).ToArray()
            };
            object Path(bool ignoreCreatures)
            {
                var path = FindPath.Search(Zone, here.X, here.Y, food.X, food.Y, ignoreCreatures: ignoreCreatures, actor: animal);
                int x = here.X, y = here.Y;
                var first = new List<object>();
                foreach (var step in path.Steps.Take(4))
                {
                    x += step.dx;
                    y += step.dy;
                    first.Add(Tile(Zone.GetCell(x, y)));
                }
                return new { path.Usable, count = path.Steps.Count, first };
            }
            var neighbors = new List<object>();
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (dx != 0 || dy != 0) neighbors.Add(Tile(Zone.GetCell(here.X + dx, here.Y + dy)));
            var nearby = Zone.GetReadOnlyEntities().Where(e => e != animal && e.HasTag("Creature")
                    && e.GetStatValue("Hitpoints") > 0 && SpatialQuery.Distance(Zone, animal, e) <= 8)
                .Select(e => {
                    var at = Zone.GetEntityCell(e);
                    return new { id = e.ID, e.BlueprintName, at.X, at.Y, distance = SpatialQuery.Distance(Zone, animal, e),
                        visibleToAnimal = AIHelpers.HasLineOfSight(Zone, here.X, here.Y, at.X, at.Y),
                        party = BrainPart.ArePartyAligned(animal, e), hostileToAnimal = FactionManager.IsHostile(animal, e) };
                }).ToArray();
            _observations.Add(new { phase = "open-grazer-policy-sample", afterInput = phase, tick = _lastGrazerSampleTick,
                playerX = At.X, playerY = At.Y, animal = animal.ID, animalX = here.X, animalY = here.Y,
                goal = brain.PeekGoal()?.GetType().Name, state = brain.CurrentState.ToString(),
                target = brain.Target?.ID, partyLeader = brain.PartyLeader?.ID, brain.InConversation,
                grazer.Fed, grazer.ApproachAttempts, ripeTarget = !grazer.Food.GetPart<FieldHarvestPart>().Harvested,
                ripeReserve = !grazer.ReservedRow.GetPart<FieldHarvestPart>().Harvested, gate = Tile(gateAt), goalTile = Tile(food),
                idealTile = Tile(Zone.GetCell(here.X + Math.Sign(food.X - here.X), here.Y + Math.Sign(food.Y - here.Y))),
                neighbors, productionPath = Path(true), occupiedPath = Path(false), nearby });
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
