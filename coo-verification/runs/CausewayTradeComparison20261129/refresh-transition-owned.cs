if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || CavesOfOoo.Core.SaveGameService.SaveRootOverride!=null)
    throw new InvalidOperationException("Editor unavailable");
var files=new[] { "Assets/Scripts/Presentation/Input/InputHandler.cs", "Assets/Tests/EditMode/Gameplay/Economy/ConcordAccountTests.cs",
    "Assets/Tests/EditMode/Gameplay/Turns/PlayerTurnZoneContextTests.cs", "Assets/Tests/EditMode/Gameplay/World/DensityTravellerIntegrationContractTests.cs" };
foreach(string file in files) AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceUpdate);
UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
return files;
