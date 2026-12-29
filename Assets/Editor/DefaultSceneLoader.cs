using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CavesOfOoo.Editor
{
    /// <summary>
    /// Keeps the real game scene loaded in the editor. Unity sometimes
    /// drops back to an untitled/empty scene after a domain reload (or
    /// opens the stub <c>Assets/game.unity</c> by default), which shows
    /// as a blue viewport with no content. This loader runs once on
    /// editor load; if the active scene is empty/unsaved, it opens
    /// <see cref="SampleScenePath"/> in its place.
    ///
    /// It also wires <see cref="EditorSceneManager.playModeStartScene"/>
    /// so pressing Play enters the supported active game scene, falling back
    /// to SampleScene for unrelated or unsaved editor scenes.
    /// </summary>
    [InitializeOnLoad]
    internal static class DefaultSceneLoader
    {
        private const string SampleScenePath = "Assets/Scenes/Main/SampleScene.unity";

        static DefaultSceneLoader()
        {
            EditorApplication.delayCall += EnsureSampleSceneLoaded;
            EditorApplication.delayCall += EnsurePlayModeStartScene;
            EditorSceneManager.activeSceneChangedInEditMode += (previous, current) => EnsurePlayModeStartScene();
        }

        private static void EnsureSampleSceneLoaded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling) return;
            if (!File.Exists(SampleScenePath)) return;

            Scene active = EditorSceneManager.GetActiveScene();

            // Leave the active scene alone if it has actual content
            // attached to a real asset path — the user might be editing
            // it deliberately (e.g. a test scene, a scenario scene).
            bool activeIsUsable =
                !string.IsNullOrEmpty(active.path)
                && active.path != "Assets/game.unity"
                && active.rootCount > 0;

            if (activeIsUsable) return;

            // Blue-screen state: untitled scene, or the stub game.unity,
            // or an empty scene with no roots. Pull in the real one.
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
        }

        private const string GladeScenePath = "Assets/Scenes/Main/ReferenceGlade.unity";
        private const string PixelStudyScenePath = "Assets/Scenes/Studies/SeedKeeper16x24.unity";
        private const string PixelClearingScenePath = "Assets/Scenes/Studies/SeedKeeperClearing16x24.unity";
        internal const string ToolGuideScenePath = "Assets/Scenes/Studies/ToolFieldGuide.unity";

        [MenuItem("Caves Of Ooo/Scenes/Open Tool Field Guide")]
        private static void OpenToolGuide() => OpenSavedScene(ToolGuideScenePath);

        internal const string FellingScenePath = "Assets/Scenes/Studies/TheFelling.unity";

        [MenuItem("Caves Of Ooo/Scenes/Open The Felling")]
        private static void OpenFelling() => OpenSavedScene(FellingScenePath);

        internal const string MarketLandingScenePath = "Assets/Scenes/Studies/MarketLanding.unity";

        [MenuItem("Caves Of Ooo/Scenes/Open Market Landing")]
        private static void OpenMarketLanding() => OpenSavedScene(MarketLandingScenePath);

        [MenuItem("Caves Of Ooo/Scenes/Open 16x24 Seed Keeper Study")]
        private static void OpenPixelStudy() => OpenSavedScene(PixelStudyScenePath);

        [MenuItem("Caves Of Ooo/Scenes/Open 16x24 Seed Keeper Clearing")]
        private static void OpenPixelClearing() => OpenSavedScene(PixelClearingScenePath);

        [MenuItem("Caves Of Ooo/Scenes/Open Normal Game")]
        private static void OpenOriginalWorld() => OpenSavedScene(SampleScenePath);

        private static void OpenSavedScene(string path)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Exit Play before switching scenes.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }

        private static void EnsurePlayModeStartScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            string active = SceneManager.GetActiveScene().path;
            string selected = active == GladeScenePath || active == PixelStudyScenePath || active == PixelClearingScenePath
                || active == FellingScenePath || active == ToolGuideScenePath || active == MarketLandingScenePath
                ? active : SampleScenePath;
            if (!File.Exists(selected)) return;

            var asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(selected);
            if (asset == null) return;

            // Only (re)assign if it's missing or pointing elsewhere, to
            // avoid dirtying editor prefs on every domain reload.
            if (EditorSceneManager.playModeStartScene != asset)
                EditorSceneManager.playModeStartScene = asset;
        }
    }
}
