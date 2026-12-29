if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||CavesOfOoo.Core.SaveGameService.SaveRootOverride!=null) return "working";
var files=new[]{"Assets/Scripts/Gameplay/World/PeatWorksClayOrderPart.cs", "Assets/Scripts/Gameplay/World/PeatWorksCutterSite.cs", "Assets/Scripts/Gameplay/Installations/FieldPickupPlanPart.cs", "Assets/Scripts/Gameplay/Installations/HeldFixtureActions.cs", "Assets/Scripts/Gameplay/Turns/TurnManager.cs", "Assets/Scripts/Gameplay/Economy/TradeSystem.cs", "Assets/Tests/EditMode/Gameplay/World/PeatWorksStillRecoveryTests.cs", "Assets/Tests/EditMode/Gameplay/World/HeldFixtureAdversarialTests.cs"};
foreach (string path in files) AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
return files;
