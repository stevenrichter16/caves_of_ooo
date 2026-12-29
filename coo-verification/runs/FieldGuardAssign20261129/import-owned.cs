if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || CavesOfOoo.Core.SaveGameService.SaveRootOverride != null)
    throw new System.InvalidOperationException("Editor is already running an operation");
foreach (string asset in new[] { "Assets/Resources/Content/Blueprints/Objects.json", "Assets/Resources/Content/Data/PackableFixtures.json",
    "Assets/Scripts/Gameplay/Installations/FieldSiteAssignments.cs", "Assets/Scripts/Gameplay/Installations/FieldSitePart.cs",
    "Assets/Scripts/Gameplay/Installations/HeldFixtureActions.cs", "Assets/Scripts/Gameplay/Installations/PackableFixtures.cs",
    "Assets/Scripts/Gameplay/Preparation/PreparationRecipePart.cs", "Assets/Tests/EditMode/Gameplay/Combat/FieldSiteAssignmentTests.cs" })
    AssetDatabase.ImportAsset(asset, ImportAssetOptions.ForceUpdate);
UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
return "Requested compilation of the guard assignment";
