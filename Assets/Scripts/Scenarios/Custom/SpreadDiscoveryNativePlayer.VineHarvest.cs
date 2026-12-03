using System;
using System.Collections;
using System.Linq;
using CavesOfOoo.Core;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        private bool _vineHarvest;
        private static readonly string[] VineChecks = {
            "ordinary_start", "ripe_vine_offers_both", "whole_harvest_can_travel",
            "same_start_restored", "picked_root_and_empty_shell", "shell_filled_at_finite_basin",
            "one_drink_left_on_roots", "watered_state_reloaded", "gathered_on_expedition",
            "ripe_return_to_same_root", "second_harvest_and_seed"
        };

        public void InitializeVineHarvest(ScenarioContext context)
        {
            _vineHarvest = true;
            Initialize(context, connectedBuild: "duelist", fieldwork: true);
        }

        private IEnumerator VineHarvestJourney()
        {
            var vine = DistrictOwner(Zone, ReferenceGladeBuilder.FieldworkRoleKey, "garden");
            string vineId = vine.ID;
            yield return DistrictWalk(Zone.GetEntityCell(vine), 140);
            yield return WorldAction(vine, "Examine");
            yield return ReadPages("vine-01-ripe-reader");
            yield return CloseNormal();
            var rows = WorldInteractionSystem.GatherActions(vine, Player);
            var pick = rows.Single(row => row.Command == "PickRipeProduce");
            Check("ripe_vine_offers_both", NormalizeText(_readerText).IndexOf("Water these roots once", StringComparison.OrdinalIgnoreCase) >= 0 && rows.Any(row => row.Command == "HarvestCultivatedCrop")
                && vine.GetPart<CropPart>().GrowthStage == 2 && Packed("DrawgourdSeed") == 0 && Packed("DrawgourdShell") == 0);

            // Fork the two choices at the same saved bed and actor, with no item grants.
            yield return Tap(Key.F5); yield return Settled();
            Require(MessageLog.GetLast() == "Game saved.", "saved comparable ripe starting point");
            int savedTick = WorldClock.CurrentTick;
            yield return ConnectedHarvest(vine, "DrawgourdShell");
            Check("whole_harvest_can_travel", FieldworkGlade(vineId) == null && Packed("DrawgourdSeed") == 1
                && Packed("DrawgourdShell") == 1);
            yield return Capture("vine-02-whole-harvest");
            yield return Reload(Player);
            vine = FieldworkGlade(vineId);
            Check("same_start_restored", WorldClock.CurrentTick == savedTick && vine?.GetPart<CropPart>().GrowthStage == 2
                && At == Zone.GetEntityCell(vine) && Packed("DrawgourdShell") == 0 && Packed("DrawgourdSeed") == 0);

            yield return Paid(FieldworkAction(vine, pick.Command, pick.Display, "vine-03-pick-choice"), "local", "selective-pick");
            yield return Paid(ConnectedGroundPickup(), "local", "pick-up-first-gourd");
            var shell = Player.GetPart<InventoryPart>().Objects.Single(e => e.BlueprintName == "DrawgourdShell");
            _fieldworkShellId = shell.ID;
            Check("picked_root_and_empty_shell", vine.GetPart<CropPart>().GrowthStage == 1 && FieldworkGlade(vineId) == vine
                && shell.GetPart<WaterskinPart>().Charges == 0 && Packed("DrawgourdSeed") == 0);

            var basin = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "SpreadDrawPoint");
            yield return DistrictApproach(basin, 120);
            int stock = basin.GetPart<LiquidPoolPart>().Volume;
            yield return Paid(ItemAction(shell, "FillWaterskin"), "local", "fill-picked-shell-at-reed-basin");
            Check("shell_filled_at_finite_basin", stock == 3 && basin.GetPart<LiquidPoolPart>().Volume == 0
                && shell.GetPart<WaterskinPart>().Charges == 3);
            yield return FieldworkWater(vine, "water-root-before-trip");
            Check("one_drink_left_on_roots", vine.GetPart<CropPart>().MoistureTicks > 0
                && FieldworkShell.GetPart<WaterskinPart>().Charges == 2 && Packed("DrawgourdSeed") == 0);
            int progress = FieldworkGrowth(vine), moisture = vine.GetPart<CropPart>().MoistureTicks;
            int departureTick = WorldClock.CurrentTick;
            yield return Tap(Key.F5); yield return Settled();
            Require(MessageLog.GetLast() == "Game saved.", "saved watered roots");
            _checkpointHash = HashFile(SaveFile());
            yield return Reload(Player);
            var restored = FieldworkGlade(vineId);
            Check("watered_state_reloaded", restored != null && !ReferenceEquals(restored, vine)
                && FieldworkGrowth(restored) == progress && restored.GetPart<CropPart>().MoistureTicks == moisture
                && FieldworkShell.GetPart<WaterskinPart>().Charges == 2 && WorldClock.CurrentTick == departureTick);
            yield return DistrictWalk(Zone.GetCell(GleanersDistrict.EntranceX, GleanersDistrict.EntranceY), 140);
            yield return Paid(Tap(Key.LeftShift, Key.Period), "local", "descend-to-glade-stores");
            Require(Zone.ZoneID == GleanersCellarBuilder.ZoneID, "actual cellar descent");
            var crate = DistrictOwner(Zone, GleanersCellarBuilder.RoleKey, "supplies");
            var supplies = crate.GetPart<ContainerPart>().Contents.ToArray();
            Require(supplies.Where(e => e.BlueprintName == "FireClay").Sum(Units) == 2, "two finite repair clay in the cellar");
            foreach (var waypoint in new[] { (40, 5), (45, 5), (46, 4), (46, 2), (50, 2), (50, 5), (62, 5), (63, 6) })
                yield return DistrictWalk(Zone.GetCell(waypoint.Item1, waypoint.Item2), 80);
            yield return Paid(DistrictTakeCache(crate, supplies), "local", "recover-cellar-repair-clay");
            Check("gathered_on_expedition", DistrictClay() == 2 && crate.GetPart<ContainerPart>().Contents.Count == 0);
            yield return Capture("vine-04-cellar-stores");
            yield return ConnectedLeaveCellar();
            restored = FieldworkGlade(vineId);
            yield return DistrictApproach(restored, 140);
            Check("ripe_return_to_same_root", restored.GetPart<CropPart>().GrowthStage == 2
                && _fieldworkWaters == 1 && _mapSteps == 0 && Zone.ZoneID == GleanersDistrict.SurfaceID && _rests == 0);
            _observations.Add(new { phase = "return-to-root", vineId, departureTick, returnTick = WorldClock.CurrentTick,
                growthAtDeparture = progress, growthAtReturn = FieldworkGrowth(restored), waterAtDeparture = moisture,
                waterInShell = FieldworkShell.GetPart<WaterskinPart>().Charges, fireClay = DistrictClay() });
            yield return Capture("vine-05-return-ripe");
            yield return ConnectedHarvest(restored, "DrawgourdShell");
            Check("second_harvest_and_seed", Packed("DrawgourdShell") == 2 && Packed("DrawgourdSeed") == 1
                && FieldworkGlade(vineId) == null && FieldworkShell.GetPart<WaterskinPart>().Charges == 2);
            yield return Capture("vine-06-final-harvest");
        }
    }
}
