if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||CavesOfOoo.Core.SaveGameService.SaveRootOverride!=null)throw new InvalidOperationException("Editor unavailable");
var files = new[] { "Assets/Scripts/Gameplay/Entities/ExamineDocumentBuilder.cs", "Assets/Scripts/Gameplay/Items/MaterialUseDescription.cs", "Assets/Scripts/Presentation/UI/InventoryUI.Clarity.cs", "Assets/Scripts/Presentation/UI/InventoryUI.LedgerView.cs", "Assets/Tests/EditMode/Presentation/Input/InventoryDetailsPresentationTests.cs" };
foreach (string file in files) AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceUpdate);
UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return files;
