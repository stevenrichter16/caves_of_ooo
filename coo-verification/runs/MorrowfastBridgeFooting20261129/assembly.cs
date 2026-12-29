var type = typeof(CavesOfOoo.Core.MorrowfastSceneRuntime);
return new { compiled = type.GetMethod("BridgeDeckAt", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic) != null,
    compiling = EditorApplication.isCompiling, playing = EditorApplication.isPlaying, root = CavesOfOoo.Core.SaveGameService.SaveRootOverride };
