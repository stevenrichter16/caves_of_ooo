var settings = UnityEngine.InputSystem.InputSystem.settings;
return new
{
    playing = EditorApplication.isPlaying,
    changing = EditorApplication.isPlayingOrWillChangePlaymode,
    sceneDirty = UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty,
    saveRoot = CavesOfOoo.Core.SaveGameService.SaveRootOverride,
    seed = CavesOfOoo.Core.NativeAuditBootstrapSettings.RequestedSeed,
    buildChoice = CavesOfOoo.Core.NativeAuditBootstrapSettings.AllowStartingBuildChoice,
    lastScenario = CavesOfOoo.Scenarios.ScenarioRunner.LastLaunched?.AssemblyQualifiedName,
    pendingScenario = CavesOfOoo.Scenarios.ScenarioRunner.PendingScenario != null,
    updateMode = settings.updateMode.ToString(),
    editorInput = settings.editorInputBehaviorInPlayMode.ToString(),
    background = settings.backgroundBehavior.ToString(),
    ownedKeyboard = UnityEngine.InputSystem.InputSystem.devices.Any(device => device.name == "EquipmentGearDensity20261129Keyboard"),
    ownedMouse = UnityEngine.InputSystem.InputSystem.devices.Any(device => device.name == "EquipmentGearDensity20261129Mouse")
};
