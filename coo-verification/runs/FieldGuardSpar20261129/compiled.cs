return new { compiling=EditorApplication.isCompiling, playing=EditorApplication.isPlaying,
    ready=typeof(CavesOfOoo.Core.FieldSiteDefensePart).GetField("Extended")!=null,
    privateRoot=CavesOfOoo.Core.SaveGameService.SaveRootOverride };
