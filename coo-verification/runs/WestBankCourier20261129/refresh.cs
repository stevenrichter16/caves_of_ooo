if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || CavesOfOoo.Core.SaveGameService.SaveRootOverride != null)
    throw new InvalidOperationException("Expected the normal Editor to be idle before refresh.");
AssetDatabase.Refresh();
return "Refresh requested";
