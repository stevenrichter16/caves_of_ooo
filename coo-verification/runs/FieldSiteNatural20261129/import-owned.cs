if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || CavesOfOoo.Core.SaveGameService.SaveRootOverride != null)
    throw new System.InvalidOperationException("Editor is already running an operation");
foreach (string asset in new[] { "Assets/Scripts/Gameplay/AI/Goals/BoredGoal.cs", "Assets/Scripts/Gameplay/AI/FindPath.cs",
    "Assets/Scripts/Gameplay/Installations/FieldSiteEncounters.cs", "Assets/Scripts/Gameplay/Installations/FieldSitePart.cs",
    "Assets/Scripts/Gameplay/Installations/FieldSiteAssignments.cs", "Assets/Tests/EditMode/Gameplay/Combat/FieldSiteNaturalEncounterTests.cs" })
    AssetDatabase.ImportAsset(asset, ImportAssetOptions.ForceUpdate);
UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
return "Requested compilation of natural Stump encounters";
