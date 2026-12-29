return new {compiling=EditorApplication.isCompiling, playing=EditorApplication.isPlaying,
    ready=typeof(CavesOfOoo.Core.Entity).Assembly.GetType("CavesOfOoo.Core.PeatWorksCutterPart") != null,
    root=CavesOfOoo.Core.SaveGameService.SaveRootOverride};
