if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || CavesOfOoo.Core.SaveGameService.SaveRootOverride != null) return "working";
var files = new[] {
    "Assets/Scripts/Gameplay/Exploration/SecondExplorationServices.cs",
    "Assets/Tests/EditMode/Gameplay/World/SecondExplorationServicesTests.cs",
    "Assets/Tests/EditMode/Gameplay/World/SecondExplorationAdversarialTests.cs"
};
foreach (string file in files) AssetDatabase.ImportAsset(file, ImportAssetOptions.ForceUpdate);
return files;
