if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||CavesOfOoo.Core.SaveGameService.SaveRootOverride!=null)throw new InvalidOperationException("Editor unavailable");
var files = new[] { "Assets/Scripts/Gameplay/Entities/UseGuide.cs", "Assets/Resources/Content/Blueprints/Objects.json" };
foreach (string file in files) AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceUpdate);
UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return files;
