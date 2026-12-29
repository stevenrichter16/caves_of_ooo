if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||CavesOfOoo.Core.SaveGameService.SaveRootOverride!=null)throw new InvalidOperationException("Editor unavailable");
var files = new[] { "Assets/Resources/Content/Blueprints/Objects.json", "Assets/Scripts/Gameplay/Installations/FieldSitePart.cs", "Assets/Scripts/Gameplay/Items/CargoSledPart.cs", "Assets/Tests/EditMode/Gameplay/Combat/FieldSiteCoverageTests.cs", "Assets/Tests/EditMode/Gameplay/Combat/SoddenFieldSiteEncounterTests.cs", "Assets/Tests/EditMode/Gameplay/World/CargoSledTests.cs" };
foreach (string file in files) AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceUpdate);
UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return files;
