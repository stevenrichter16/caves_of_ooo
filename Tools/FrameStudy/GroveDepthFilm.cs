using System;
using System.IO;
using System.Collections;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Disposable standalone film probe for the same seed-65 player as FrameStudy.
// Capture and frame-time trials must be separate processes.
[DefaultExecutionOrder(-30000)]
public sealed partial class GroveDepthFilm : MonoBehaviour
{
    const int Fps = 24, Frames = 16 * Fps;
    const string StandardRoute = "13RRR9RU" + "99R9U" + "LLLLLLLLLL" + "LD33D";
    // Both walks take 28 inputs and return to the start. In the open
    // grove the north leg passes directly under the landmark's crown.
    internal static string Route { get; private set; } = StandardRoute;
    (string id, int x, int y) site;

    // Same inputs for filmed and timed walks. Residents still act, so a
    // blocked walk or a combat turn disqualifies the whole trial.
    internal static bool TryRoute(string directory, out (string id, int x, int y) origin)
    {
        string id = Environment.GetEnvironmentVariable("COO_GROVE_SITE");
        if (string.IsNullOrEmpty(id)) id = "6.5.0";
        Route = id == "4.7.0" ? "RRRRRRRRRRRUUULLLLLLLLLLLDDD" : StandardRoute;
        origin = id switch
        {
            "4.7.0" => (id, 6, 13),
            "4.0.0" => (id, 10, 13),
            "6.5.0" => (id, 35, 13),
            "2.8.0" => (id, 39, 12),
            "0.0.0" => (id, 17, 10),
            "7.5.0" => (id, 42, 15),
            "1.1.0" => (id, 34, 16),
            _ => default
        };
        if (origin.id == null)
        {
            Debug.LogError($"[FrameStudy] Unknown COO_GROVE_SITE '{id}'");
            Application.Quit(2);
            return false;
        }
        File.WriteAllText(Path.Combine(directory, "site.txt"), id);
        return true;
    }
    static string output;
    InputHandler input;
    Keyboard keyboard;
    bool stills;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Launch()
    {
        output = Environment.GetEnvironmentVariable("COO_GROVE_FILM");
        if (string.IsNullOrEmpty(output) || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("COO_STUDY"))) return;
        Directory.CreateDirectory(output);
        SaveGameService.SaveRootOverride = Path.Combine(output, "save-" + Guid.NewGuid().ToString("N"));
        Application.runInBackground = true;
        var go = new GameObject("Grovelands comparison camera");
        DontDestroyOnLoad(go);
        go.AddComponent<GroveDepthFilm>();
    }

    void Press(Key k) => InputSystem.QueueStateEvent(keyboard, k == Key.None ? new KeyboardState() : new KeyboardState(k));

    internal static Key Translate(char c) => c switch
    {
        '1' => Key.Numpad1, '3' => Key.Numpad3, '9' => Key.Numpad9,
        'R' => Key.RightArrow, 'L' => Key.LeftArrow, 'U' => Key.UpArrow,
        'D' => Key.DownArrow, _ => throw new ArgumentOutOfRangeException(nameof(c))
    };

    void Enter(int tick, bool walking = true)
    {
        var zone = ((OverworldZoneManager)input.ZoneManager).GetZone("Overworld." + site.id);
        input.CurrentZone.RemoveEntity(input.PlayerEntity);
        typeof(TurnManager).GetProperty("TickCount").SetValue(TurnManager.Active, tick);
        if (!zone.AddEntity(input.PlayerEntity, site.x, site.y)) throw new InvalidOperationException("Occupied grove mark");
        typeof(InputHandler).GetMethod("CompleteZoneTransition", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(input, new object[]{ new ZoneTransitionResult { Success = true, NewZone = zone, NewPlayerX = site.x, NewPlayerY = site.y }, false });
        input.CameraFollow.SnapToPlayer();
        if (walking)
        {
            for (int i = 0; i < 3; ++i) input.CameraFollow.StepGameplayZoom(true);
            input.CameraFollow.StepGameplayZoom(false);
        }
        MessageLog.Clear();
        ZoneRenderHooks.MarkFullDirty("Grovelands comparison");
    }

    IEnumerator Shoot(string phase, int tick)
    {
        string dir = Path.Combine(output, phase);
        Directory.CreateDirectory(dir);
        Enter(tick);
        for (int k = 0; k < 36; ++k) yield return null;
        using var trace = new StreamWriter(Path.Combine(output, phase + ".csv")) { AutoFlush = true };
        trace.WriteLine("frame,tick,x,y,key");
        int step = 0, due = 45;
        var end = new WaitForEndOfFrame();
        for (int frame = 0; frame < Frames; ++frame)
        {
            Key key = Key.None;
            if (frame == due && step < Route.Length)
            {
                key = Translate(Route[step++]);
                due += 9;
                if (step == 8 || step == 13 || step == 23) due += 14;
            }
            Press(key);
            yield return null;
            yield return end;
            var at = input.CurrentZone.GetEntityCell(input.PlayerEntity);
            trace.WriteLine($"{frame},{WorldClock.CurrentTick},{at?.X},{at?.Y},{key}");
            if (!stills || frame == 12 || frame == 119 || frame == 188 || frame == 367)
            {
                var image = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir, frame.ToString("D4") + ".png"), image.EncodeToPNG());
                Destroy(image);
            }
        }
        Press(Key.None);
        var final = input.CurrentZone.GetEntityCell(input.PlayerEntity);
        Debug.Log($"[GroveDepthFilm] {site.id} {phase} tick={WorldClock.CurrentTick} end=({final?.X},{final?.Y}) steps={step} expected=({site.x},{site.y})");
    }

    IEnumerator Start()
    {
        var settings = Instantiate(InputSystem.settings);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = settings;
        keyboard = InputSystem.AddDevice<Keyboard>();
        WorldPresentationSettings.Mode = WorldPresentationMode.Flat16x24;
        stills = Environment.GetEnvironmentVariable("COO_GROVE_STILLS") == "1";
        yield return new WaitForSecondsRealtime(1);
        // The private save directory is fresh. There is no Continue
        // menu to dismiss and N can already mean southeast.
        Press(Key.None);
        yield return null;
        Press(Key.None);
        for (int i=0; i<900; ++i)
        {
            input = FindFirstObjectByType<InputHandler>();
            if (input != null && input.PlayerEntity != null && input.CurrentZone != null) break;
            yield return null;
        }
        if (!input || input.PlayerEntity == null || input.CurrentZone == null)
        {
            Debug.LogError("[GroveDepthFilm] New-game player missing");
            Application.Quit(2);
            yield break;
        }
        yield return new WaitForSecondsRealtime(1);
        Debug.Log($"[GroveDepthFilm] {Screen.width}x{Screen.height} fps={Fps} stills={stills}");
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        Time.captureFramerate = Fps;
        string visits = Environment.GetEnvironmentVariable("COO_GROVE_VIEWS");
        if (!string.IsNullOrEmpty(visits))
        {
            yield return Views(visits);
            if (!viewsComplete) yield break;
        }
        else
        {
            if (!TryRoute(output, out site)) yield break;
            yield return Shoot("day", 3010);
            yield return Shoot("night", 9010);
        }
        Time.captureDeltaTime = 0;
        File.WriteAllText(Path.Combine(output, "done"), "ok");
        Application.Quit(0);
    }
}
