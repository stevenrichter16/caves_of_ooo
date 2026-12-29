if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||CavesOfOoo.Core.SaveGameService.SaveRootOverride!=null)throw new InvalidOperationException("Editor unavailable");
var files = new[] {"Assets/Scripts/Gameplay/AI/LocalPorterPart.cs","Assets/Scripts/Gameplay/Installations/FieldPickupPlanPart.cs",
    "Assets/Scripts/Gameplay/Entities/ExamineDocumentBuilder.cs",
    "Assets/Scripts/Gameplay/World/WorldResourceActions.cs","Assets/Scripts/Gameplay/Installations/FieldSiteCoverage.cs",
    "Assets/Scripts/Gameplay/Installations/FieldSitePart.cs","Assets/Scripts/Gameplay/Installations/HeldPlaces.cs","Assets/Tests/EditMode/Gameplay/Combat/FieldSiteCoverageTests.cs","Assets/Tests/EditMode/Gameplay/Combat/SoddenFieldSiteEncounterTests.cs"};
foreach (var file in files) AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceUpdate);
UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return files;
