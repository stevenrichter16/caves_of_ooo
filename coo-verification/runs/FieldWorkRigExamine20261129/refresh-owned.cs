if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || CavesOfOoo.Core.SaveGameService.SaveRootOverride != null) return "working";
var files = new[] { "Assets/Scripts/Gameplay/Weaponcraft/ForgePart.cs", "Assets/Scripts/Gameplay/Entities/ExaminablePart.cs", "Assets/Scripts/Gameplay/Entities/ExamineDocumentBuilder.cs", "Assets/Tests/EditMode/Gameplay/World/StationReaderTests.cs" };
foreach (string file in files) AssetDatabase.ImportAsset(file, ImportAssetOptions.ForceUpdate);
return files;
