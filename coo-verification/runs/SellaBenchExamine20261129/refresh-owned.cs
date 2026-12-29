if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || CavesOfOoo.Core.SaveGameService.SaveRootOverride != null) return "working";
var files = new[] {
    "Assets/Scripts/Gameplay/World/SoddenPreparationPart.cs",
    "Assets/Scripts/Gameplay/Entities/ExaminablePart.cs",
    "Assets/Resources/Content/Blueprints/Objects.json",
    "Assets/Tests/EditMode/Gameplay/World/SoddenPreparationTests.cs",
    "Assets/Tests/EditMode/Gameplay/Entities/StateReaderTests.cs"
};
foreach (string file in files) AssetDatabase.ImportAsset(file, ImportAssetOptions.ForceUpdate);
return files;
