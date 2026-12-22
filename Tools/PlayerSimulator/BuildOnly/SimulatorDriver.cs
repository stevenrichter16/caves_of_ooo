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
    }
    [Serializable] class InputReceipt
    {
        public string launch, ui;
        public int batch, tick;
        public string[] keys;
        public double down, up;
        public bool pressed, released;
    }
    [Serializable] class Receipt
    {
        public string launch, sha256, status, game, build, character, zone, lastGame, discovered, ui, settings;
        public string[] keys, inventory, pools;
        public int batch, seed, tick, x, y, slot, drams, hp;
        public double clock;
        public bool pending, focused, stable;
    }

    InputHandler input;
    GameBootstrap bootstrap;
    Keyboard keyboard;
    static double Clock => Time.realtimeSinceStartupAsDouble;
    static object Field(object instance, string name) =>
        instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(instance);
    string Ui => Field(input, "_inputState").ToString();
    int Tick => input.TurnManager?.TickCount ?? -1;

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
        for (int n = 1; ; ++n)
        {
            string file = Path.Combine(directory, "command." + n);
            while (!File.Exists(file)) yield return null;
            var c = JsonUtility.FromJson<Command>(File.ReadAllText(file));
            if (c.launch != launch || c.batch != n || c.keys == null) yield break;
            if (c.kind == "tap")
            {
                if (c.keys.Length < 1 || c.keys.Length > 2) yield break;
                var keys = c.keys.Select(s => (Key)Enum.Parse(typeof(Key), s)).ToArray();
                keyboard.MakeCurrent();
                var ev = new InputReceipt { launch=launch, batch=n, keys=c.keys, ui=Ui, tick=Tick };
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
            else if (c.keys.Length != 0 || (c.kind != "pause" && c.kind != "capture" && c.kind != "quit"))
                yield break;
            yield return new WaitForSecondsRealtime(c.kind == "pause" ? 1f : .32f);
            double until = Clock + 8;
            while (Clock < until && (SaveGameService.HasPendingSave || Ui == "WaitingForFxResolution"))
                yield return null;
            yield return new WaitForEndOfFrame();
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
            byte[] png = texture.EncodeToPNG();
            Destroy(texture);
            Write(n + ".png", png);
            var r = Inspect(c);
            using (var h = SHA256.Create())
                r.sha256 = BitConverter.ToString(h.ComputeHash(png)).Replace("-", "").ToLowerInvariant();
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
            pending=SaveGameService.HasPendingSave, lastGame=PlayerPrefs.GetString(SaveGameService.LastGameIDPrefsKey,""),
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
