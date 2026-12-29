if(EditorApplication.isPlayingOrWillChangePlaymode || CavesOfOoo.Core.SaveGameService.SaveRootOverride != null)
    throw new InvalidOperationException("Editor unavailable");
AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
return true;
