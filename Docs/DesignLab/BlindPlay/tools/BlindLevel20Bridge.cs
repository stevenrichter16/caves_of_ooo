// Clone-only editor adapter. Its inputs are one declared keyboard chord and the rendered Game view.
using System;
using System.Collections;
using System.Reflection;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using CavesOfOoo.Core;
using CavesOfOoo.Scenarios;

[InitializeOnLoad]
static class BlindLevel20Bridge
{
    const string Clone = "/private/tmp/coo-design-verification-20261201/clone";
    const string Store = "/Users/steven/coo-verification/blind-level20";
    const string Company = "CavesOfOooDesignLab";
    const string OrdinaryCompany = "DefaultCompany", OrdinaryProduct = "caves-of-ooo";
    static readonly string Queue = Path.Combine(Store, "commands");
    static Keyboard keyboard;
    static bool tapped;
    static InputSettings previousSettings, transportSettings;
    static bool previousBackground;
    static Keyboard previousKeyboard;
    static Job running;
    static int stage, frame;
    static double started, lastPNG;
    static long pngBytes;
    [Serializable] sealed class Job { public string id, operation, attempt; public string[] keys; }
    [Serializable] sealed class Result { public bool ok; public string message, image; }
    static BlindLevel20Bridge()
    {
        if (!Guarded()) return;
        EditorApplication.update += Update;
        EditorApplication.playModeStateChanged += change => {
            if (change == PlayModeStateChange.ExitingPlayMode) ReleaseInput();
        };
    }
    public static string AttachLive()
    {
        // The coordinator may load this independently compiled adapter during Play without
        // importing project scripts. Replace the installed polling callback before accepting work.
        Need(Guarded() && EditorApplication.isPlaying, "Live replacement requires the marked clone in Play.");
        EditorApplication.update -= Update;
        var installed = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "Assembly-CSharp-Editor").GetType("BlindLevel20Bridge", true);
        Need(installed != typeof(BlindLevel20Bridge), "Use the scratch transport assembly for a live replacement.");
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        Need(installed.GetField("running", flags).GetValue(null) == null, "Wait for the old request to finish before exchanging adapters.");
        var callback = (EditorApplication.CallbackFunction)Delegate.CreateDelegate(typeof(EditorApplication.CallbackFunction), installed.GetMethod("Update", flags));
        EditorApplication.update -= callback;
        var old = (Keyboard)installed.GetField("keyboard", flags).GetValue(null);
        if (old != null && old.added) InputSystem.RemoveDevice(old);
        installed.GetField("keyboard", flags).SetValue(null,null);
        EditorApplication.update += Update;
        return "Private keyboard transport attached; no game key sent.";
    }

    static void ReleaseInput()
    {
        if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
        if (previousKeyboard != null && previousKeyboard.added) previousKeyboard.MakeCurrent();
        if (transportSettings != null)
        {
            if (InputSystem.settings == transportSettings) InputSystem.settings = previousSettings;
            UnityEngine.Object.DestroyImmediate(transportSettings);
            Application.runInBackground = previousBackground;
        }
        keyboard = null; transportSettings = null; previousSettings = null; previousKeyboard = null;
    }
    static void PrepareInput()
    {
        if (transportSettings == null)
        {
            previousSettings = InputSystem.settings; previousBackground = Application.runInBackground;
            transportSettings = UnityEngine.Object.Instantiate(previousSettings);
            transportSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            transportSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = transportSettings;
            Application.runInBackground = true;
            previousKeyboard = Keyboard.current;
        }
        if (keyboard == null || !keyboard.added) keyboard = InputSystem.AddDevice<Keyboard>("BlindLevel20Keys");
        keyboard.MakeCurrent();
    }
    // The spell impact can be visible while the paid enemy response still waits
    // on the animation. This uses only the frozen input gate, never combat data.
    static bool WaitingForSpellTurn()
    {
        var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
        if (input == null) return false;
        var gate = typeof(CavesOfOoo.Rendering.InputHandler).GetField("_inputState",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Need(gate != null, "Cannot verify that the frozen input controller has settled.");
        return gate.GetValue(input).ToString() == "WaitingForFxResolution";
    }

    static IEnumerator PlayTap(Key[] keys)
    {
        // The game's native verifier also injects into the real keyboard once per Play frame.
        // Editor update has a separate Input System state buffer and cannot acknowledge a gameplay key.
        yield return new WaitForEndOfFrame();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
        yield return new WaitForSecondsRealtime(.14f);
        tapped = true;
    }
    static bool Guarded()
    {
        string actual = Path.GetFullPath(Path.Combine(Application.dataPath, "..")).TrimEnd('/');
        return (actual == Clone || actual == Clone.Substring(8)) && File.Exists(Path.Combine(Clone, ".design-lab-verification"));
    }
    static void Need(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    static string Product(string attempt) => "BlindLevel20-" + attempt;
    static string Attempt(string attempt) => Path.Combine(Store, "attempts", attempt);
    static string Picture(Job job) => Path.Combine(Attempt(job.attempt), "frames", job.id + ".png");
    static string BindPath(string id) => Path.Combine(Attempt(id), "profile-path.txt");
    static void AssertProfile(string attempt)
    {
        Need(PlayerSettings.companyName == Company && PlayerSettings.productName == Product(attempt), "Configure the requested attempt in Edit mode first.");
        string actual = Path.GetFullPath(Application.persistentDataPath).TrimEnd('/');
        string support = "/Users/steven/Library/Application Support/";
        string[] choices = {support + Company + "/" + Product(attempt), support + "unity." + Company + "." + Product(attempt)};
        Need(choices.Contains(actual), "Unity still has the previous persistent path cached. Restart only this marked clone, then run launch again. Actual path was not inspected.");
        var bind = BindPath(attempt);
        if (File.Exists(bind)) Need(File.ReadAllText(bind) == actual, "The durable attempt already owns a different profile.");
        else
        {
            var saves = Path.Combine(actual, "Saves");
            Need(!Directory.Exists(saves) || !Directory.EnumerateFileSystemEntries(saves).Any(), "A new attempt's private Saves directory must start empty.");
            File.WriteAllText(bind, actual);
        }
        Need(string.IsNullOrEmpty(SaveGameService.SaveRootOverride) && !SessionState.GetBool("CavesOfOoo.NativeSaveIsolation.active",false),
            "A separate native audit owns the save root.");
        Need(!DevMode.Enabled && !Application.isBatchMode && ScenarioRunner.PendingScenario == null, "The ordinary interactive game is required.");
    }
    static void FocusGame()
    {
        var type = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView", true);
        EditorWindow.GetWindow(type).Focus();
    }
    static void End(Job job, bool ok, string message, string image = null)
    {
        var path = Path.Combine(Queue, job.id + ".result");
        var temp = path + ".writing";
        File.WriteAllText(temp, JsonUtility.ToJson(new Result {ok = ok, message = message, image = image}));
        File.Move(temp, path);
        running = null;
    }
    static void Restore()
    {
        Need(!EditorApplication.isPlayingOrWillChangePlaymode, "Stop Play before releasing the clone identity.");
        Need(PlayerSettings.companyName == Company && Regex.IsMatch(PlayerSettings.productName, "^BlindLevel20-[0-9]{4,8}$"), "No blind attempt owns the clone identity.");
        PlayerSettings.companyName = OrdinaryCompany;
        PlayerSettings.productName = OrdinaryProduct;
        AssetDatabase.SaveAssets();
    }
    static void Process(Job j)
    {
        Need(Regex.IsMatch(j.id ?? "", "^[0-9a-f]{32}$") && Regex.IsMatch(j.attempt ?? "", "^[0-9]{4,8}$"), "Invalid request ID or attempt.");
        if (j.operation == "configure")
        {
            Need(!EditorApplication.isPlayingOrWillChangePlaymode, "Stop Play before configuring an attempt.");
            Need(!SessionState.GetBool("CavesOfOoo.NativeSaveIsolation.active", false), "A separate native audit is active.");
            Need((PlayerSettings.companyName == OrdinaryCompany && PlayerSettings.productName == OrdinaryProduct)
                || (PlayerSettings.companyName == Company && Regex.IsMatch(PlayerSettings.productName, "^BlindLevel20-[0-9]{4,8}$")), "Unexpected clone identity.");
            Directory.CreateDirectory(Path.Combine(Attempt(j.attempt), "frames"));
            PlayerSettings.companyName = Company;
            PlayerSettings.productName = Product(j.attempt);
            AssetDatabase.SaveAssets();
            End(j, true, "Attempt identity configured. Launch will verify the private profile before entering Play."); return;
        }
        if (j.operation == "restore") { Restore(); End(j, true, "Clone identity restored. Private profiles retained."); return; }
        AssertProfile(j.attempt);
        if (j.operation == "launch")
        {
            if (EditorApplication.isPlaying) { FocusGame(); End(j, true, "Play is already running for this attempt."); return; }
            Need(!EditorApplication.isPlayingOrWillChangePlaymode, "Unity is changing Play state.");
            Need(!EditorSceneManager.GetActiveScene().isDirty, "The open scene has unsaved edits.");
            EditorSceneManager.OpenScene("Assets/Scenes/Main/SampleScene.unity");
            FocusGame();
            End(j, true, "Entering ordinary Play. Use frame after Unity finishes loading.");
            EditorApplication.EnterPlaymode(); return;
        }
        if (j.operation == "record" || j.operation == "end-recording" || j.operation == "recording-status")
        {
            Need(EditorApplication.isPlaying, "The private attempt must be in Play for video recording.");
            var recorder = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("BlindGameVideo")).FirstOrDefault(t => t != null);
            Need(recorder != null, "The clone-only BlindGameVideo adapter is not installed.");
            string method = j.operation == "record" ? "StartRecording" : j.operation == "end-recording" ? "StopRecording" : "Status";
            var values = j.operation == "record" ? new object[] {Path.Combine(Attempt(j.attempt), "video"), 15, 30} : null;
            string result = (string)recorder.GetMethod(method).Invoke(null, values);
            End(j, true, result); return;
        }
        if (j.operation == "stop")
        {
            Need(EditorApplication.isPlaying, "No Play session.");
            Need(SaveGameService.FlushPendingSaves(), "A private save is still pending.");
            End(j, true, "Leaving Play. Private profile retained.");
            EditorApplication.ExitPlaymode(); return;
        }
        Need(j.operation == "press" || j.operation == "frame", "Unsupported operation.");
        Need(EditorApplication.isPlaying && !EditorApplication.isPaused, "The attempt is not in live unpaused Play.");
        FocusGame();
        running = j; stage = 0; frame = Time.frameCount; started = EditorApplication.timeSinceStartup; pngBytes = 0;
    }
    static void Advance()
    {
        var j = running;
        Need(EditorApplication.isPlaying && !EditorApplication.isPaused, "Play was interrupted.");
        Need(EditorApplication.timeSinceStartup - started < 28, "Transport timed out at stage " + stage + ". Take a fresh frame before resending any key.");
        if (Time.frameCount <= frame) return;
        frame = Time.frameCount;
        if (stage == 0)
        {
            if (j.operation == "press")
            {
                Need(j.keys != null && j.keys.Length >= 1 && j.keys.Length <= 3, "Specify one chosen key or a modifier chord.");
                var keys = j.keys.Select(k => (Key)Enum.Parse(typeof(Key), k, true)).ToArray();
                Need(keys.All(k => k > Key.None && k != Key.F12) && keys.Count(k => k != Key.LeftShift && k != Key.RightShift
                    && k != Key.LeftCtrl && k != Key.RightCtrl && k != Key.LeftAlt && k != Key.RightAlt) == 1,
                    "Send one ordinary game key with optional modifiers.");
                Need(!WaitingForSpellTurn(), "A spell turn is still resolving. Take a fresh frame before choosing a key.");
                PrepareInput();
                var host = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.GameBootstrap>();
                Need(host != null && host.isActiveAndEnabled, "The ordinary scene has not started rendering yet.");
                tapped = false;
                host.StartCoroutine(PlayTap(keys));
            }
            stage = 1; return;
        }
        if (stage == 1)
        {
            if (j.operation == "press" && !tapped) return;
            if (WaitingForSpellTurn()) return;
            stage = 2; return;
        }
        if (stage == 2)
        {
            if (WaitingForSpellTurn()) { stage = 1; return; }
            if (EditorApplication.timeSinceStartup - started < 0.40) return;
            ScreenCapture.CaptureScreenshot(Picture(j));
            stage = 3; return;
        }
        var file = new FileInfo(Picture(j));
        if (!file.Exists || file.Length <= 33) return;
        if (pngBytes != file.Length) { pngBytes = file.Length; lastPNG = EditorApplication.timeSinceStartup; return; }
        if (EditorApplication.timeSinceStartup - lastPNG < .08) return;
        End(j, true, "Rendered Game view.", Picture(j));
    }
    static void Update()
    {
        if (!Guarded() || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (running != null)
        {
            var j = running;
            try { Advance(); }
            catch (Exception e) { if (keyboard != null && keyboard.added) InputSystem.QueueStateEvent(keyboard, new KeyboardState()); End(j, false, e.Message); }
            return;
        }
        if (!Directory.Exists(Queue)) return;
        var pending = Directory.EnumerateFiles(Queue, "*.pending").OrderBy(File.GetLastWriteTimeUtc).FirstOrDefault();
        if (pending == null) return;
        var claimed = Path.ChangeExtension(pending, ".claimed");
        File.Move(pending, claimed);
        var request = JsonUtility.FromJson<Job>(File.ReadAllText(claimed));
        if (request == null || request.id != Path.GetFileNameWithoutExtension(claimed)) return;
        try { Process(request); } catch (Exception e) { End(request, false, e.Message); }
    }
}
