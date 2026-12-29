if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || CavesOfOoo.Core.SaveGameService.SaveRootOverride != null)
    throw new InvalidOperationException("Expected idle Editor before importing the verified footing source.");
AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
return "Explicit import and script compilation requested";
