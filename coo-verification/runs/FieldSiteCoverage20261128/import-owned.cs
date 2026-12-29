if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || CavesOfOoo.Core.SaveGameService.SaveRootOverride != null)
    throw new System.InvalidOperationException("Editor is already running an operation");
foreach (string asset in new[] { "Assets/Scripts/Gameplay/Installations/FieldSiteCoverage.cs", "Assets/Scripts/Gameplay/Installations/FieldSitePart.cs", "Assets/Tests/EditMode/Gameplay/Combat/FieldSiteCoverageTests.cs" })
    AssetDatabase.ImportAsset(asset, ImportAssetOptions.ForceUpdate);
UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
return "Requested compilation of the coverage preview";
