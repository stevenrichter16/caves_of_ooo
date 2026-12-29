if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || CavesOfOoo.Core.SaveGameService.SaveRootOverride != null) throw new InvalidOperationException("Editor is busy");
foreach(var asset in new[] { "Assets/Scripts/Gameplay/AI/GleanersClayBuyerPart.cs",
"Assets/Scripts/Gameplay/AI/LocalPorterPart.cs",
"Assets/Scripts/Gameplay/World/GleanersBuyerSite.cs",
"Assets/Scripts/Gameplay/World/Map/OverworldZoneManager.cs",
"Assets/Scripts/Gameplay/Items/DeliveryStoragePart.cs",
"Assets/Scripts/Gameplay/Turns/TurnManager.cs",
"Assets/Resources/Content/Blueprints/Objects.json",
"Assets/Tests/EditMode/Gameplay/Inventory/GleanersClayBuyerTests.cs" }) AssetDatabase.ImportAsset(asset, ImportAssetOptions.ForceUpdate);
UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
return "Requested Gleaners buyer compilation";
