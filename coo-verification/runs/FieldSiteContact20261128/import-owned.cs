if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
   CavesOfOoo.Core.SaveGameService.SaveRootOverride!=null)
 throw new System.InvalidOperationException("Editor is already running an operation");
AssetDatabase.ImportAsset("Assets/Scripts/Gameplay/Installations/FieldSitePart.cs",ImportAssetOptions.ForceUpdate);
AssetDatabase.ImportAsset("Assets/Tests/EditMode/Gameplay/Combat/FieldSiteContactTests.cs",ImportAssetOptions.ForceUpdate);
UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
return "Requested compilation of the contact pilot";
