using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CavesOfOoo.Scenarios.Custom
{
    /// <summary>Finite native-input field witness. Generated stock is acquired normally after
    /// a disclosed approach transfer; controlled hazards and hunter are labelled.</summary>
    public sealed partial class DesignLabFieldPlayer : MonoBehaviour
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        readonly string runId = Guid.NewGuid().ToString("N");
        readonly List<string> checks = new List<string>(), screenshots = new List<string>();
        readonly List<object> observations = new List<object>();
        int ExpectedChecks => workFixture != null ? 9 : accessFixture != null ? 7 : generatedCaveTrial ? 8 : 15;
        bool generatedCaveTrial;
        InputHandler input; Keyboard keyboard, oldKeyboard; InputSettings settings, oldSettings;
        bool oldBackground, cleaned, errorsFinalized, chainComplete; int failures, errors; string fatal;
        Entity hunter; string standId, daggerId, bandageId; int soundX, soundY, corridorX, corridorY;
        Zone Zone => input.CurrentZone;
        Cell At => Zone.GetEntityCell(Player);
        OverworldZoneManager Manager => input.ZoneManager as OverworldZoneManager;
        System.Diagnostics.Stopwatch clock;
        public bool Finished { get; private set; }
        public int Failures => failures + errors + (Finished && !chainComplete ? 1 : 0);
        Entity Player => input.PlayerEntity;
        string State => Field(input, "_inputState").ToString();
        string DirectoryPath => Path.GetFullPath(Path.Combine(Application.dataPath, "../Docs/Verification/DesignLab/evidence/FieldNative", runId));
        public void Initialize(ScenarioContext context, bool generatedCave = false, string accessRecipeJson = null, string workRecipeJson = null)
        {
            generatedCaveTrial = generatedCave;
            if (!string.IsNullOrEmpty(accessRecipeJson))
            {
                Require(File.Exists(Path.Combine(Application.dataPath, "../.design-lab-verification")), "marked isolated access witness");
                accessFixture = JsonConvert.DeserializeObject<DesignLabAccessFixture>(accessRecipeJson);
                Require(accessFixture != null, "access recipe supplied"); accessFixture.Validate();
            }
            if (!string.IsNullOrEmpty(workRecipeJson))
            {
                Require(accessFixture == null && File.Exists(Path.Combine(Application.dataPath, "../.design-lab-verification")), "one marked isolated work witness");
                workFixture = JsonConvert.DeserializeObject<DesignLabWorkFixture>(workRecipeJson);
                Require(workFixture != null, "work recipe supplied"); workFixture.Validate();
            }
            Require(!string.IsNullOrEmpty(SaveGameService.SaveRootOverride), "isolated save launcher");
            clock = System.Diagnostics.Stopwatch.StartNew(); oldSettings = InputSystem.settings; settings = Instantiate(oldSettings);
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings = settings; oldBackground = Application.runInBackground; Application.runInBackground = true;
            oldKeyboard = Keyboard.current; keyboard = InputSystem.AddDevice<Keyboard>(); StartCoroutine(RunSafely(Run()));
        }
        IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(.8f); input = FindFirstObjectByType<InputHandler>(); Require(input != null, "ordinary bootstrap");
            Require(((BootMenuController)Field(input, "_bootMenuController")).IsActive, "new-game menu");
            if (workFixture != null) { yield return RunGeneratedWork(); chainComplete = true; WriteReport(); yield break; }
            if (accessFixture != null) { yield return ResumeGeneratedAccess(); chainComplete = true; WriteReport(); yield break; }
            yield return Tap(Key.N); var build = (StartingBuildMenuController)Field(input, "_buildMenuController");
            Require(build.IsOpen, "build picker"); int classic = build.Model.Options.ToList().FindIndex(b => b.Id == "classic");
            Require(classic >= 0 && classic < 9, "Classic authored build"); yield return Tap((Key)Enum.Parse(typeof(Key), "Digit" + (classic + 1)));
            yield return Tap(Key.Enter); yield return new WaitForSecondsRealtime(.3f);
            Require(State == "Normal", "normal gameplay");
            Check("ordinary_classic_start", Player.GetProperty(StartingBuildService.PropertyName) == "classic" && !DebugInvincibility.IsEnabled(Player));
            var dagger = Player.GetPart<InventoryPart>().Objects.Concat(Player.GetPart<InventoryPart>().EquippedItems.Values)
                .Distinct().Single(e => e.BlueprintName == "Dagger");
            daggerId = dagger.ID;
            if (generatedCaveTrial) { yield return RunGeneratedCave(dagger); chainComplete = true; WriteReport(); yield break; }
            var allotment = Manager.GetZone("Overworld.2.6.0");
            var stand = allotment.GetReadOnlyEntities().Single(e => e.BlueprintName == "LateKnotflaxStand");
            standId = stand.ID; var sourceCell = allotment.GetEntityCell(stand);
            var route = ApproachRoute(allotment, sourceCell);
            Require(route.Count >= 3, "three ordinary approach steps available beside original generated source");
            Transfer(allotment, route[0]);
            observations.Add(new { phase = "disclosed-approach-transfer", zone = Zone.ZoneID, standId,
                source = new[] { sourceCell.X, sourceCell.Y }, start = new[] { At.X, At.Y },
                route = route.Select(c => new[] { c.X, c.Y }).ToArray(), kit = Snapshot() });
            yield return Capture("01-generated-knotflax-approach");
            int beforeWalk = input.TurnManager.TickCount;
            foreach (var cell in route.Skip(1))
            { yield return Tap(Direction(cell.X - At.X, cell.Y - At.Y)); yield return Settled(); Require(At == cell, "native approach reaches next actual cell"); }
            Check("native_generated_source_approach", input.TurnManager.TickCount > beforeWalk && Zone.GetEntityCell(stand) == sourceCell
                && !stand.GetPart<HarvestablePart>().Harvested);
            var harvest = WorldInteractionSystem.GatherCellActions(stand, sourceCell, Player)
                .Single(a => !a.IsDisabled && a.Command.StartsWith("HarvestKnotflaxStems|", StringComparison.Ordinal));
            int beforeHarvest = input.TurnManager.TickCount;
            yield return WorldChoice(stand, harvest.Command, "02-real-stem-harvest-menu");
            Check("native_harvest_spends_original_stand", input.TurnManager.TickCount == beforeHarvest + 10
                && stand.GetPart<HarvestablePart>().Harvested && Zone.GetEntityCell(stand) == null && Count("KnotflaxCord") == 1);
            var cord = Player.GetPart<InventoryPart>().Objects.Single(e => e.BlueprintName == "KnotflaxCord");
            var recipe = InventorySystem.GetActions(Player, cord).Single(a => !a.IsDisabled && a.Command == "PrepareRecipe|bandage");
            int beforeCraft = input.TurnManager.TickCount;
            yield return InventoryChoice(cord, recipe.Command, "03-cord-competing-use-menu");
            var bandage = Player.GetPart<InventoryPart>().Objects.Single(e => e.BlueprintName == "KnotflaxBandage"); bandageId = bandage.ID;
            Check("native_craft_from_earned_cord", input.TurnManager.TickCount == beforeCraft + 10 && Count("KnotflaxCord") == 0 && Count("KnotflaxBandage") == 1);
            // Controlled stimuli isolate two distinct uses of the one earned dressing.
            Require(Player.ApplyEffect(new LiquidCoveredEffect("oil", 12)), "controlled twelve-unit oil coat");
            Require(Player.ApplyEffect(new BleedingEffect(50, "1d1", new System.Random(9))), "controlled persistent ordinary bleeding");
            var clean = InventorySystem.GetActions(Player, bandage).Single(a => !a.IsDisabled
                && a.Command.StartsWith("WickBody|", StringComparison.Ordinal) && a.Command.Split('|')[4] == Uri.EscapeDataString(Player.ID));
            int beforeClean = input.TurnManager.TickCount, hpBeforeClean = Player.GetStatValue("Hitpoints");
            yield return InventoryChoice(bandage, clean.Command, "04-bandage-sacrifice-menu");
            Check("native_cleanup_costs_earned_bandage", input.TurnManager.TickCount == beforeClean + 10 && Count("KnotflaxBandage") == 0
                && !Player.HasEffect<LiquidCoveredEffect>());
            Check("cleanup_keeps_bleeding_and_original_dagger", Player.HasEffect<BleedingEffect>()
                && Player.GetStatValue("Hitpoints") < hpBeforeClean && FindOwned(daggerId) == dagger);
            yield return Tap(Key.I); yield return Capture("05-actual-pack-after-sacrifice"); yield return Tap(Key.Escape); yield return Settled();
            yield return SaveReload("06-restored-harvest-and-sacrifice");
            Check("saved_source_and_bandage_stay_spent", !Zone.GetReadOnlyEntities().Any(e => e.ID == standId || e.BlueprintName == "LateKnotflaxStand")
                && Count("KnotflaxBandage") == 0 && FindOwned(daggerId) != null && !Player.HasEffect<LiquidCoveredEffect>());

            PrepareSoundFixture(); yield return Settled();
            var beforeIdle = Zone.GetEntityPosition(hunter);
            yield return Tap(Key.Period); yield return Settled();
            Check("quiet_hunter_baseline_blocks_hush_corridor", Zone.GetEntityPosition(hunter) == beforeIdle && hunter.GetPart<BrainPart>().Target == null
                && Zone.GetEntityCell(hunter) == Zone.GetCell(corridorX + 4, corridorY) && Zone.GetCell(corridorX + 4, corridorY).BlocksMovement(Player));
            yield return Capture("07-quiet-controlled-hunter");
            dagger = FindOwned(daggerId); Require(dagger != null, "original starter weapon still in own custody");
            yield return ReadDaggerGuidance(dagger); yield return ReadHunterGuidance();
            yield return InventoryChoice(dagger, "throw", "08-original-dagger-throw-menu", "ThrowTargeting");
            yield return SelectGroundAim();
            var cursor = (WorldCursorState)Field(input, "_worldCursorState");
            for (int n = 0; cursor.X != soundX || cursor.Y != soundY; n++)
            { Require(n < 30, "bounded native empty-ground aim"); yield return Tap(cursor.X < soundX ? Key.RightArrow : cursor.X > soundX ? Key.LeftArrow : cursor.Y < soundY ? Key.DownArrow : Key.UpArrow); }
            RequireGroundPreview(soundX, soundY);
            var beforeThrowHunter = Zone.GetEntityPosition(hunter);
            yield return Capture("09-empty-ground-landing-preview");
            int throwTick = input.TurnManager.TickCount;
            yield return Tap(Key.Enter); yield return Settled();
            var landed = Zone.GetReadOnlyEntities().SingleOrDefault(e => e.ID == daggerId);
            Check("native_throw_gives_up_exact_weapon", landed == dagger && FindOwned(daggerId) == null
                && Zone.GetEntityCell(landed)?.X == soundX && Zone.GetEntityCell(landed)?.Y == soundY && input.TurnManager.TickCount > throwTick);
            bool heardLanding = SoundValue("SoundX").ToString() == soundX.ToString()
                && SoundValue("SoundY").ToString() == soundY.ToString()
                && SoundValue("SoundZoneID")?.ToString() == Zone.ZoneID;
            int reactionWaits = 0;
            // A naturally pending WaitGoal may finish before AIBored runs. Do
            // not clear it: allow at most two actual paid waits and record cost.
            while (Zone.GetEntityPosition(hunter) == beforeThrowHunter && reactionWaits < 2)
            { reactionWaits++; yield return Tap(Key.Period); yield return Settled(); }
            observations.Add(new { phase = "native-clatter-reaction-latency", heardLanding, reactionWaits,
                tickBeforeThrow = throwTick, observedTick = input.TurnManager.TickCount,
                before = beforeThrowHunter, after = Zone.GetEntityPosition(hunter), sound = SoundSnapshot(),
                goal = hunter.GetPart<BrainPart>().PeekGoal()?.GetType().Name, energy = input.TurnManager.GetEnergy(hunter),
                boundary = "Pending ordinary goals retained. At most two real paid waits after the throw; no AI turn/energy injection." });
            Check("idle_hunter_investigates_landing", heardLanding && Zone.GetEntityPosition(hunter) != beforeThrowHunter
                && hunter.GetPart<BrainPart>().Target == null);
            yield return Capture("10-hunter-followed-the-clatter");
            string hunterId = hunter.ID, remembered = SoundSnapshot(); var priorHunter = hunter;
            yield return SaveReload("11-restored-landing-memory");
            hunter = Zone.GetReadOnlyEntities().Single(e => e.ID == hunterId);
            Check("saved_sound_memory_and_item_identity", hunter != priorHunter && SoundSnapshot() == remembered
                && Zone.GetReadOnlyEntities().Count(e => e.ID == daggerId) == 1 && FindOwned(daggerId) == null);
            for (int step = 1; step <= 5; step++)
            {
                var destination = Zone.GetCell(corridorX + step, corridorY);
                var beforeStep = CrossingState(destination);
                bool open = !destination.BlocksMovement(Player);
                if (open)
                {
                    yield return Tap(Key.RightArrow);
                    if (State == "Normal") yield return Settled();
                }
                bool reached = open && State == "Normal" && At == destination;
                observations.Add(new { phase = "native-hush-crossing-step", step, key = "RightArrow", open, reached,
                    before = beforeStep, after = CrossingState(destination) }); WriteReport();
                if (!reached) yield return Capture("12-crossing-abort-step-" + step);
                Require(open, "diversion opens the original obstructed route");
                Require(reached, "native hush-corridor step " + step + " (see recorded before/after and abort capture)");
            }
            Check("native_diversion_opens_blocked_crossing", At.X == corridorX + 5 && At.Y == corridorY
                && hunter.GetPart<BrainPart>().Target == null && Zone.GetEntityCell(hunter) != Zone.GetCell(corridorX + 4, corridorY));
            yield return Capture("12-crossed-the-opened-hush-corridor");
            // Existing Window=1 ticks and native speed115 make a bare footstep
            // phase-sensitive. Observe it without treating a miss as new-feature failure.
            var noisyStep = Zone.GetCell(At.X + 1, At.Y); Require(SafeCell(Zone, noisyStep), "off-lane bare footstep");
            yield return Tap(Key.RightArrow); yield return Settled();
            observations.Add(new { phase = "native-bare-step-timing", actorTick = Player.GetIntProperty(Noise.Property, int.MinValue),
                currentTick = WorldClock.CurrentTick, hunterSpeed = hunter.GetStatValue("Speed"), window = hunter.GetPart<HuntsBySoundPart>().Window,
                hunterTarget = hunter.GetPart<BrainPart>().Target?.ID, perceivedOnThisSchedulerPhase = hunter.GetPart<BrainPart>().Target == Player,
                boundary = "No speed/window/clock override. Live-target priority is separately tested when the prey is actually audible at the hunter's decision." });
            Check("ordinary_player_and_finite_finish", !DebugInvincibility.IsEnabled(Player) && Player.GetStatValue("Hitpoints") > 0
                && Count("KnotflaxBandage") == 0 && Zone.GetReadOnlyEntities().Count(e => e.ID == daggerId) == 1);
            chainComplete = true; WriteReport();
        }
        Entity FindOwned(string id) => Player.GetPart<InventoryPart>().Objects.Concat(Player.GetPart<InventoryPart>().EquippedItems.Values)
            .FirstOrDefault(e => e.ID == id);
        int Count(string bp) => Player.GetPart<InventoryPart>().Objects.Where(e => e.BlueprintName == bp).Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1);
        bool SafeCell(Zone zone, Cell cell) => cell != null && cell.X > 1 && cell.Y > 1 && cell.X < CavesOfOoo.Core.Zone.Width - 2 && cell.Y < CavesOfOoo.Core.Zone.Height - 2
            && !cell.BlocksMovement(Player) && !cell.Objects.Any(e => e.HasTag("Creature") || e.HasPart<LiquidPoolPart>() || e.HasPart<GasPoolPart>()
                || e.HasPart<TriggerOnStepPart>() || e.HasEffect<BurningEffect>()) && !zone.TileState.Has(cell.X, cell.Y);
        List<Cell> ApproachRoute(Zone zone, Cell source)
        {
            var directions = new[] { (x: 1, y: 0), (x: -1, y: 0), (x: 0, y: 1), (x: 0, y: -1) };
            var route = new List<Cell>();
            bool Extend(Cell cell)
            {
                if (!SafeCell(zone, cell) || cell == source || route.Contains(cell)) return false;
                route.Add(cell);
                if (route.Count == 4) return true;
                foreach (var d in directions) if (Extend(zone.GetCell(cell.X + d.x, cell.Y + d.y))) return true;
                route.RemoveAt(route.Count - 1); return false;
            }
            foreach (var direction in directions)
            {
                if (Extend(zone.GetCell(source.X + direction.x, source.Y + direction.y)))
                { route.Reverse(); return route; }
            }
            throw new InvalidOperationException("No unaltered four-cell approach to generated allotment source; do not replace the source or clear terrain.");
        }
        void Transfer(Zone destination, Cell cell)
        {
            Require(Zone.TryTransferEntityTo(Player, destination, cell.X, cell.Y), "disclosed approach transfer");
            typeof(InputHandler).GetMethod("HandleZoneTransition", Fields).Invoke(input, new object[] {
                new ZoneTransitionResult { Success = true, NewZone = destination, NewPlayerX = cell.X, NewPlayerY = cell.Y } });
            input.CameraFollow?.SnapToPlayer(); ZoneRenderHooks.MarkFullDirty("DesignLabField.Approach");
        }
        void PrepareSoundFixture()
        {
            Cell chosen = null; int traceProbes = 0;
            var dagger = FindOwned(daggerId); Require(dagger != null, "original dagger for controlled geometry trace");
            for (int y = 4; y < CavesOfOoo.Core.Zone.Height - 5 && chosen == null; y++) for (int x = 4; x < CavesOfOoo.Core.Zone.Width - 8 && chosen == null; x++)
            {
                bool safe = true;
                for (int dx = -1; dx <= 6 && safe; dx++) for (int dy = -2; dy <= 4 && safe; dy++) safe = SafeCell(Zone, Zone.GetCell(x + dx, y + dy));
                if (safe && !Zone.GetReadOnlyEntities().Any(e => e != Player && e.HasTag("Creature") && SpatialQuery.DistanceToCell(Zone, e, x + 4, y + 1) <= 12))
                {
                    // Controlled setup only. The production trace requires an
                    // actor in the zone; temporarily place then restore without
                    // advancing time, firing a movement action or changing props.
                    var original = At; ThrowTraceResult trace;
                    Require(Zone.MoveEntity(Player, x, y), "temporary controlled source trace placement");
                    try { trace = ThrowTrajectory.Trace(Zone, Player, dagger, ThrowIntent.Ground(x + 2, y + 3), HandlingService.GetThrowRange(Player, dagger)); }
                    finally { Require(Zone.MoveEntity(Player, original.X, original.Y), "restore controlled source trace placement"); }
                    traceProbes++;
                    bool clear = trace.RestCell == Zone.GetCell(x + 2, y + 3) && trace.HitEntity == null && !trace.BlockedBySolid && !trace.AmbiguousContact;
                    if (clear) chosen = Zone.GetCell(x, y);
                    else observations.Add(new { phase = "controlled-ground-trace-rejected", origin = new[] { x, y },
                        landing = new[] { x + 2, y + 3 }, hit = trace.HitEntity?.BlueprintName,
                        rest = trace.RestCell == null ? null : new[] { trace.RestCell.X, trace.RestCell.Y } });
                }
            }
            Require(chosen != null, "unaltered open geometry without another nearby creature");
            Require(Zone.MoveEntity(Player, chosen.X, chosen.Y), "disclosed local sound-fixture placement");
            corridorX = chosen.X; corridorY = chosen.Y;
            var walls = new HashSet<(int x, int y)>();
            for (int dx = -1; dx <= 6; dx++) { walls.Add((chosen.X + dx, chosen.Y - 1)); walls.Add((chosen.X + dx, chosen.Y + 4)); }
            for (int dy = 0; dy <= 3; dy++) walls.Add((chosen.X - 1, chosen.Y + dy));
            for (int dy = 1; dy <= 3; dy++) { walls.Add((chosen.X + 4, chosen.Y + dy)); walls.Add((chosen.X + 6, chosen.Y + dy)); }
            foreach (var wall in walls) Require(Zone.AddEntity(input.EntityFactory.CreateEntity("StoneWall"), wall.x, wall.y), "disclosed controlled corridor wall");
            for (int dx = 0; dx <= 5; dx++) Require(Zone.AddEntity(input.EntityFactory.CreateEntity("HushStripLaid"), chosen.X + dx, chosen.Y), "disclosed supplied hush lane");
            hunter = input.EntityFactory.CreateEntity("PaleStalker"); Require(hunter != null, "authored sound hunter");
            var brain = hunter.GetPart<BrainPart>(); brain.Wanders = brain.WandersRandomly = false; brain.CurrentZone = Zone; brain.Rng = new System.Random(5);
            Require(Zone.AddEntity(hunter, chosen.X + 4, chosen.Y), "controlled hunter placement"); input.TurnManager.AddEntity(hunter);
            soundX = chosen.X + 2; soundY = chosen.Y + 3;
            input.CameraFollow?.SnapToPlayer(); ZoneRenderHooks.MarkFullDirty("DesignLabField.SoundFixture");
            observations.Add(new { phase = "disclosed-sound-fixture", hunter = hunter.ID, player = new[] { At.X, At.Y },
                hunterAt = Zone.GetEntityPosition(hunter), landing = new[] { soundX, soundY }, traceProbes,
                notes = "One PaleStalker added, idle wandering disabled; corridor walls and six laid hush strips supplied. Existing ground/actors retained, original starter dagger only. Temporary restored setup placements permit production ground-trajectory screening without advancing time; no props removed. Baseline hush route blocked by the idle creature; decoy opens it." });
        }
        IEnumerator SelectGroundAim()
        {
            Require(State == "ThrowTargeting", "native throw selection open");
            var cursor = (WorldCursorState)Field(input, "_worldCursorState");
            if (!cursor.ThrowGroundAim) yield return Tap(Key.Tab);
            Require(cursor.ThrowGroundAim, "native Tab selects actual Ground aim");
        }
        object CrossingState(Cell destination) => new { state = State, snapshot = Snapshot(),
            intended = new[] { destination.X, destination.Y },
            destinationOccupants = destination.Occupants.Select(e => new { e.ID, e.BlueprintName,
                solid = e.HasTag("Solid") || e.GetPart<PhysicsPart>()?.Solid == true,
                footprint = e.HasPart<SpatialFootprintPart>(), trigger = e.HasPart<TriggerOnStepPart>() }).ToArray(),
            secondsSinceLastInputMove = Time.time - (float)Field(input, "_lastMoveTime"),
            configuredMoveRepeatDelay = input.MoveRepeatDelay,
            blockingFx = input.ZoneRenderer.WorldFx?.HasBlockingFx == true };
        void RequireGroundPreview(int x, int y)
        {
            var cursor = (WorldCursorState)Field(input, "_worldCursorState");
            var trace = cursor.ThrowPreview?.Trace;
            Require(cursor.ThrowGroundAim && cursor.X == x && cursor.Y == y && trace != null
                && trace.Intent?.Kind == ThrowAimKind.Ground && trace.Intent.X == x && trace.Intent.Y == y
                && !trace.Uncertain && !trace.AmbiguousContact && trace.HitEntity == null
                && trace.RestCell == Zone.GetCell(x, y), "actual native Ground preview reaches the intended clear landing");
            observations.Add(new { phase = "native-ground-preview", cursor = new[] { cursor.X, cursor.Y },
                intent = trace.Intent.Kind.ToString(), rest = new[] { trace.RestCell.X, trace.RestCell.Y },
                description = cursor.ThrowPreview.Description, boundary = "Ground mode selected with native Tab; preview state is read only." });
        }
        object SoundValue(string name) => typeof(HuntsBySoundPart).GetField(name).GetValue(hunter.GetPart<HuntsBySoundPart>());
        string SoundSnapshot() => JsonConvert.SerializeObject(new { zone = SoundValue("SoundZoneID"), x = SoundValue("SoundX"), y = SoundValue("SoundY"),
            tick = SoundValue("SoundTick"), remaining = SoundValue("InvestigationRemaining") });
        IEnumerator SaveReload(string capture)
        {
            var oldPlayer = Player; string id = Player.ID, savedHunterId = hunter?.ID; int tick = input.TurnManager.TickCount;
            yield return Tap(Key.F5); yield return Settled();
            Require(SaveGameService.GetSaveInfo("Quick")?.ActiveZoneID == Zone.ZoneID && MessageLog.GetLast() == "Game saved.", "native F5 writes actual checkpoint");
            yield return Tap(Key.F6); double started = Time.realtimeSinceStartupAsDouble;
            while (ReferenceEquals(Player, oldPlayer)) { Require(Time.realtimeSinceStartupAsDouble - started < 15, "native F6 replaces graph"); yield return null; }
            yield return Settled(); Require(Player.ID == id && input.TurnManager.TickCount == tick, "native load preserves saved identity and clock");
            if (savedHunterId != null) hunter = Zone.GetReadOnlyEntities().Single(e => e.ID == savedHunterId);
            yield return Capture(capture);
        }
        static Key Direction(int x, int y)
        { if (x == 1 && y == 0) return Key.RightArrow; if (x == -1 && y == 0) return Key.LeftArrow; if (x == 0 && y == 1) return Key.DownArrow; if (x == 0 && y == -1) return Key.UpArrow; throw new InvalidOperationException("cardinal one-step route required"); }
        IEnumerator Settled()
        {
            double start = Time.realtimeSinceStartupAsDouble;
            while (State != "Normal" || input.ZoneRenderer.WorldFx?.HasBlockingFx == true)
            { Require(Time.realtimeSinceStartupAsDouble - start < 12, "native input settles"); yield return null; }
            yield return null;
        }
        IEnumerator WorldChoice(Entity owner, string command, string capture, string expectedState = "Normal")
        {
            var returnState = typeof(InputHandler).GetField("_worldActionMenuReturnState", Fields); returnState.SetValue(input, Enum.Parse(returnState.FieldType, "Normal"));
            typeof(InputHandler).GetMethod("OpenWorldActionMenuFor", Fields).Invoke(input, new object[] { owner, Zone.GetEntityCell(owner), false });
            var menu = input.WorldActionMenuUI; Require(menu.IsOpen, "exact generated source menu host entry");
            var actions = (List<InventoryAction>)Field(menu, "_actions"); int wanted = actions.FindIndex(a => a.Command == command);
            Require(wanted >= 0, "offered world command " + command);
            yield return SelectRow(() => (int)Field(menu, "_cursorIndex"), wanted); yield return Capture(capture); yield return Tap(Key.Enter);
            Require(State == expectedState, "world selection returns expected state " + expectedState);
            if (expectedState == "Normal") yield return Settled();
        }
        IEnumerator InventoryChoice(Entity item, string command, string capture, string expectedState = "Normal")
        {
            yield return Tap(Key.I); Require(State == "InventoryOpen", "native inventory entry");
            // Public exact-owner host entry; row navigation and execution use real keyboard events.
            Require(input.InventoryUI.ReopenItemActionPopupFor(item), "inventory host entry");
            object popup = Field(input.InventoryUI, "_itemActionPopup"); var actions = (IList)Field(popup, "Actions");
            int wanted = -1; for (int i = 0; i < actions.Count; i++) if ((string)Field(actions[i], "Command") == command) wanted = i;
            Require(wanted >= 0, "inventory command " + command);
            yield return SelectRow(() => (int)Field(popup, "CursorIndex"), wanted); yield return Capture(capture); yield return Tap(Key.Enter);
            Require(State == expectedState, "inventory selection returns expected state " + expectedState);
            if (expectedState == "Normal") yield return Settled();
        }
        string Snapshot() => JsonConvert.SerializeObject(new { tick = input.TurnManager.TickCount, energy = input.TurnManager.GetEnergy(Player), hp = Player.GetStatValue("Hitpoints"),
            drams = TradeSystem.GetDrams(Player), zone = input.CurrentZone.ZoneID, player = Player.ID,
            position = new[] { At.X, At.Y },
            pack = Player.GetPart<InventoryPart>().Objects.Select(e => new { e.ID, e.BlueprintName, count = e.GetPart<StackerPart>()?.StackCount }).ToArray(),
            equipped = Player.GetPart<InventoryPart>().EquippedItems.Values.Distinct().Select(e => new { e.ID, e.BlueprintName }).ToArray(),
            hunter = hunter == null ? null : new { hunter.ID, position = Zone.GetEntityPosition(hunter), target = hunter.GetPart<BrainPart>()?.Target?.ID },
            effects = (Player.GetPart<StatusEffectsPart>()?.GetAllEffects() ?? Array.Empty<Effect>()).Select(e => new { e.ClassName, e.Duration }).ToArray(),
            messages = MessageLog.GetRecentEntries(8).Select(e => e.Text).ToArray() });
        IEnumerator SelectRow(Func<int> cursor, int wanted)
        { Require(wanted >= 0, "selected row exists"); int guard = 150; while (cursor() != wanted && guard-- > 0) yield return Tap(cursor() < wanted ? Key.DownArrow : Key.UpArrow); Require(cursor() == wanted, "native navigation reached row"); }
        IEnumerator Tap(Key key)
        {
            yield return new WaitForSecondsRealtime(.12f); keyboard.MakeCurrent(); InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null; yield return new WaitForSecondsRealtime(.06f);
        }
        IEnumerator Capture(string name)
        { yield return new WaitForSecondsRealtime(.2f); yield return new WaitForEndOfFrame(); Directory.CreateDirectory(DirectoryPath); string path = Path.Combine(DirectoryPath, name + ".png"); DensityNativeScreenshot.CaptureToFile(path); screenshots.Add(path); observations.Add(new { name, state = State, snapshot = Snapshot() }); WriteReport(); }
        IEnumerator RunSafely(IEnumerator routine)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(routine);
            try
            {
                while (stack.Count > 0)
                {
                    bool moved = false; object current = null; Exception error = null;
                    try { moved = stack.Peek().MoveNext(); if (moved) current = stack.Peek().Current; } catch (Exception e) { error = e; }
                    if (error != null) { fatal = error.ToString(); Check("precondition", false); break; }
                    if (!moved) { (stack.Pop() as IDisposable)?.Dispose(); continue; }
                    if (current is IEnumerator child) { stack.Push(child); continue; } yield return current;
                }
            }
            finally { while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose(); Cleanup(); Finished = true; WriteReport(); }
        }
        void Check(string name, bool pass) { checks.Add((pass ? "PASS " : "FAIL ") + name); if (!pass) failures++; WriteReport(); }
        static void Require(bool value, string reason) { if (!value) throw new InvalidOperationException(reason); }
        static object Field(object owner, string name) => owner.GetType().GetField(name, Fields).GetValue(owner);
        public void SetUnexpectedErrors(int count) { errors = count; errorsFinalized = true; WriteReport(); }
        public void Abort(string reason) { fatal = reason; failures++; StopAllCoroutines(); Cleanup(); Finished = true; WriteReport(); }
        void WriteReport()
        {
            Directory.CreateDirectory(DirectoryPath); File.WriteAllText(Path.Combine(DirectoryPath, "report.json"), JsonConvert.SerializeObject(new {
                runId, complete = Finished && errorsFinalized && Failures == 0 && checks.Count == ExpectedChecks && chainComplete,
                failures = Failures, errors, fatal, seconds = clock?.Elapsed.TotalSeconds, checks, observations, screenshots,
                fixture = workFixture != null ? WorkFixtureDescription : accessFixture != null ? AccessFixtureDescription : generatedCaveTrial ? CaveFixture : "Ordinary N/Classic start, original dagger. Disclosed approach transfer to generated Overworld.2.6.0 stand then native walk/harvest/craft. No cord/bandage grant. Controlled oil12 and bleed50/1d1 applied; one selected local relocation after restored setup-only production trajectory probes, controlled corridor walls, six laid hush strips and authored PaleStalker with idle wandering disabled for sound geometry. Existing ground and original actors retained. Exact-owner menu host entry scripted; row selection/confirmation, throw aiming, waiting, movement and F5/F6 use native keys.",
                canVerify = workFixture != null ? WorkCanVerify : accessFixture != null ? AccessCanVerify : generatedCaveTrial ? CaveCanVerify : "Generated finite prerequisite acquisition after approach transfer, actual harvest/craft/cleanup costs and distinct conditions, original equipped weapon thrown through targeting, idle sound investigation creates a usable crossing through a previously blocked hush lane, exact saved source depletion/item identity/memory. Bare-step perception timing is observational, not guaranteed priority evidence.",
                cannotVerify = workFixture != null ? WorkCannotVerify : accessFixture != null ? AccessCannotVerify : generatedCaveTrial ? CaveCannotVerify : "No full starting-world journey, naturally encountered oil/hunter, human understanding/enjoyment, cave encounter balance or separate application restart. F6 is an in-session production graph reload. Native row host entry is assisted, not uncoached discovery."
            }, Formatting.Indented));
        }
        void Cleanup()
        {
            if (cleaned) return; cleaned = true;
            if (keyboard != null) { InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.RemoveDevice(keyboard); }
            if (oldKeyboard != null && oldKeyboard.added) oldKeyboard.MakeCurrent();
            if (oldSettings != null) InputSystem.settings = oldSettings; if (settings != null) Destroy(settings); Application.runInBackground = oldBackground;
        }
        void OnDestroy() => Cleanup();
    }
}
