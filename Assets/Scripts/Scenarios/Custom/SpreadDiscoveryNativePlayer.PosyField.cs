using System;
using System.Collections;
using System.Linq;
using CavesOfOoo.Core;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        void PosyFieldPlant(string stage, Entity owner)
        {
            var crop = owner?.GetPart<CropPart>();
            var cell = owner == null ? null : Zone.GetEntityCell(owner);
            var sky = RegionalWeather.Current(Zone, WorldClock.CurrentTick, RegionalWeather.PolicyVersion);
            var book = Player.GetPart<InventoryPart>().Objects.FirstOrDefault(e => e.ID == "2700");
            var rite = Player.GetPart<ActivatedAbilitiesPart>()?.AbilityList.FirstOrDefault(a => a.Command == "CommandConjureRain");
            _observations.Add(new { phase = "posy-field-plant", stage, zone = Zone.ZoneID,
                tick = Tick, worldTick = WorldClock.CurrentTick, localInputs = _localInputs, mapSteps = _mapSteps,
                owner = owner?.ID, x = cell?.X, y = cell?.Y, seen = cell?.IsVisible, stageNumber = crop?.GrowthStage,
                progress = crop?.TicksInStage, roundsPerStage = crop?.TicksPerStage, moisture = crop?.MoistureTicks, naturalRainTick = crop?.LastNaturalRainWorldTick,
                sky.Raining, book = book?.ID, ink = book?.GetPart<GrimoireChargePart>()?.Charges,
                rainKnown = rite != null, cooldown = rite?.CooldownRemaining,
                resin = Packed("PitchpodResin"), seeds = Packed("PitchpodSeed"), health = Player.GetStatValue("Hitpoints"),
                money = TradeSystem.GetDrams(Player) });
            WriteReport();
        }

        IEnumerator PosyFieldWater(Entity crop, string label)
        {
            yield return PosyWalkTo(crop, label);
            var plant = crop.GetPart<CropPart>();
            var abilities = Player.GetPart<ActivatedAbilitiesPart>();
            var rite = abilities.AbilityList.FirstOrDefault(a => a.Command == "CommandConjureRain");
            // The saved grimoire teaches rain through its own ordinary Read command.
            if (rite == null)
            {
                var book = Player.GetPart<InventoryPart>().Objects.SingleOrDefault(e => e.ID == "2700" && e.BlueprintName == "WateringGrimoire");
                Require(book != null, "the original watering grimoire is still carried");
                yield return ItemAction(book, "ReadGrimoire");
                yield return CloseNormal();
                rite = abilities.AbilityList.FirstOrDefault(a => a.Command == "CommandConjureRain");
            }
            Require(rite != null, "the actual Read taught Conjure Rain");
            int waits = 0;
            while (rite.CooldownRemaining > 0 && plant.GrowthStage < 2)
            {
                Require(++waits <= 6 && rite.CooldownRemaining <= 5, "observed five-round rain cooldown");
                yield return Paid(Tap(Key.Period), "local", label + "-cooldown");
            }
            if (plant.GrowthStage >= 2) yield break;
            int slot = abilities.GetSlotForAbility(rite.ID);
            Require(slot >= 0 && slot < 10 && SpatialQuery.Distance(Zone, Player, crop) <= 3,
                "the spell occupies a usable hotbar slot with the selected roots in range");
            PosyFieldPlant(label + "-before", crop);
            yield return Paid(Tap(Shortcut(slot == 9 ? "Digit0" : "Digit" + (slot + 1))), "local", label);
            yield return CloseNormal();
            PosyFieldPlant(label + "-after", crop);
            Require(plant.MoistureTicks > 0 || plant.GrowthStage == 2, "the real crop received water or reached maturity");
        }

        IEnumerator PosyFieldDeparture(bool singleVisit = false)
        {
            yield return PosyBrief();
            var pack = Player.GetPart<InventoryPart>();
            var setAside = pack.Objects.FirstOrDefault(e => singleVisit ? e.ID == "7204" && e.BlueprintName == "HandBellows"
                    : e.ID == "9281" && e.BlueprintName == "DryKnotflaxChaff");
            if (setAside != null)
            {
                int before = pack.GetCarriedWeight();
                yield return ItemAction(setAside, "drop");
                yield return CloseNormal();
                Require(Zone.GetEntityCell(setAside) != null && !Owns(Player,setAside), "stored an original carried item on real Posy ground");
                _observations.Add(new {phase = "posy-field-pack-space", singleVisit, setAside.ID, setAside.BlueprintName,
                    at = Zone.GetEntityPosition(setAside).ToString(), before, after = pack.GetCarriedWeight(), pack.MaxWeight, tick = Tick});
                PosyRecord("field-pack-space-in-town");
            }
            yield return PosyVisit(PosyPatchZone);
        }

        IEnumerator PosyFieldOuting()
        {
            yield return PosyFieldDeparture();
            var young = Zone.GetReadOnlyEntities().FirstOrDefault(e => e.BlueprintName == "PitchpodCrop" && e.GetPart<CropPart>()?.GrowthStage < 2);
            var ripe = Zone.GetReadOnlyEntities().FirstOrDefault(e => e.BlueprintName == "PitchpodCrop" && e.GetPart<CropPart>()?.GrowthStage == 2);
            Require(young != null && ripe != null && young != ripe, "a real mature source and a separate unripe pitchpod");
            string youngId = young.ID;
            var bed = Zone.GetEntityCell(ripe);
            yield return PosyWalkTo(young, "field-first-look");
            yield return WorldAction(young, "Examine");
            yield return CutbankReadAndClose("posy-field-growing-crop");
            PosyFieldPlant("first-look", young);
            _observations.Add(new {phase = "posy-field-crop-reader", crop = youngId, text = _readerText});
            yield return PosyGather(ripe, "field-first-harvest");
            Require(Packed("PitchpodResin") >= 2, "first harvest secured the two commission measures");
            yield return PosyFinishFieldFromGather(young, bed);
        }

        IEnumerator PosyFinishFieldFromGather(Entity young, Cell bed)
        {
            string youngId = young.ID;
            // If the returned seed fits, reuse the actual exposed soil. Both nearby crops
            // can then receive one ordinary area watering, while the original remains our return target.
            if (Packed("PitchpodSeed") > 0 && CultivatedSoilPart.IsCultivated(Zone, bed) && !bed.Objects.Any(e => e.HasPart<CropPart>()))
            {
                yield return DistrictWalk(bed, 60);
                yield return ConnectedReplantCurrentBed("PitchpodSeed", "PitchpodCrop");
                PosyFieldPlant("new-seed-in-exposed-field-bed", bed.Objects.First(e => e.BlueprintName == "PitchpodCrop"));
            }
            yield return PosyFieldWater(young, "field-rain-before-commission");
            yield return Capture("posy-field-watered");
            string youngZone = Zone.ZoneID;
            yield return PosyBank("field-planted");
            yield return PosyVisit(PosyTownZone);
            yield return PosyResinHandover();
            yield return PosyFrameRegard();
            Require(Manager.SettlementManager.HasCondition(PosyTownZone, "Posy.CompositionSealed"),
                "the field harvest sealed the original cast before the return visit");
            PosyRecord("field-town-business-complete");
            yield return PosyVisit(youngZone);
            young = Zone.GetReadOnlyEntities().SingleOrDefault(e => e.ID == youngId && e.BlueprintName == "PitchpodCrop");
            Require(young != null, "returned to the identical original young plant");
            yield return PosyWalkTo(young, "field-return-to-roots");
            PosyFieldPlant("return-after-town-work", young);
            yield return Capture("posy-field-return-growth");
            var plant = young.GetPart<CropPart>();
            int waits = 0, casts = 0;
            // A seedling takes 48 moist rounds. A single 40-round watering can run out
            // while we work in Posy. Check the returned roots and pay only for what they still need.
            while (plant.GrowthStage < 2)
            {
                int remaining = (2 - plant.GrowthStage) * plant.TicksPerStage - plant.TicksInStage;
                if (plant.MoistureTicks < remaining && (remaining <= 40 || plant.MoistureTicks < 2) && casts < 2)
                {
                    yield return PosyFieldWater(young, "field-return-watering-" + (++casts));
                    if (plant.GrowthStage == 2) break;
                }
                Require(waits < 56, "waiting for the existing roots remained within two normal 24-round stages");
                yield return Paid(Tap(Key.Period), "local", "field-wait-for-return-crop");
                waits++;
            }
            PosyFieldPlant("ripe-before-second-harvest", young);
            _observations.Add(new {phase = "posy-field-return-cost", originalYoung = youngId, casts, waits, tick = Tick});
            yield return PosyGather(young, "field-second-harvest", true);
            Require(Packed("PitchpodResin") >= 1 && Zone.GetEntityCell(young) != null,
                "picked the cloak measure while retaining the working roots");
            yield return PosyVisit(PosyTownZone);
            yield return PosyLacquer("field");
            Require(Player.GetPart<InventoryPart>().EquippedItems.Values.Any(e => e?.ID == "2705" && e.HasPart<EnhancementLacquered>())
                && Manager.SettlementManager.HasCondition(PosyTownZone, "Posy.CompositionSealed"),
                "the original cloak is worn and lacquered and Perris's original cast remains sealed");
            PosyRecord("field-cloak-and-sealed-cast");
        }

        IEnumerator PosySingleVisitOuting()
        {
            yield return PosyFieldDeparture(true);
            int arrivalMapSteps = _mapSteps;
            var plants = Zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "PitchpodCrop").ToArray();
            var original = plants.FirstOrDefault(e => e.GetPart<CropPart>()?.GrowthStage == 2);
            Require(original != null && Packed("PitchpodResin") == 0,
                "single visit began at the first actual patch without carried resin");
            yield return PosyWalkTo(original, "single-read-ripe-owner");
            yield return WorldAction(original, "Examine");
            yield return CutbankReadAndClose("posy-single-root-choice");
            PosyFieldPlant("single-ripe-before-picking", original);
            yield return PosyGather(original, "single-one-and-roots", true);
            yield return PosyFinishSingleFromPick(original, plants, arrivalMapSteps);
        }

        IEnumerator PosyFinishSingleFromPick(Entity original, Entity[] plants, int arrivalMapSteps)
        {
            var rooted = original.GetPart<CropPart>();
            Require(Packed("PitchpodResin") == 1 && Zone.GetEntityCell(original) != null && rooted.GrowthStage == 1,
                "the first picked measure is carried and the exact mature owner remains as a sprout");
            int remaining = rooted.TicksPerStage - rooted.TicksInStage;
            if (rooted.MoistureTicks < remaining)
                yield return PosyFieldWater(original, "single-water-retained-roots");
            PosyFieldPlant("single-roots-prepared", original);
            yield return Capture("posy-single-sprout");
            int waitStart = Tick, waits = 0, defenses = 0, extraCasts = 0, startLocal = _localInputs;
            bool Ripe(Entity e) => Zone.GetEntityCell(e)?.IsVisible == true && e.GetPart<CropPart>()?.GrowthStage == 2;
            Entity harvest;
            while ((harvest = plants.Where(Ripe).OrderBy(e => SpatialQuery.Distance(Zone, Player, e)).FirstOrDefault()) == null)
            {
                Require(CartAlive && Zone.ZoneID == PosyPatchZone && waits + defenses < rooted.TicksPerStage + 3,
                    "single-visit harvest stays inside the original patch for at most the observed regrowth stage");
                var attacker = Threats(Zone).FirstOrDefault(e => Zone.GetEntityCell(e)?.IsVisible == true
                    && SpatialQuery.Distance(Zone, Player, e) == 1 && e.GetPart<BrainPart>()?.Target == Player);
                if (attacker != null)
                {
                    var near = Zone.GetOccupiedCells(attacker).First(c => Math.Max(Math.Abs(c.X - At.X), Math.Abs(c.Y - At.Y)) == 1);
                    yield return Paid(Tap(Direction(near.X - At.X, near.Y - At.Y)), "local", "single-defend-roots");
                    defenses++;
                    continue;
                }
                yield return WheelMedicine("single-wait-at-roots");
                Require(CartAlive, "traveler survived while tending the second harvest");
                if (rooted.GrowthStage == 2) continue;
                if (rooted.MoistureTicks == 0 && extraCasts == 0)
                {
                    yield return PosyFieldWater(original, "single-renew-dry-roots");
                    extraCasts++;
                }
                yield return Paid(Tap(Key.Period), "local", "single-remain-at-crop");
                waits++;
            }
            _observations.Add(new {phase = "posy-single-wait", start = waitStart, end = Tick, waits, defenses,
                extraCasts, localInputs = _localInputs - startLocal, picked = original.ID, harvested = harvest.ID,
                sameOwner = original == harvest, originalStage = rooted.GrowthStage, hp = Player.GetStatValue("Hitpoints"),
                tonics = Packed("HealingTonic"), atlasStepsAtArrival = arrivalMapSteps, atlasStepsNow = _mapSteps});
            PosyFieldPlant("single-ripe-after-wait", harvest);
            yield return PosyGather(harvest, "single-uproot-for-the-bill");
            Require(Zone.GetEntityCell(harvest) == null && Packed("PitchpodResin") == 3 && _mapSteps == arrivalMapSteps,
                "one picked plus two gathered measures coexist in the same pack on one uninterrupted patch visit");
            yield return Capture("posy-single-three-resin");
            PosyRecord("single-three-resin-before-first-return");
            yield return PosyVisit(PosyTownZone);
            yield return PosyResinHandover();
            Require(Packed("PitchpodResin") == 1 && PosyArt("CompositionSealed") && !PosyArt("YouWereHeld"),
                "two real measures sealed Perris's cast and one remained for the cloak");
            yield return PosyFrameRegard();
            yield return PosyLacquer("single");
            Require(Packed("PitchpodResin") == 0 && PosyWornCloak?.ID == "2705"
                && PosyWornCloak.HasPart<EnhancementLacquered>() && PosyArt("CompositionSealed"),
                "the third measure treated the original worn cloak after sealing the cast");
            PosyRecord("single-visit-combined-outcome");
            var bellows = Zone.GetReadOnlyEntities().SingleOrDefault(e => e.ID == "7204" && e.BlueprintName == "HandBellows");
            if (bellows != null)
            {
                var pack = Player.GetPart<InventoryPart>();
                int before = pack.GetCarriedWeight();
                _observations.Add(new {phase="posy-single-find-tool", bellows.ID, at=Zone.GetEntityPosition(bellows).ToString(),
                    tick=Tick, before, pack.MaxWeight, itemWeight=InventoryPart.GetItemWeight(bellows)});
                if (pack.MaxWeight < 0 || (long)before + InventoryPart.GetItemWeight(bellows) <= pack.MaxWeight)
                {
                    var cell = Zone.GetEntityCell(bellows);
                    yield return WheelWalk(c => c == cell, "recover original bellows after handover");
                    if (CartAlive && At == cell)
                    {
                        yield return Paid(PenPickup(bellows), "local", "single-reclaim-town-bellows");
                        Require(Owns(Player,bellows), "retrieved the identical tool that made room for the resin");
                    }
                }
            }
            PosyRecord("single-after-bellows-recovery");
        }
    }
}
