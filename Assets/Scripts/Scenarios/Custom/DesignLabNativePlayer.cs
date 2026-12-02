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
    /// <summary>Finite isolated native-key witness for the lab crafting chain.
    /// Controlled supplies and host entries do not establish ordinary discovery.</summary>
    public sealed class DesignLabNativePlayer : MonoBehaviour
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        readonly string runId = Guid.NewGuid().ToString("N");
        readonly List<string> checks = new List<string>(), screenshots = new List<string>();
        readonly List<object> observations = new List<object>();
        const int ExpectedChecks = 8;
        InputHandler input; Keyboard keyboard, oldKeyboard; InputSettings settings, oldSettings;
        bool oldBackground, cleaned, errorsFinalized, chainComplete; int failures, errors; string fatal;
        EntityFactory oldForgeFactory;
        System.Diagnostics.Stopwatch clock;
        public bool Finished { get; private set; }
        public int Failures => failures + errors + (Finished && !chainComplete ? 1 : 0);
        Entity Player => input.PlayerEntity;
        string State => Field(input, "_inputState").ToString();
        string DirectoryPath => Path.GetFullPath(Path.Combine(Application.dataPath, "../Docs/Verification/DesignLab/evidence/Native", runId));
        public void Initialize(ScenarioContext context)
        {
            Require(!string.IsNullOrEmpty(SaveGameService.SaveRootOverride), "isolated save launcher");
            clock = System.Diagnostics.Stopwatch.StartNew(); oldSettings = InputSystem.settings; settings = Instantiate(oldSettings);
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings = settings; oldBackground = Application.runInBackground; Application.runInBackground = true;
            oldForgeFactory = ForgePart.Factory;
            oldKeyboard = Keyboard.current; keyboard = InputSystem.AddDevice<Keyboard>(); StartCoroutine(RunSafely(Run()));
        }
        IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(.8f); input = FindFirstObjectByType<InputHandler>(); Require(input != null, "ordinary bootstrap");
            Require(((BootMenuController)Field(input, "_bootMenuController")).IsActive, "new-game menu");
            yield return Tap(Key.N); var build = (StartingBuildMenuController)Field(input, "_buildMenuController");
            Require(build.IsOpen, "build picker"); int classic = build.Model.Options.ToList().FindIndex(b => b.Id == "classic");
            Require(classic >= 0 && classic < 9, "Classic authored build"); yield return Tap((Key)Enum.Parse(typeof(Key), "Digit" + (classic + 1)));
            yield return Tap(Key.Enter); yield return new WaitForSecondsRealtime(.3f);
            Require(State == "Normal", "normal gameplay");
            Check("ordinary_classic_start", Player.GetProperty(StartingBuildService.PropertyName) == "classic" && !DebugInvincibility.IsEnabled(Player));
            BuildFixture(); yield return Capture("01-controlled-crafting-fixture");
            int startTick = input.TurnManager.TickCount;
            foreach (var step in new[] {
                ("ReleasedExtractionTool", "reclaim"), ("RecoveredIronBlank", "point"),
                ("IronSpikeComponent", "make_hand_sieve"), ("DryClaySpoil", "screen_size_grades") })
            {
                var item = Player.GetPart<InventoryPart>().Objects.Single(e => e.BlueprintName == step.Item1);
                var row = InventorySystem.GetActions(Player, item).Single(a => !a.IsDisabled
                    && a.Command.StartsWith("MaterialProcess|" + step.Item2 + "|", StringComparison.Ordinal));
                int tick = input.TurnManager.TickCount;
                yield return Tap(Key.I); Require(State == "InventoryOpen", "native inventory entry");
                yield return InventoryChoice(item, row.Command, "menu-" + step.Item2);
                Check(step.Item2 + "_spends_one_action", input.TurnManager.TickCount == tick + 10);
            }
            Check("finite_inputs_consumed", Count("ReleasedExtractionTool") == 0 && Count("IronSpikeComponent") == 0
                && Count("SalvagedTimber") == 0 && Count("KnotflaxCord") == 0 && Count("DryClaySpoil") == 0);
            Check("screening_retains_tool_and_produces_two_grades", Count("HandSieve") == 1 && Count("FireClay") == 2 && Count("CoarseGrit") == 1);
            Check("four_actions", input.TurnManager.TickCount == startTick + 40);
            chainComplete = true; yield return Capture("06-screened-clay-result"); WriteReport();
        }
        int Count(string bp) => Player.GetPart<InventoryPart>().Objects.Where(e => e.BlueprintName == bp).Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1);
        void BuildFixture()
        {
            var zone = input.CurrentZone;
            foreach (var entity in zone.GetAllEntities().ToArray())
                if (entity != Player) { input.TurnManager.RemoveEntity(entity); zone.RemoveEntity(entity); }
            zone.GenReservedCells.Clear();
            for (int x = 0; x < Zone.Width; x++) for (int y = 0; y < Zone.Height; y++)
            { zone.TileState.Clear(x, y); if (x > 0 && y > 0 && x < Zone.Width - 1 && y < Zone.Height - 1) zone.AddEntity(input.EntityFactory.CreateEntity("StoneFloor"), x, y); }
            Require(zone.MoveEntity(Player, 20, 12), "controlled player placement");
            ForgePart.Factory = input.EntityFactory;
            var pack = Player.GetPart<InventoryPart>();
            foreach (var item in pack.Objects.ToArray()) Require(pack.RemoveObject(item), "clear controlled pack");
            Entity Carry(string bp) { var e = input.EntityFactory.CreateEntity(bp); Require(e != null && pack.AddObject(e), "finite carried " + bp); return e; }
            Carry("ReleasedExtractionTool"); Carry("SalvagedTimber");
            Carry("KnotflaxCord").GetPart<StackerPart>().StackCount = 2; Carry("DryClaySpoil");
            Require(zone.AddEntity(input.EntityFactory.CreateEntity("TinkersForge"),21,12), "adjacent forge");
            input.CameraFollow?.SnapToPlayer(); ZoneRenderHooks.MarkFullDirty("DesignLabNative.ControlledFixture");
            for (int x = 16; x <= 25; x++) for (int y = 8; y <= 16; y++) { var cell = zone.GetCell(x, y); cell.IsVisible = cell.Explored = true; }
        }
        IEnumerator InventoryChoice(Entity item, string command, string capture)
        {
            // Public exact-owner host entry; row navigation and execution use real keyboard events.
            Require(input.InventoryUI.ReopenItemActionPopupFor(item), "inventory host entry");
            object popup = Field(input.InventoryUI, "_itemActionPopup"); var actions = (IList)Field(popup, "Actions");
            int wanted = -1; for (int i = 0; i < actions.Count; i++) if ((string)Field(actions[i], "Command") == command) wanted = i;
            Require(wanted >= 0, "inventory command " + command);
            yield return SelectRow(() => (int)Field(popup, "CursorIndex"), wanted); yield return Capture(capture); yield return Tap(Key.Enter);
            Require(State == "Normal", "paid inventory action returns to play");
        }
        string Snapshot() => JsonConvert.SerializeObject(new { tick = input.TurnManager.TickCount, energy = input.TurnManager.GetEnergy(Player), hp = Player.GetStatValue("Hitpoints"),
            drams = TradeSystem.GetDrams(Player), zone = input.CurrentZone.ZoneID, player = Player.ID,
            pack = Player.GetPart<InventoryPart>().Objects.Select(e => new { e.ID, count = e.GetPart<StackerPart>()?.StackCount }).ToArray(),
            effects = (Player.GetPart<StatusEffectsPart>()?.GetAllEffects() ?? Array.Empty<Effect>()).Select(e => new { e.ClassName, e.Duration }).ToArray() });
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
                fixture = "Ordinary N/Classic start. Controlled empty room, player repositioned; one salvage find, one timber, two cords and one clay spoil supplied beside a forge. Exact-owner popup host entry; row navigation and confirmation use native keys.",
                canVerify = "Four native-key processing selections, finite material consequences, one-action timing and six rendered captures.",
                cannotVerify = "Injected supplies do not establish ordinary acquisition, unaided discovery, difficulty, long-term enjoyment or novice comprehension. Save graph checks are in separate EditMode experiments."
            }, Formatting.Indented));
        }
        void Cleanup()
        {
            if (cleaned) return; cleaned = true;
            ForgePart.Factory = oldForgeFactory;
            if (keyboard != null) { InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.RemoveDevice(keyboard); }
            if (oldKeyboard != null && oldKeyboard.added) oldKeyboard.MakeCurrent();
            if (oldSettings != null) InputSystem.settings = oldSettings; if (settings != null) Destroy(settings); Application.runInBackground = oldBackground;
        }
        void OnDestroy() => Cleanup();
    }
}
