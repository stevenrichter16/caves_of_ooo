using System;
using System.Collections;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        bool _allotmentRain;
        const string AllotmentRainIntent = "Return the earned Cinderhold Duelist to the western Morrowfast allotment. Compare an exposed seamleaf bed with and without hand watering before the same natural shower, then collect from a public cloth and harvest a genuinely ripe plant.";
        const string AllotmentRainLimits = "The guided route knows the location and weather schedule. It uses an existing visited plot and the original traveler's clean-water flask. Field outcomes apply to this shower and this saved traveler.";
        static readonly string[] AllotmentRainChecks = { "ordinary_start", "allotment_earned_arrival", "allotment_before_shower",
            "allotment_untended", "allotment_fork_restored", "allotment_paid_watering", "allotment_caught_water",
            "allotment_product", "allotment_return" };
        bool AllotmentRainEvidence => new[] { "allotment-before-shower", "allotment-untended-after-rain",
            "allotment-catch-menu", "allotment-harvest", "allotment-restored" }.All(HasYardCapture);
        string _allotmentPlant, _allotmentSoil, _allotmentFrame, _allotmentVessel;
        int _allotmentX, _allotmentY;

        public void InitializeAllotmentRain(ScenarioContext context)
        {
            _allotmentRain = true;
            _openingExpectedSeed = 65;
            Initialize(context, connectedBuild: "duelist");
        }

        Entity AllotmentOwner(string id) => Zone.GetReadOnlyEntities().FirstOrDefault(e => e.ID == id);
        Entity AllotmentBottle() => Player.GetPart<InventoryPart>().Objects.FirstOrDefault(e => e.ID == _allotmentVessel && Owns(Player, e));
        RainCatchmentPart AllotmentClaim() => AllotmentOwner(_allotmentFrame)?.GetPart<RainCollectorPart>()?.Anchor?.GetPart<RainCatchmentPart>();
        RegionalWeather.Observation AllotmentWeather() => RegionalWeather.Current(Zone, WorldClock.CurrentTick, RegionalWeather.PolicyVersion);
        int AllotmentGrowth(CropPart crop) => crop.GrowthStage * crop.TicksPerStage + crop.TicksInStage;
        Entity[] AllotmentProducts(string blueprint) => Zone.GetCell(_allotmentX, _allotmentY).Objects.Where(e => e.BlueprintName == blueprint).ToArray();

        void AllotmentObserve(string stage)
        {
            var plant = AllotmentOwner(_allotmentPlant); var crop = plant?.GetPart<CropPart>();
            var soil = AllotmentOwner(_allotmentSoil)?.GetPart<CultivatedSoilPart>();
            var bottle = AllotmentBottle()?.GetPart<LiquidVesselPart>(); var claim = AllotmentClaim();
            var sky = AllotmentWeather();
            _observations.Add(new { phase = "allotment-shower", stage, zone = Zone.ZoneID, player = Player.ID, at = (At.X,At.Y).ToString(),
                tick = Tick, worldTick = WorldClock.CurrentTick, energy = Energy, hp = Player.GetStatValue("Hitpoints"), money = TradeSystem.GetDrams(Player),
                tonics = Packed("HealingTonic"), cropId = _allotmentPlant, cropPresent = plant != null, position = (_allotmentX,_allotmentY).ToString(),
                GrowthStage = crop?.GrowthStage, TicksInStage = crop?.TicksInStage, TicksPerStage = crop?.TicksPerStage, MoistureTicks = crop?.MoistureTicks, LastNaturalRainWorldTick = crop?.LastNaturalRainWorldTick,
                soil = _allotmentSoil, LastNaturalRainWindow = soil?.LastNaturalRainWindow, frame = _allotmentFrame, LastWindow = claim?.LastWindow, Spent = claim?.Spent,
                frameAt = AllotmentOwner(_allotmentFrame) is Entity frame ? Zone.GetEntityPosition(frame).ToString() : null,
                weather = new { sky.Valid, sky.Raining, sky.Window, sky.UntilTick }, vessel = _allotmentVessel,
                LiquidId = bottle?.LiquidId, Volume = bottle?.Volume, Capacity = bottle?.Capacity, sprigs = Packed("SeamleafSprig"), seeds = Packed("SeamleafSeed"),
                harvest = AllotmentProducts("SeamleafSprig").Concat(AllotmentProducts("SeamleafSeed")).Select(e => new { e.ID, e.BlueprintName, units = Units(e) }).ToArray(),
                localInputs = _localInputs, atlasSteps = _mapSteps, nearby = Threats(Zone).Where(e => SpatialQuery.Distance(Zone,Player,e) <= 5)
                    .Select(e => new {e.ID,e.BlueprintName, at = Zone.GetEntityPosition(e).ToString()}).ToArray() });
            WriteReport();
        }

        IEnumerator AllotmentWalk(Entity target, string purpose)
        {
            _deliveryStop = null;
            yield return DeliveryApproach(target, "allotment-" + purpose);
            Require(_deliveryStop == null && PeatNear(target), "reachable " + purpose + ": " + _deliveryStop);
        }

        IEnumerator AllotmentMenu(Entity target)
        {
            var cell = Zone.GetEntityCell(target);
            Require(cell != null && cell.IsVisible && PeatNear(target), "allotment source is visible and within reach");
            yield return Tap(Key.L);
            Require(State == "LookMode", "keyboard Look opened at the allotment");
            var cursor = (WorldCursorState)Field(_input, "_worldCursorState");
            for (int n = 0; cursor.X != cell.X || cursor.Y != cell.Y; n++)
            {
                Require(n < 5, "bounded Look movement to adjacent allotment target");
                yield return Tap(Direction(cell.X - cursor.X, cell.Y - cursor.Y));
            }
            yield return Tap(Key.Enter);
            Require(State == "WorldActionMenuOpen", "Look opened the action menu on the actual allotment cell");
            string choose = WorldInteractionSystem.PickTargetCommandPrefix + target.ID;
            if (!ReferenceEquals(_input.WorldActionMenuUI.SelectedTarget, target)
                && !DeliveryRows().Any(a => a.Command == choose) && DeliveryRows().Any(a => a.Command == WorldInteractionSystem.PickCellCommand))
                yield return MenuAction(WorldInteractionSystem.PickCellCommand);
            if (!ReferenceEquals(_input.WorldActionMenuUI.SelectedTarget, target) || DeliveryRows().Any(a => a.Command == choose))
                yield return MenuAction(choose);
            Require(ReferenceEquals(_input.WorldActionMenuUI.SelectedTarget, target), "the chosen allotment owner is the object inspected");
        }

        IEnumerator AllotmentAction(Entity target, string command)
        {
            yield return AllotmentMenu(target);
            yield return MenuAction(command);
        }

        IEnumerator AllotmentWait(int untilWorldTick, string purpose)
        {
            int waits = 0;
            while (WorldClock.CurrentTick < untilWorldTick && waits++ < 190)
            {
                yield return DeliveryDrinkIfHurt();
                Require(Player.GetStatValue("Hitpoints") > 12, "traveler remains well enough to wait for " + purpose);
                yield return Paid(Tap(Key.Period), "local", "allotment-" + purpose);
            }
            Require(WorldClock.CurrentTick >= untilWorldTick, "bounded ordinary paid waits reached " + purpose);
        }

        IEnumerator AllotmentBank(string label)
        {
            yield return CutbankSave();
            string copy = CopyEarnedCheckpoint("allotment-" + label), meta = HydroMetadataPath(copy);
            File.Copy(HydroMetadataPath(SaveFile()), meta, false);
            Require(HashFile(copy) == _checkpointHash && HashFile(meta) == HashFile(HydroMetadataPath(SaveFile())),
                "allotment save and metadata equal their live Quick pair");
            _cutbankComparisonSave = copy;
            _observations.Add(new { phase = "allotment-checkpoint", label, binary = Path.GetFileName(copy), metadata = Path.GetFileName(meta),
                binaryHash = _checkpointHash, metadataHash = HashFile(meta), game = SaveGameService.GetSaveInfo("Quick").GameID, tick = Tick, world = WorldClock.CurrentTick });
            WriteReport();
        }

        IEnumerator AllotmentRainJourney()
        {
            yield return LoadArchivedCampaignSave("Docs/DesignLab/evidence/2026-12-03-waterworks/source", "Quick", HydroGame, HydroSourceHash, HydroMetaHash);
            var starting = Player.GetPart<InventoryPart>().Objects.Where(e => Owns(Player, e))
                .Select(e => new { e.ID, e.BlueprintName, liquid = e.GetPart<LiquidVesselPart>()?.LiquidId,
                    volume = e.GetPart<LiquidVesselPart>()?.Volume, capacity = e.GetPart<LiquidVesselPart>()?.Capacity }).ToArray();
            var clean = starting.SingleOrDefault(e => e.liquid == "water" && e.volume > 0 && e.capacity - e.volume >= 3);
            Require(Tick == 7300 && Manager.WorldSeed == 65 && clean != null, "original Cinderhold source has an earned clean-water flask with room");
            _allotmentVessel = clean.ID;
            _observations.Add(new { phase = "allotment-source", game = HydroGame, tick = Tick, zone = Zone.ZoneID, starting });
            yield return TravelSurface(RepairCultivationSite.ZoneID);
            var crops = Zone.GetReadOnlyEntitiesWithPart<CropPart>();
            var plant = crops.SingleOrDefault(e => e.BlueprintName == "SeamleafCrop" && e.GetProperty(RepairCultivationSite.RoleKey) == "seamleaf-seed");
            var frames = Zone.GetReadOnlyEntitiesWithPart<RainCollectorPart>().Where(e => e.GetPart<RainCollectorPart>().Anchor?.ID == ShowerCollectionSite.PublicNoticeId)
                .OrderBy(e => plant == null ? 0 : SpatialQuery.Distance(Zone,plant,e)).ThenBy(e => e.ID).ToArray();
            Require(plant != null && frames.Length == 2, "original rooted young seamleaf and both public frames are present");
            var cell = Zone.GetEntityCell(plant);
            _allotmentX = cell.X; _allotmentY = cell.Y;
            _allotmentPlant = plant.ID; _allotmentSoil = cell.Objects.Single(e => e.HasPart<CultivatedSoilPart>()).ID; _allotmentFrame = frames[0].ID;
            var crop = plant.GetPart<CropPart>();
            Check("allotment_earned_arrival", !cell.IsInterior && crop.GrowthStage < 2 && AllotmentClaim() != null && AllotmentBottle() != null);
            AllotmentObserve("arrived at original plot");
            yield return AllotmentWalk(plant, "dry planted bed");
            var sky = AllotmentWeather();
            int next = RegionalWeather.NextRainWindow(Manager.WorldSeed, Manager.WorldMap.GetBiome(2,6), sky.Window + 1) * RegionalWeather.WindowTicks;
            Require(sky.Valid && !sky.Raining && next - WorldClock.CurrentTick >= 420 && next - WorldClock.CurrentTick <= 1900,
                "ordinary arrival leaves at least forty dry rounds before a bounded natural shower");
            yield return AllotmentWait(next - 430, "preparing-before-rain");
            Require(crop.GrowthStage < 2 && crop.MoistureTicks == 0 && AllotmentBottle().GetPart<LiquidVesselPart>().Volume >= 1,
                "standing crop is dry before the forecast natural shower");
            yield return AllotmentMenu(plant); yield return MenuAction("Examine");
            yield return Capture("allotment-before-shower"); yield return CloseNormal();
            int start = WorldClock.CurrentTick, initialGrowth = AllotmentGrowth(crop), initialVolume = AllotmentBottle().GetPart<LiquidVesselPart>().Volume;
            int originalWindow = AllotmentClaim().LastWindow, originalSpent = AllotmentClaim().Spent;
            long originalHarvest = Packed("SeamleafSprig") + AllotmentProducts("SeamleafSprig").Sum(Units);
            AllotmentObserve("untouched fork");
            yield return AllotmentBank("before-shower");
            string fork = _cutbankComparisonSave, sha = _checkpointHash, metadata = HashFile(HydroMetadataPath(fork));
            Check("allotment_before_shower", !AllotmentWeather().Raining && AllotmentOwner(_allotmentPlant) == plant);

            yield return AllotmentWait(next + 110, "untended-through-shower");
            AllotmentObserve("same untreated bed and undrawn frame after ten wet growth rounds");
            Check("allotment_untended", AllotmentWeather().Raining && crop.LastNaturalRainWorldTick >= next
                && AllotmentGrowth(crop) > initialGrowth && crop.GrowthStage < 2 && AllotmentClaim().LastWindow == originalWindow
                && AllotmentClaim().Spent == originalSpent && AllotmentBottle().GetPart<LiquidVesselPart>().Volume == initialVolume);
            // The field observation is complete while standing by the actual bed.
            // C can start a conversation if a villager has wandered over it.
            yield return Capture("allotment-untended-after-rain");
            yield return RestoreAcidFork(fork,sha,metadata);
            var old = plant;
            plant = AllotmentOwner(_allotmentPlant); crop = plant.GetPart<CropPart>();
            Check("allotment_fork_restored", !ReferenceEquals(old,plant) && WorldClock.CurrentTick == start && crop.MoistureTicks == 0
                && AllotmentGrowth(crop) == initialGrowth && AllotmentBottle().GetPart<LiquidVesselPart>().Volume == initialVolume
                && AllotmentClaim().LastWindow == originalWindow && AllotmentClaim().Spent == originalSpent);
            string water = "WaterCrop|" + Uri.EscapeDataString(_allotmentVessel);
            yield return Paid(AllotmentAction(plant, water), "local", "allotment-water-one-real-dose");
            Check("allotment_paid_watering", AllotmentBottle().GetPart<LiquidVesselPart>().Volume == initialVolume - 1 && crop.MoistureTicks > 0);
            AllotmentObserve("one carried dose paid into the prepared bed");
            var frame = AllotmentOwner(_allotmentFrame);
            yield return AllotmentWalk(frame, "public catch-cloth");
            yield return AllotmentWait(next, "wait-for-public-cloths");
            yield return AllotmentMenu(frame);
            var rows = DeliveryRows();
            var collect = rows.SingleOrDefault(a => !a.IsDisabled && a.Command.StartsWith(RainCollectorPart.Prefix, StringComparison.Ordinal)
                && a.Command.Split('|').ElementAtOrDefault(3) == Uri.EscapeDataString(_allotmentVessel));
            _observations.Add(new {phase="allotment-visible-collection", tick=Tick, frame=frame.ID, rows=rows.Select(a=>new{a.Display,a.Command,a.DisabledReason,a.Hint}).ToArray()});
            yield return Capture("allotment-catch-menu"); yield return CloseNormal();
            Require(collect != null,"genuine collection row for the same carried flask");
            yield return Paid(AllotmentAction(frame,collect.Command), "local", "allotment-collect-from-public-cloth");
            int collected = AllotmentBottle().GetPart<LiquidVesselPart>().Volume - (initialVolume-1);
            Check("allotment_caught_water", collected == RainCatchmentPart.Allowance && AllotmentClaim().Spent == collected
                && AllotmentClaim().LastWindow == AllotmentWeather().Window);
            AllotmentObserve("public allowance spent into the original flask");
            yield return AllotmentWalk(plant, "watered seamleaf");
            yield return AllotmentWait(next + 110, "shower-finishes-growth");
            yield return AllotmentMenu(plant);
            bool ripe = DeliveryRows().Any(a => a.Command == "HarvestCultivatedCrop" && !a.IsDisabled);
            yield return Capture("allotment-harvest"); yield return CloseNormal();
            Require(ripe,"native ripe-harvest row after paid care and actual rainfall");
            yield return Paid(AllotmentAction(plant,"HarvestCultivatedCrop"), "local", "allotment-harvest-ripe-seamleaf");
            long harvest = Packed("SeamleafSprig") + AllotmentProducts("SeamleafSprig").Sum(Units);
            Check("allotment_product", AllotmentOwner(_allotmentPlant) == null && harvest == originalHarvest + crop.YieldCount);
            AllotmentObserve("ripe harvest and exact product destination");
            yield return AllotmentBank("after-harvest");
            string outcome = _cutbankComparisonSave, outcomeHash = _checkpointHash, outcomeMeta = HashFile(HydroMetadataPath(outcome));
            yield return RestoreAcidFork(outcome,outcomeHash,outcomeMeta);
            Check("allotment_return", AllotmentBottle().GetPart<LiquidVesselPart>().Volume == initialVolume - 1 + collected
                && AllotmentClaim().Spent == collected && AllotmentOwner(_allotmentPlant) == null
                && Packed("SeamleafSprig") + AllotmentProducts("SeamleafSprig").Sum(Units) == harvest);
            AllotmentObserve("after-harvest F6");
            yield return Capture("allotment-restored");
        }
    }
}
