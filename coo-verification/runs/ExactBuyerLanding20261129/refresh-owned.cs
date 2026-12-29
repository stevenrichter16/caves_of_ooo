if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
    || CavesOfOoo.Core.SaveGameService.SaveRootOverride != null)
    throw new InvalidOperationException("Editor unavailable");
var files = new[] {
    "Assets/Scripts/Gameplay/AI/GleanersClayBuyerPart.cs",
    "Assets/Tests/EditMode/Gameplay/Inventory/GleanersClayBuyerTests.cs"
};
foreach (var file in files) AssetDatabase.ImportAsset(file, ImportAssetOptions.ForceUpdate);
UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
return files;
