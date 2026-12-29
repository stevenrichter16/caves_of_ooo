if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||CavesOfOoo.Core.SaveGameService.SaveRootOverride!=null)throw new InvalidOperationException("Editor unavailable");
var files = new[] { "Assets/Scripts/Gameplay/Items/AcidRinseActions.cs", "Assets/Scripts/Gameplay/Items/WaterskinPart.cs", "Assets/Scripts/Gameplay/Items/LiquidVesselPart.cs", "Assets/Scripts/Gameplay/Items/SettlingTrayPart.cs", "Assets/Scripts/Gameplay/Installations/PackableFixtures.cs", "Assets/Scripts/Gameplay/Items/DirectLiquidPumpPart.cs", "Assets/Tests/EditMode/Gameplay/World/MachineUseGuideTests.cs" };
foreach (string file in files) AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceUpdate);
UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return files;
