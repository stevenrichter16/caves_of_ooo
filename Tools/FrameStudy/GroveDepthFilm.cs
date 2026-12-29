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
public sealed class GroveDepthFilm : MonoBehaviour
{
    const int Fps = 24, Frames = 16 * Fps;
    internal const string Route = "13RRR9RU" + "99R9U" + "LLLLLLLLLL" + "LD33D";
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

    void Enter(int tick)
    {
        var zone = ((OverworldZoneManager)input.ZoneManager).GetZone("Overworld.6.5.0");
        input.CurrentZone.RemoveEntity(input.PlayerEntity);
        typeof(TurnManager).GetProperty("TickCount").SetValue(TurnManager.Active, tick);
        if (!zone.AddEntity(input.PlayerEntity, 35, 13)) throw new InvalidOperationException("Occupied grove mark");
        typeof(InputHandler).GetMethod("CompleteZoneTransition", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(input, new object[]{ new ZoneTransitionResult { Success = true, NewZone = zone, NewPlayerX = 35, NewPlayerY = 13 }, false });
        input.CameraFollow.SnapToPlayer();
        for (int i = 0; i < 3; ++i) input.CameraFollow.StepGameplayZoom(true);
        input.CameraFollow.StepGameplayZoom(false);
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
        Debug.Log($"[GroveDepthFilm] {phase} tick={WorldClock.CurrentTick} end=({final?.X},{final?.Y}) steps={step} expected=({35},{13})");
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
        Press(Key.N);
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
        yield return Shoot("day", 3010);
        yield return Shoot("night", 9010);
        Time.captureDeltaTime = 0;
        File.WriteAllText(Path.Combine(output, "done"), "ok");
        Application.Quit(0);
    }
}
