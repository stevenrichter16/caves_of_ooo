var type = typeof(CavesOfOoo.Rendering.InputHandler);
return new { compiled = type.GetMethod("StopPorterWatch") != null, compiling = EditorApplication.isCompiling,
    playing = EditorApplication.isPlaying, root = CavesOfOoo.Core.SaveGameService.SaveRootOverride };
