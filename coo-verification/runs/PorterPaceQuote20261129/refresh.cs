if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || CavesOfOoo.Core.SaveGameService.SaveRootOverride != null)
    throw new InvalidOperationException("Expected the normal Editor to be idle before refresh.");
EditorApplication.delayCall += () => {
    AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
    UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
};
return "Refresh requested";
