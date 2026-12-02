using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Scenarios;
using CavesOfOoo.Scenarios.Custom;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CavesOfOoo.Editor
{
    /// <summary>Finite isolated design lab launcher. Owns its bootstrap seed and
    /// restores the preceding scene setup, input settings, save root and prefs.</summary>
    [InitializeOnLoad]
    public static class DesignLabFieldBatch
    {
        private const string Prefix = "DesignLab.Field.";
        static DesignLabFieldBatch()
        {
            if (SessionState.GetBool(Prefix + "active", false)) Subscribe();
            if (SessionState.GetBool(Prefix + "restoreScenes", false)) AwaitSceneRestore();
        }
        [MenuItem("Caves Of Ooo/Scenarios/UI/Design Lab Field Witness")]
        public static void Launch() => LaunchCore(false, false);
        [MenuItem("Caves Of Ooo/Scenarios/UI/Design Lab Generated Cave Witness")]
        public static void LaunchGeneratedCave() => LaunchCore(false, true);
        [MenuItem("Caves Of Ooo/Scenarios/UI/Design Lab Generated Access Witness")]
        public static void LaunchGeneratedAccess()
        {
            string root = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, ".."));
            if (!System.IO.File.Exists(System.IO.Path.Combine(root, ".design-lab-verification")))
                throw new InvalidOperationException("The access recipe is read only in a marked isolated verification project.");
            string json = System.IO.File.ReadAllText(System.IO.Path.Combine(root, ".design-lab-access-fixture.json"));
            var recipe = JsonConvert.DeserializeObject<DesignLabAccessFixture>(json);
            if (recipe == null) throw new InvalidOperationException("The access recipe is empty.");
            recipe.Validate();
            LaunchCore(false, false, JsonConvert.SerializeObject(recipe));
        }
        [MenuItem("Caves Of Ooo/Scenarios/UI/Design Lab Generated Work Witness")]
        public static void LaunchGeneratedWork()
        {
            string root = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, ".."));
            if (!System.IO.File.Exists(System.IO.Path.Combine(root, ".design-lab-verification")))
                throw new InvalidOperationException("The work recipe is read only in a marked isolated verification project.");
            var recipe = JsonConvert.DeserializeObject<DesignLabWorkFixture>(System.IO.File.ReadAllText(System.IO.Path.Combine(root, ".design-lab-work-fixture.json")));
            if (recipe == null) throw new InvalidOperationException("The work recipe is empty.");
            recipe.Validate();
            LaunchCore(false, false, null, JsonConvert.SerializeObject(recipe));
        }
        [MenuItem("Caves Of Ooo/Scenarios/UI/Design Lab Generated Work Witness", true)]
        private static bool CanLaunchGeneratedWork() => !EditorApplication.isPlayingOrWillChangePlaymode;
        [MenuItem("Caves Of Ooo/Scenarios/UI/Design Lab Generated Access Witness", true)]
        private static bool CanLaunchGeneratedAccess() => !EditorApplication.isPlayingOrWillChangePlaymode;
        [MenuItem("Caves Of Ooo/Scenarios/UI/Design Lab Generated Cave Witness", true)]
        private static bool CanLaunchGeneratedCave() => !EditorApplication.isPlayingOrWillChangePlaymode;
        [MenuItem("Caves Of Ooo/Scenarios/UI/Design Lab Field Witness", true)]
        private static bool CanLaunch() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static void LaunchCore(bool exitEditor, bool generatedCave, string accessFixture = null, string workFixture = null)
        {
            if (!System.IO.File.Exists(System.IO.Path.Combine(Application.dataPath, "../.design-lab-verification")))
                throw new InvalidOperationException("This witness requires an explicitly marked isolated verification project.");
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play before launching the design lab audit.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save scene edits before launching; the design lab audit will not discard them.");
            var snapshot = EditorSceneManager.GetSceneManagerSetup().Select(s => new SceneRow
                { path = s.path, loaded = s.isLoaded, active = s.isActive }).ToArray();
            if (snapshot.Any(s => string.IsNullOrEmpty(s.path)))
                throw new InvalidOperationException("Save untitled scenes before launching the design lab audit.");
            string token = NativeSaveIsolation.Begin(Prefix, "Design-lab-field-" + Guid.NewGuid().ToString("N"), exitEditor);
            SessionState.SetString(Prefix + "token", token);
            SessionState.SetString(Prefix + "scenes", JsonUtility.ToJson(new SceneRows { rows = snapshot }));
            SessionState.SetString(Prefix + "oldStartScene", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) ?? "");
            SessionState.SetInt(Prefix + "oldSeed", NativeAuditBootstrapSettings.RequestedSeed);
            SessionState.SetBool(Prefix + "oldBuildChoice", NativeAuditBootstrapSettings.AllowStartingBuildChoice);
            SessionState.SetInt(Prefix + "seed", workFixture != null ? JsonConvert.DeserializeObject<DesignLabWorkFixture>(workFixture).seed
                : accessFixture != null ? JsonConvert.DeserializeObject<DesignLabAccessFixture>(accessFixture).seed : 64);
            SessionState.SetBool(Prefix + "generatedCave", generatedCave);
            SessionState.SetString(Prefix + "accessFixture", accessFixture ?? "");
            SessionState.SetString(Prefix + "workFixture", workFixture ?? "");
            SessionState.SetBool(Prefix + "active", true);
            SessionState.SetBool(Prefix + "restoreScenes", false);
            SessionState.SetBool(Prefix + "exitEditor", exitEditor);
            SessionState.SetInt(Prefix + "errors", 0);
            SessionState.SetFloat(Prefix + "deadline", (float)EditorApplication.timeSinceStartup + 300);
            try
            {
                Subscribe();
                EditorSceneManager.OpenScene("Assets/Scenes/Main/SampleScene.unity");
                EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Main/SampleScene.unity");
                EditorApplication.isPlaying = true;
            }
            catch (Exception error) { Debug.LogError("[DesignLabField] Launch failed: " + error); Finish(4); }
        }
        private static void Subscribe()
        {
            NativeSaveIsolation.Restore(Prefix, SessionState.GetString(Prefix + "token", ""), Finish);
            NativeAuditBootstrapSettings.RequestedSeed = SessionState.GetInt(Prefix + "seed", 0);
            NativeAuditBootstrapSettings.AllowStartingBuildChoice = true;
            GameBootstrap.OnAfterBootstrap -= Apply; GameBootstrap.OnAfterBootstrap += Apply;
            EditorApplication.update -= Poll; EditorApplication.update += Poll;
            Application.logMessageReceived -= OnLog; Application.logMessageReceived += OnLog;
        }
        private static void Apply(Zone zone, EntityFactory factory, Entity player, TurnManager turns)
        {
            GameBootstrap.OnAfterBootstrap -= Apply;
            new GameObject("Design Lab Field Witness").AddComponent<DesignLabFieldPlayer>()
                .Initialize(new ScenarioContext(zone, factory, player, turns), SessionState.GetBool(Prefix + "generatedCave", false),
                    SessionState.GetString(Prefix + "accessFixture", ""), SessionState.GetString(Prefix + "workFixture", ""));
        }
        private static void Poll()
        {
            if (!SessionState.GetBool(Prefix + "active", false)) return;
            var driver = UnityEngine.Object.FindFirstObjectByType<DesignLabFieldPlayer>();
            if (driver != null && driver.Finished)
            {
                driver.SetUnexpectedErrors(SessionState.GetInt(Prefix + "errors", 0));
                Finish(driver.Failures == 0 ? 0 : 1); return;
            }
            if (EditorApplication.timeSinceStartup > SessionState.GetFloat(Prefix + "deadline", 0))
            {
                if (driver != null) driver.Abort("Editor watchdog exceeded five minutes.");
                else { Debug.LogError("[DesignLabField] Bootstrap did not create the native driver."); Finish(2); }
            }
        }
        private static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                SessionState.SetInt(Prefix + "errors", SessionState.GetInt(Prefix + "errors", 0) + 1);
        }
        private static void Finish(int code)
        {
            SessionState.SetBool(Prefix + "active", false);
            GameBootstrap.OnAfterBootstrap -= Apply; EditorApplication.update -= Poll; Application.logMessageReceived -= OnLog;
            NativeAuditBootstrapSettings.RequestedSeed = SessionState.GetInt(Prefix + "oldSeed", 0);
            NativeAuditBootstrapSettings.AllowStartingBuildChoice = SessionState.GetBool(Prefix + "oldBuildChoice", false);
            SaveGameService.RegisterRuntime(null, null);
            string oldStart=SessionState.GetString(Prefix+"oldStartScene","");
            EditorSceneManager.playModeStartScene=string.IsNullOrEmpty(oldStart)?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(oldStart);
            Debug.Log("[DesignLabField] Native capture exit=" + code);
            if (!SessionState.GetBool(Prefix + "exitEditor", false))
            { SessionState.SetBool(Prefix + "restoreScenes", true); AwaitSceneRestore(); }
            NativeSaveIsolation.Finish(Prefix, SessionState.GetString(Prefix + "token", ""), code);
        }
        private static void AwaitSceneRestore()
        {
            // A one-shot delay can fire during Play teardown and be consumed
            // before the editor is ready. Keep one retry until restoration ends.
            EditorApplication.update -= RestoreScenes;
            EditorApplication.update += RestoreScenes;
            EditorApplication.playModeStateChanged -= OnStopped;
            EditorApplication.playModeStateChanged += OnStopped;
            if (!EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.delayCall += RestoreScenes;
        }
        private static void OnStopped(PlayModeStateChange state)
        { if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += RestoreScenes; }
        private static void RestoreScenes()
        {
            if (!SessionState.GetBool(Prefix + "restoreScenes", false))
            { EditorApplication.update -= RestoreScenes; return; }
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorApplication.update -= RestoreScenes;
            SessionState.SetBool(Prefix + "restoreScenes", false);
            EditorApplication.playModeStateChanged -= OnStopped;
            var rows = JsonUtility.FromJson<SceneRows>(SessionState.GetString(Prefix + "scenes", ""))?.rows;
            if (rows != null && rows.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(rows.Select(s => new SceneSetup
                    { path = s.path, isLoaded = s.loaded, isActive = s.active }).ToArray());
        }
        [Serializable] private sealed class SceneRows { public SceneRow[] rows; }
        [Serializable] private sealed class SceneRow { public string path; public bool loaded, active; }
    }
}
