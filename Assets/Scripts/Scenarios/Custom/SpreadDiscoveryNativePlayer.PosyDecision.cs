using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using CavesOfOoo.Diagnostics;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        public const string PosyDepartureBody = "ef250f9bfaf948787728a42fa857f6a07615d0347eeb38ff2ae57d2acb617077";
        public const string PosyDepartureMeta = "fa190fad996f94c24b8165190de0067b0bd988ea894a3e0844d94c7e691e78d4";
        // These replay launchers must match both files from the first ordinary field arrival.
        public const string PosyHarvestBody = "03ee424230ef83c21ee1da2b6fda255280750cdff56502d7b4eb5d2577784c9e";
        public const string PosyHarvestMeta = "d8572f5b600aef3afa759539233ccdbbe4efb7d4b2a878251f3760f577c47b66";
        const string PosyHarvestIntent = "Show the first ripe pitchpod menu before examination, both highlighted choices, the physical yield, and the effect of picking or uprooting on the same retained field visit.";
        const string PosyHarvestLimits = "Scripted keyboard selection on an earned save. The driver knows the route and selects both rows in advance. Screens document what a player could see. Human understanding requires a separate observation.";
        string _posyHarvestMode;
        bool PosyHarvestBaseline => _posyHarvestMode == "posy-harvest-baseline";
        string[] PosyHarvestChecks => PosyHarvestBaseline
            ? new[] { "posy_decision_source", "posy_decision_menu", "posy_decision_custody" }
            : new[] { "posy_decision_source", "posy_decision_menu", "posy_decision_custody", "posy_decision_return" };
        bool PosyHarvestEvidence => HasYardCapture("posy-first-menu") && HasYardCapture("posy-full-yield-menu")
            && HasYardCapture("posy-yield-on-ground") && HasYardCapture("posy-yield-in-pack")
            && (PosyHarvestBaseline || HasYardCapture("posy-into-pack-menu"))
            && HasYardCapture(PosyHarvestBaseline ? "posy-before-harvest" : "posy-decision-resolved");

        public void InitializePosyHarvest(ScenarioContext context, string mode)
        {
            _posyHarvestMode = mode;
            _posyLeftTown = true; // The authenticated departure already includes the brief and pack choice.
            InitializePosyCamp(context, false, false);
        }

        void PosyDecisionRow(string stage, Entity crop)
        {
            var menu = _input.WorldActionMenuUI;
            var action = menu.HighlightedAction;
            _observations.Add(new { phase = "posy-first-harvest-menu", stage, tick = Tick, crop = crop.ID,
                selected = action?.Command, display = action?.Display, hint = menu.HighlightedHint, hintRows = menu.HintRows,
                rows = SillMenu.Select(row => new { row.Command, row.Display, row.Hint, row.IsDisabled }).ToArray(),
                recent = MessageLog.GetRecent(6).ToArray() });
            WriteReport();
        }

        IEnumerator PosyDecisionJourney(BootMenuController boot)
        {
            string quick = Path.Combine(_ownedRoot, CartGame, "Quick.sav.gz");
            string body = PosyHarvestBaseline ? PosyDepartureBody : PosyHarvestBody;
            string meta = PosyHarvestBaseline ? PosyDepartureMeta : PosyHarvestMeta;
            Require(boot?.IsActive == true && SaveGameService.SaveRootOverride == _ownedRoot
                && SaveGameService.FlushPendingSaves() && File.Exists(Path.Combine(UnityEngine.Application.dataPath, "..", ".design-lab-verification"))
                && HashFile(quick) == body && HashFile(HydroMetadataPath(quick)) == meta, "both authenticated harvest source files in the isolated save root");
            yield return Tap(Key.C);
            if (State == "AwaitingTalkDirection") yield return Tap(Key.Escape);
            yield return CloseNormal();
            _started = true;
            _connectedOriginalDaggerId = "2703";
            _posyTownCloakId = PosyCloak?.ID;
            Require(!DevMode.Enabled && Manager.WorldSeed == 65 && PosyPitchpodNote != null && _posyTownCloakId == "2705"
                && Packed("PitchpodResin") == 0 && Packed("PitchpodSeed") == 0
                && !PosyArt("CompositionSealed") && !PosyArt("YouWereHeld"), "original unresolved town work, worn cloak and empty resin stock");
            _observations.Add(new { phase = "posy-harvest-authentication", body, meta, tick = Tick, zone = Zone.ZoneID });
            if (PosyHarvestBaseline)
            {
                Require(Zone.ZoneID == PosyTownZone && Tick == 16740, "the original briefed departure");
                yield return PosyVisit(PosyPatchZone);
            }
            Require(Zone.ZoneID == PosyPatchZone, "the original field in the travel note");
            Entity[] Plants() => Zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "PitchpodCrop").ToArray();
            var original = Plants().Single(e => e.GetPart<CropPart>().GrowthStage == 2);
            string originalId = original.ID;
            if (PosyHarvestBaseline)
            {
                yield return PosyWalkTo(original, "first unexamined ripe pitchpod");
                yield return PosyBank("posy-before-harvest");
                original = Plants().Single(e => e.ID == originalId);
            }
            var bed = Zone.GetEntityCell(original);
            bool atDecision = CartAlive && bed?.IsVisible == true && SpatialQuery.Distance(Zone, Player, original) <= 1
                && original.GetPart<CropPart>().GrowthStage == 2 && State == "Normal";
            Check("posy_decision_source", atDecision);
            Require(atDecision, "adjacent to the same live ripe crop before opening its menu");
            PosyFieldPlant("decision-before-first-menu", original);
            int start = Tick;
            yield return OpenWorldOwnerMenu(original);
            var menu = _input.WorldActionMenuUI;
            bool first = menu.HighlightedAction?.Command == "PickRipeProduce" && !menu.HighlightedAction.IsDisabled;
            PosyDecisionRow("first highlight", original);
            yield return Capture("posy-first-menu");
            yield return Tap(Key.DownArrow);
            bool second = menu.HighlightedAction?.Command == "HarvestCultivatedCrop" && !menu.HighlightedAction.IsDisabled;
            PosyDecisionRow("one move down", original);
            yield return Capture("posy-full-yield-menu");
            bool offersShown = first && second;
            if (!PosyHarvestBaseline)
            {
                yield return Tap(Key.DownArrow);
                offersShown &= menu.HighlightedAction?.Command == "GatherCrop" && !menu.HighlightedAction.IsDisabled;
                PosyDecisionRow("two moves down", original);
                yield return Capture("posy-into-pack-menu");
                yield return Tap(Key.UpArrow);
            }
            Check("posy_decision_menu", offersShown && Tick == start);
            Require(offersShown && Tick == start, "the native harvest rows were highlighted on the same open menu before a turn was spent");

            bool pick = _posyHarvestMode != "posy-harvest-uproot";
            if (pick) yield return Tap(Key.UpArrow);
            Require(menu.HighlightedAction?.Command == (pick ? "PickRipeProduce" : "HarvestCultivatedCrop"), "the committed line is highlighted");
            yield return PosyWatchHarvest(PosyFinishDecision(original, bed, Plants(), pick, start));
        }

        // Nested field/town actions may reload the player or leave a death modal open.
        // Stop on the current traveler immediately after any lethal input.
        IEnumerator PosyWatchHarvest(IEnumerator journey)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(journey);
            try
            {
                while (stack.Count > 0 && !WetHurlerDead(Player))
                {
                    var action = stack.Peek();
                    if (!action.MoveNext()) (stack.Pop() as IDisposable)?.Dispose();
                    else if (action.Current is IEnumerator child) stack.Push(child);
                    else yield return action.Current;
                }
            }
            finally
            {
                while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose();
                if (WetHurlerDead(Player)) InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            }
            if (!WetHurlerDead(Player)) yield break;
            var rows = Diag.Snapshot(Diag.BufferCapacity);
            string lastAction = rows.LastOrDefault(r => r.Kind == DensityCampaignNativeEvidence.MarkerKind).TraceId;
            _observations.Add(new { phase = "posy-harvest-death", zone = Zone.ZoneID, tick = Tick, hp = Player.GetStatValue("Hitpoints"),
                lastKey = _keys.LastOrDefault(), remainingTonics = Packed("HealingTonic"), remainingMeat = Packed("DriedMeat"),
                recent = MessageLog.GetRecent(12).ToArray(), action = rows.SkipWhile(r => r.TraceId != lastAction).ToArray() });
            yield return Capture("posy-traveler-fell");
            Check("posy_decision_traveler_fell", false);
        }

        IEnumerator PosyHarvestDefense(string stage)
        {
            Entity Contact() => Threats(Zone).Where(e => Zone.GetEntityCell(e)?.IsVisible == true
                && SpatialQuery.Distance(Zone, Player, e) == 1 && e.GetPart<BrainPart>()?.Target == Player)
                .OrderBy(e => e.GetStatValue("Hitpoints")).ThenBy(e => e.ID, StringComparer.Ordinal).FirstOrDefault();
            for (int round = 0; round < 12; round++)
            {
                var target = Contact();
                if (target == null) yield break;
                yield return WheelMedicine(stage);
                target = Contact();
                if (target == null) yield break;
                var weapon = StartingBuildService.PrimaryHandWeapon(Player);
                Require(weapon?.ID == _connectedOriginalDaggerId && Owns(Player, weapon), "original equipped dagger for adjacent defense");
                var abilities = Player.GetPart<ActivatedAbilitiesPart>();
                var ability = new[] { "CommandFlurry", "CommandShank" }.Select(c => abilities.AbilityList.FirstOrDefault(a =>
                        a.Command == c && a.IsUsable && abilities.GetSlotForAbility(a.ID) >= 0 && abilities.GetSlotForAbility(a.ID) < 10))
                    .FirstOrDefault(a => a != null);
                var cell = Zone.GetOccupiedCells(target).First(c => Math.Max(Math.Abs(c.X - At.X), Math.Abs(c.Y - At.Y)) == 1);
                var direction = Direction(cell.X - At.X, cell.Y - At.Y);
                _observations.Add(new { phase = "posy-harvest-adjacent-defense", stage, tick = Tick, target = target.ID,
                    target.BlueprintName, hp = Player.GetStatValue("Hitpoints"), targetHp = target.GetStatValue("Hitpoints"),
                    weapon = weapon.ID, attack = ability?.Command ?? "ordinary bump", at = At.X + "," + At.Y,
                    targetAt = cell.X + "," + cell.Y, tonics = Packed("HealingTonic"), meat = Packed("DriedMeat") });
                if (ability != null)
                {
                    int slot = abilities.GetSlotForAbility(ability.ID);
                    yield return Tap(Shortcut(slot == 9 ? "Digit0" : "Digit" + (slot + 1)));
                    Require(State == "AwaitingDirection", "equipped dagger skill opened its directional targeting prompt");
                }
                yield return Paid(Tap(direction), "local", "posy-defense-" + (ability?.Command ?? "bump") + "-" + target.ID);
            }
            Require(Contact() == null, "after twelve paid defensive strikes a living aggressor still contests the harvest");
        }

        IEnumerator PosyCollectDrops(Entity[] drops)
        {
            yield return Tap(Key.G);
            if (State != "PickupOpen") yield break; // A single loose unit is normally taken immediately.
            var rows = (List<Entity>)Field(_input.PickupUI, "_items");
            Require(Field(_input.PickupUI, "_sourceContainer") == null && drops.All(rows.Contains),
                "every physical yield is offered by the ground picker");
            if (rows.All(drops.Contains))
                yield return Tap(Key.Tab);
            else
                foreach (var item in drops)
                {
                    int index = rows.IndexOf(item);
                    for (int moves = 0; (int)Field(_input.PickupUI, "_cursorIndex") != index; moves++)
                    {
                        Require(index >= 0 && moves <= rows.Count, "select only original ground yield in a mixed pile");
                        yield return Tap((int)Field(_input.PickupUI, "_cursorIndex") < index ? Key.DownArrow : Key.UpArrow);
                    }
                    yield return Tap(Key.Enter);
                }
            // Closing a partly collected ground pile is the paid input that settles all transfers.
            if (State == "PickupOpen") yield return Tap(Key.Escape);
        }

        IEnumerator PosyFinishDecision(Entity original, Cell bed, Entity[] plants, bool pick, int start)
        {
            var existing = bed.Objects.Select(e => e.ID).ToArray();
            var young = plants.Single(e => e != original && e.GetPart<CropPart>().GrowthStage < 2);
            int mapAtStart = _mapSteps;
            yield return Paid(Tap(Key.Enter), "local", pick ? "pick one from the highlighted line" : "uproot from the highlighted line");
            var drops = bed.Objects.Where(e => !existing.Contains(e.ID) &&
                (e.BlueprintName == "PitchpodResin" || e.BlueprintName == "PitchpodSeed")).ToArray();
            int resin = pick ? 1 : 2, seeds = pick ? 0 : 1;
            bool rooted = Zone.GetEntityCell(original) == bed && original.GetPart<CropPart>().GrowthStage == 1;
            bool harvest = drops.Where(e => e.BlueprintName == "PitchpodResin").Sum(Units) == resin
                && drops.Where(e => e.BlueprintName == "PitchpodSeed").Sum(Units) == seeds
                && (pick ? rooted : Zone.GetEntityCell(original) == null)
                && Packed("PitchpodResin") == 0 && Packed("PitchpodSeed") == 0;
            _observations.Add(new { phase = "posy-first-harvest-yield", pick, start, tick = Tick, original = original.ID,
                rooted, bed = bed.X + "," + bed.Y, drops = drops.Select(e => new { e.ID, e.BlueprintName, units = Units(e) }).ToArray(),
                recent = MessageLog.GetRecent(8).ToArray() });
            yield return Capture("posy-yield-on-ground");
            Require(harvest, "the selected row produced the expected physical units and retained or removed the original roots");
            if (!PosyHarvestBaseline)
            {
                yield return WheelMedicine("after the chosen harvest");
                yield return PosyHarvestDefense("defend before collecting");
            }
            yield return PosyRoute(c => c == bed, "collect the actual harvest");
            Require(CartAlive && At == bed, "traveler reached the physical harvest");
            if (PosyHarvestBaseline)
                yield return Paid(PenPickup(drops.Single()), "local", "collect " + drops[0].BlueprintName + " " + drops[0].ID);
            else
            {
                yield return PosyHarvestDefense("defend at the yield");
                yield return Paid(PosyCollectDrops(drops), "local", "collect the original ground yield together");
            }
            bool custody = Packed("PitchpodResin") == resin && Packed("PitchpodSeed") == seeds
                && drops.All(e => Zone.GetEntityCell(e) == null);
            PosyRecord("decision-yield-in-pack");
            yield return Capture("posy-yield-in-pack");
            Check("posy_decision_custody", custody);
            Require(custody, "all original harvest units accounted for in the traveler's pack");
            if (PosyHarvestBaseline) yield break;
            yield return PosyHarvestDefense("defend before working the roots");
            yield return WheelMedicine("prepare for the field work");
            if (pick) yield return PosyFinishSingleFromPick(original, plants, mapAtStart);
            else yield return PosyFinishFieldFromGather(young, bed);
            yield return PosyBank("posy-decision-resolved");
            Check("posy_decision_return", CartAlive && Zone.ZoneID == PosyTownZone && PosyArt("CompositionSealed")
                && !PosyArt("YouWereHeld") && PosyWornCloak?.HasPart<EnhancementLacquered>() == true
                && PosyWornCloak.GetPart<ArmorPart>().AV == 2);
        }
    }
}
