var type=typeof(CavesOfOoo.Core.FieldSitePart).Assembly.GetType("CavesOfOoo.Core.FieldSiteCoverage+Report");
return new { compiling=EditorApplication.isCompiling, playing=EditorApplication.isPlaying,
    ready=type?.GetProperty("CoveredCount")!=null, privateRoot=CavesOfOoo.Core.SaveGameService.SaveRootOverride };
