if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
    || CavesOfOoo.Core.SaveGameService.SaveRootOverride != null)
    throw new InvalidOperationException("Editor unavailable");
var files = new[] {
    "Assets/Scripts/Gameplay/Preparation/PreparationRecipePart.cs",
    "Assets/Tests/EditMode/Gameplay/Combat/FieldSiteAssignmentTests.cs"
};
foreach (var file in files) AssetDatabase.ImportAsset(file, ImportAssetOptions.ForceUpdate);
UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
return files;
