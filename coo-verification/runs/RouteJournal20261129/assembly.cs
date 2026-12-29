var type = typeof(CavesOfOoo.Rendering.InputHandler);
return new { compiled = type.Assembly.GetType("CavesOfOoo.Core.RecordedRoutesPart") != null, compiling = EditorApplication.isCompiling,
    playing = EditorApplication.isPlaying, root = CavesOfOoo.Core.SaveGameService.SaveRootOverride };
