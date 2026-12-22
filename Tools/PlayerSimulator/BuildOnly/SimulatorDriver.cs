using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using CavesOfOoo;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Build-only input and receipts. Never install in the source checkout.
[DefaultExecutionOrder(31000)]
public sealed class SimulatorDriver : MonoBehaviour
{
    [DllImport("/usr/lib/libSystem.B.dylib")] static extern IntPtr realpath(string path, IntPtr dest);
    [DllImport("/usr/lib/libSystem.B.dylib")] static extern void free(IntPtr p);
    [DllImport("/usr/lib/libSystem.B.dylib")] static extern int getpid();
    static string Env(string name) => Environment.GetEnvironmentVariable(name);
    static bool Canonical(string path)
    {
        IntPtr p = realpath(path, IntPtr.Zero);
        try { return p != IntPtr.Zero && Marshal.PtrToStringAnsi(p) == path; }
        finally { if (p != IntPtr.Zero) free(p); }
    }

    static string directory, launch, root;
    static void Guard()
    {
        root = Application.persistentDataPath;
        launch = Env("SIM_LAUNCH");
        directory = Env("COO_KEY_DRIVER");
        string bundle = Application.identifier;
        if (Application.isBatchMode || !string.IsNullOrEmpty(SaveGameService.SaveRootOverride)
            || bundle != Env("SIM_BUNDLE") || !bundle.StartsWith("com.cavesofooo.playersim.")
            || Application.productName != Env("COO_BUILD_PRODUCT")
            || root != Env("SIM_ROOT") || Path.GetFileName(root) != bundle
            || !Canonical(root) || !Canonical(Path.Combine(root, "Saves"))
            || !Canonical(directory) || directory != Env("COO_KEYS")
            || File.ReadAllText(Path.Combine(root, ".sim-owner")) != Env("SIM_OWNER")
            || !Guid.TryParseExact(launch, "N", out _))
            throw new Exception("Unsafe launch");
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void BeforeBoot()
    {
        // GameBootstrap discovers saves in Start. A queued Quit alone could allow Start.
        try { Guard(); }
        catch { Environment.Exit(79); throw; }
        AudioListener.volume = 0;
        AudioListener.pause = true;
        Application.runInBackground = true;
        Application.targetFrameRate = 30;
        var go = new GameObject("SimulatorDriver");
        DontDestroyOnLoad(go);
        go.AddComponent<SimulatorDriver>();
    }

    [Serializable] class Hello
    {
        public string launch, root, bundle, product;
        public int pid, width, height;
        public bool batch, muted;
    }
    [Serializable] class Command
    {
        public string launch, kind;
        public int batch;
        public string[] keys;
        public Schedule diagnostic;
    }
    [Serializable] class Schedule
    {
        public string anchor;
        public int age, phase;
        public bool variants, target;
        public float fixedAmbient;
    }
    [Serializable] class ScreenSample
    {
        public string ui, sha256;
        public double at, modeSince, guideSince;
        public int tick, phase, journal;
        public float ambient;
        public bool guide, pause, drops, wet, stable, saving, effect, readyTurn;
    }
    [Serializable] class WaitRecord
    {
        public int version = 2;
        public double start, deadline, captured, elapsed;
        public bool sawSave, sawEffect, sawTurn;
        public string reason, status;

        public void Note(bool save, bool effect, bool turn)
        {
            sawSave |= save;
            sawEffect |= effect;
            sawTurn |= !turn;
        }

        public void Finish(Receipt final)
        {
            Note(final.pending, final.fx, final.turn);
            captured = final.visual.at;
            elapsed = captured - start;
            reason = string.Join("+", new[] { sawSave ? "save" : "", sawEffect ? "effect" : "",
                sawTurn ? "turn" : "" }.Where(x => x.Length > 0));
            if (reason == "") reason = "none";
            status = captured >= deadline ? "timed_out" :
                final.pending || final.fx || !final.turn ? "pending" : "settled";
        }
    }
    [Serializable] class InputReceipt
    {
        public string launch, ui;
        public int batch, tick;
        public string[] keys;
        public double queued, down, up, anchorAt;
        public ScreenSample before;
        public bool pressed, released;
    }
    [Serializable] class Receipt
    {
        public string launch, sha256, status, game, build, character, zone, lastGame, discovered, ui, settings;
        public string[] keys, inventory, pools;
        public int batch, seed, tick, x, y, slot, drams, hp;
        public double clock;
        public bool pending, focused, stable, fx, turn;
        public WaitRecord wait;
        public ScreenSample visual;
        public ScreenSample[] variants;
    }

    InputHandler input;
    GameBootstrap bootstrap;
    Keyboard keyboard;
    static double Clock => Time.realtimeSinceStartupAsDouble;
    static object Field(object instance, string name) =>
        instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(instance);
    string Ui => Field(input, "_inputState").ToString();
    int Tick => input.TurnManager?.TickCount ?? -1;
    bool Effect => Ui == "WaitingForFxResolution" ||
        (input.ZoneRenderer && input.ZoneRenderer.isActiveAndEnabled && input.ZoneRenderer.HasBlockingFx);
    bool Turn => ((StartingBuildMenuController)Field(input, "_buildMenuController")).IsOpen ||
        ((BootMenuController)Field(input, "_bootMenuController")).IsActive ||
        ((DeathScreenController)Field(input, "_deathScreenController")).IsActive ||
        (input.TurnManager != null && input.TurnManager.WaitingForInput &&
         input.TurnManager.CurrentActor == input.PlayerEntity);

    // These are sampling clocks, not a claim about when a handler acted.
    double modeSince = -1, guideSince = -1, previousCapture = -1;
    string lastMode;
    bool lastGuide;
    bool Guide
    {
        get
        {
            if (!input.QuestLogUI) return false;
            var panel = Field(input.QuestLogUI, "_guidePanel") as Component;
            return panel && panel.gameObject.activeInHierarchy;
        }
    }

    void LateUpdate()
    {
        if (!input) return;
        string mode = Ui;
        if (lastMode != mode) { modeSince = Clock; lastMode = mode; }
        bool guide = Guide;
        if (guide && !lastGuide) guideSince = Clock;
        lastGuide = guide;
        if (overridePhase >= 0) ApplyPhase();
    }

    static string Hash(byte[] data)
    {
        using var h = SHA256.Create();
        return BitConverter.ToString(h.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
    }

    object Rain => input.ZoneRenderer ? Field(input.ZoneRenderer, "_rain") : null;
    ScreenSample Capture(string name)
    {
        var rng = UnityEngine.Random.state;
        var rain = Rain;
        var drops = rain == null ? null : Field(rain, "view") as MeshRenderer;
        var ground = rain == null ? null : Field(rain, "sheet") as SpriteRenderer;
        var s = new ScreenSample {
            tick = Tick, ui = Ui, modeSince = modeSince, guideSince = guideSince, guide = Guide,
            pause = input.PauseMenuUI && input.PauseMenuUI.IsOpen,
            journal = input.QuestLogUI && input.QuestLogUI.IsOpen ? (int)Field(input.QuestLogUI, "_section") : -1,
            drops = drops && drops.enabled, wet = ground && ground.enabled,
            phase = rain == null ? -1 : (int)(long)Field(rain, "lastFrame"),
            ambient = input.ZoneRenderer ? (float)Field(input.ZoneRenderer, "_ambientTimer") : 0,
            saving = SaveGameService.HasPendingSave, effect = Effect, readyTurn = Turn,
            at = Clock
        };
        var texture = ScreenCapture.CaptureScreenshotAsTexture();
        byte[] png = texture.EncodeToPNG();
        Destroy(texture);
        Write(name, png);
        s.sha256 = Hash(png);
        s.stable = Tick == s.tick && Ui == s.ui && rng.Equals(UnityEngine.Random.state);
        return s;
    }

    // Scripted stills only. Keep the game's weather selection, wet sheet, fog and gameplay FX.
    // At each camera exposure use the actual drop renderer at the specified presentation phase.
    int overridePhase = -1;
    bool hideDrops, hadDrops;
    long naturalPhase;

    void PresentPhase(object rain, long phase)
    {
        var method = rain.GetType().GetMethod("Present", BindingFlags.Instance | BindingFlags.NonPublic);
        method.Invoke(rain, new object[] {
            input.CurrentZone, WorldClock.CurrentTick, (phase + .25) / 30d, false
        });
    }

    void ApplyPhase()
    {
        var rain = Rain;
        naturalPhase = -1;
        if (rain == null || !(bool)Field(rain, "wet")) return;
        if (Field(rain, "current") != input.CurrentZone) throw new Exception("Unmatched rain scene");
        var renderer = (MeshRenderer)Field(rain, "view");
        hadDrops = renderer.enabled;
        naturalPhase = (long)Field(rain, "lastFrame");
        var rng = UnityEngine.Random.state;
        int turn = Tick;
        PresentPhase(rain, overridePhase);
        if (hideDrops) renderer.enabled = false;
        if (Tick != turn || !rng.Equals(UnityEngine.Random.state)) throw new Exception("Unsafe render");
    }

    IEnumerator Variants(Receipt r, Schedule schedule)
    {
        var zone = input.ZoneRenderer;
        var timer = zone.GetType().GetField("_ambientTimer", BindingFlags.Instance | BindingFlags.NonPublic);
        var motes = Field(zone, "_ambientMotesRenderer") as Behaviour;
        bool running = motes && motes.enabled;
        if (running) motes.enabled = false;
        int phase = schedule.phase == 0 ? (int)(Time.unscaledTimeAsDouble * 30) + 120 : schedule.phase;
        r.variants = new ScreenSample[4];
        try
        {
            // B fixed rain, C hidden mesh, D fixed rain and fixed water phase.
            // R repeats the original phase to detect incidental differences during the burst.
            for (int i = 0; i < 4; ++i)
            {
                yield return null;
                float real = (float)timer.GetValue(zone) + Time.deltaTime;
                float selected = i == 2 ? schedule.fixedAmbient : r.visual.ambient;
                timer.SetValue(zone, selected - Time.deltaTime);
                overridePhase = i == 3 ? Math.Max(0, r.visual.phase) : phase;
                hideDrops = i == 1;
                naturalPhase = -1;
                try
                {
                    yield return new WaitForEndOfFrame();
                    var sample = Capture("variant." + r.batch + "." + "BCDR"[i] + ".png");
                    r.variants[i] = sample;
                    r.stable &= sample.stable && sample.tick == r.tick && sample.ui == r.ui;
                }
                finally
                {
                    overridePhase = -1;
                    timer.SetValue(zone, real);
                    if (naturalPhase >= 0)
                    {
                        PresentPhase(Rain, naturalPhase);
                        ((MeshRenderer)Field(Rain, "view")).enabled = hadDrops;
                    }
                }
            }
        }
        finally
        {
            if (running) motes.enabled = true;
        }
    }

    static void Write(string name, object data)
    {
        string path = Path.Combine(directory, name);
        using (var f = new FileStream(path + ".part", FileMode.CreateNew, FileAccess.Write))
        {
            byte[] bytes = data as byte[] ?? System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(data));
            f.Write(bytes, 0, bytes.Length);
            f.Flush(true);
        }
        File.Move(path + ".part", path);
    }

    IEnumerator Start()
    {
        var settings = Instantiate(InputSystem.settings);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = settings;
        keyboard = InputSystem.AddDevice<Keyboard>();
        yield return null;
        yield return new WaitForSecondsRealtime(1);
        input = FindFirstObjectByType<InputHandler>();
        bootstrap = FindFirstObjectByType<GameBootstrap>();
        Guard();
        if (input == null || bootstrap == null) yield break;
        Write("ready", new Hello { launch=launch, root=root, bundle=Application.identifier,
            product=Application.productName, pid=getpid(), width=Screen.width, height=Screen.height,
            batch=Application.isBatchMode, muted=AudioListener.volume == 0 && AudioListener.pause });
        bool blocked = false, observed = false;
        for (int n = 1; ; ++n)
        {
            string file = Path.Combine(directory, "command." + n);
            while (!File.Exists(file)) yield return null;
            var c = JsonUtility.FromJson<Command>(File.ReadAllText(file));
            if (c.launch != launch || c.batch != n || c.keys == null) yield break;
            if (blocked && c.kind != "quit" && c.kind != "observe") yield break;
            if (c.kind == "observe")
            {
                if (!blocked || observed || c.keys.Length != 0) yield break;
                observed = true;
            }
            Schedule schedule = c.diagnostic;
            if (c.kind == "tap")
            {
                if (c.keys.Length < 1 || c.keys.Length > 2) yield break;
                var keys = c.keys.Select(s => (Key)Enum.Parse(typeof(Key), s)).ToArray();
                double anchor = -1;
                if (schedule != null && schedule.age > 0)
                {
                    if (schedule.age > 18) yield break;
                    anchor = schedule.anchor == "guide" ? guideSince : modeSince;
                    double target = (anchor < 0 ? previousCapture : anchor) + schedule.age;
                    while (Clock < target) yield return null;
                }
                yield return new WaitForEndOfFrame();
                var pre = Capture("before." + n + ".png");
                if (!pre.stable) yield break;
                keyboard.MakeCurrent();
                var ev = new InputReceipt { launch=launch, batch=n, keys=c.keys, ui=Ui, tick=Tick,
                    before=pre, anchorAt=anchor, queued=Clock };
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                yield return null;
                ev.down = Clock;
                ev.pressed = keys.All(k => keyboard[k].isPressed);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                ev.up = Clock;
                ev.released = keys.All(k => !keyboard[k].isPressed);
                Write("input." + n, ev);
            }
            else if (c.keys.Length != 0 ||
                (c.kind != "pause" && c.kind != "capture" && c.kind != "quit" && c.kind != "observe"))
                yield break;
            var wait = new WaitRecord { start=Clock };
            wait.deadline = wait.start + 8;
            double minimum = wait.start + (c.kind == "pause" ? 1 : .32);
            wait.Note(SaveGameService.HasPendingSave, Effect, Turn);
            while (true)
            {
                yield return new WaitForEndOfFrame();
                bool save = SaveGameService.HasPendingSave, fx = Effect, turn = Turn;
                wait.Note(save, fx, turn);
                bool scheduled = schedule != null && schedule.target &&
                    (int)(Time.unscaledTimeAsDouble * 30) < schedule.phase;
                if (Clock >= wait.deadline || (Clock >= minimum && !scheduled && !save && !fx && turn))
                    break;
                yield return null;
            }
            var screen = Capture(n + ".png");
            var r = Inspect(c);
            r.visual = screen;
            r.sha256 = screen.sha256;
            // Preserve a pending flag on either side of screenshot encoding.
            r.pending |= screen.saving;
            r.fx |= screen.effect;
            r.turn &= screen.readyTurn;
            r.stable &= screen.stable && screen.tick == r.tick && screen.ui == r.ui;
            previousCapture = screen.at;
            r.wait = wait;
            wait.Finish(r);
            blocked |= wait.status != "settled" || !r.stable;
            if (!blocked && schedule != null && schedule.variants)
                yield return Variants(r, schedule);
            blocked |= !r.stable;
            Write("done." + n, r);
            if (c.kind == "quit") { Application.Quit(); yield break; }
        }
    }

    // Read simple data only. Avoid descriptions, effects, entity events or world generation.
    Receipt Inspect(Command c)
    {
        var rng = UnityEngine.Random.state;
        int turn = Tick;
        var player = input.PlayerEntity;
        var zone = input.CurrentZone;
        var cell = player == null ? null : zone?.GetEntityCell(player);
        var cells = cell == null ? Array.Empty<Cell>() :
            (from dy in Enumerable.Range(-1, 3) from dx in Enumerable.Range(-1, 3)
             where zone.InBounds(cell.X + dx, cell.Y + dy)
             select zone.GetCell(cell.X + dx, cell.Y + dy)).ToArray();
        var r = new Receipt {
            launch=launch, batch=c.batch, status="driver_completed", keys=c.keys, ui=Ui,
            clock=Clock, tick=turn, focused=Application.isFocused,
            seed=input.ZoneManager?.WorldSeed ?? 0, game=(string)Field(bootstrap, "_gameID"),
            build=player?.GetProperty(StartingBuildService.PropertyName), character=player?.ID,
            x=cell?.X ?? -1, y=cell?.Y ?? -1, zone=zone?.ZoneID, slot=(int)Field(input, "_selectedHotbarSlot"),
            pending=SaveGameService.HasPendingSave, fx=Effect, turn=Turn,
            lastGame=PlayerPrefs.GetString(SaveGameService.LastGameIDPrefsKey,""),
            discovered=SaveGameService.DiscoverLatestGameID(Path.Combine(root, "Saves")),
            settings=$"{InventoryIconSettings.Enabled}/{WorldAudioSettings.MusicVolume}/{SpellFxSettings.AnimationSpeed}",
            drams=player == null ? -1 : TradeSystem.GetDrams(player), hp=player?.GetStatValue("Hitpoints") ?? -1,
            inventory=player?.GetPart<InventoryPart>()?.Objects.Select(item => {
                var vessel = item.GetPart<LiquidVesselPart>();
                var skin = item.GetPart<WaterskinPart>();
                return $"{item.ID}|{item.BlueprintName}|{item.GetPart<StackerPart>()?.StackCount ?? 1}|{vessel?.LiquidId}|{vessel?.Volume}|{skin?.Charges}";
            }).OrderBy(s => s).ToArray(),
            pools=cells.SelectMany(at => at.Occupants.Where(e => e.GetPart<LiquidPoolPart>() != null).Select(e => {
                var pool = e.GetPart<LiquidPoolPart>();
                return $"{e.ID}|{pool.LiquidId}|{pool.Volume}|{at.X}|{at.Y}";
            })).OrderBy(s => s).ToArray()
        };
        r.stable = Tick == turn && rng.Equals(UnityEngine.Random.state);
        return r;
    }
}
