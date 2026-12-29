const string owner = "Codex.PorterShallowFooting20261129.";
string token = SessionState.GetString(owner + "token", "");
string root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (root == null || root != SessionState.GetString(owner + "root", "") || !Guid.TryParseExact(token, "N", out _))
    throw new InvalidOperationException("The Porter shallow footing supply owner no longer controls the save override");
if (SessionState.GetBool(owner + "keyJob", false))
    throw new InvalidOperationException("The Porter shallow footing supply keyboard is still sending keys");

var settings = UnityEngine.InputSystem.InputSystem.settings;
var extraMouse = UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Mouse>()
    .SingleOrDefault(device => device.name == "PorterShallowFooting20261129Mouse");
if (extraMouse != null)
{
    UnityEngine.InputSystem.InputSystem.RemoveDevice(extraMouse);
    UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Mouse>()
        .FirstOrDefault(device => device.deviceId == SessionState.GetInt(owner + "originalMouse", -1))?.MakeCurrent();
}
var keyboard = UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Keyboard>()
    .SingleOrDefault(device => device.name == "PorterShallowFooting20261129Keyboard");
if (keyboard != null)
    UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);
if (SessionState.GetBool(owner + "inputModeChanged", false))
{
    settings.updateMode = (UnityEngine.InputSystem.InputSettings.UpdateMode)SessionState.GetInt(owner + "mode", 0);
    var original = UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Keyboard>()
        .FirstOrDefault(device => device.deviceId == SessionState.GetInt(owner + "originalKeyboard", -1));
    original?.MakeCurrent();
    SessionState.SetBool(owner + "inputModeChanged", false);
}
if (SessionState.GetBool(owner + "backgroundChanged", false))
{
    settings.backgroundBehavior = (UnityEngine.InputSystem.InputSettings.BackgroundBehavior)SessionState.GetInt(owner + "background", 0);
    settings.editorInputBehaviorInPlayMode = (UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode)SessionState.GetInt(owner + "editorInput", 0);
    SessionState.SetBool(owner + "backgroundChanged", false);
}
CavesOfOoo.Core.NativeAuditBootstrapSettings.RequestedSeed = SessionState.GetInt(owner + "previousSeed", 0);
CavesOfOoo.Core.NativeAuditBootstrapSettings.AllowStartingBuildChoice = SessionState.GetBool(owner + "previousBuildChoice", false);
string old = SessionState.GetString(owner + "lastScenario", "");
CavesOfOoo.Scenarios.ScenarioRunner.LastLaunched = string.IsNullOrEmpty(old) ? null : System.Type.GetType(old, false);
CavesOfOoo.Scenarios.ScenarioRunner.LastWildStart = SessionState.GetBool(owner + "lastWild", false);
CavesOfOoo.Scenarios.ScenarioRunner.LastWildBiome = (CavesOfOoo.Core.BiomeType)SessionState.GetInt(owner + "lastBiome", 0);
CavesOfOoo.Scenarios.ScenarioRunner.LastWildDepth = SessionState.GetInt(owner + "lastDepth", 0);
CavesOfOoo.Scenarios.ScenarioRunner.LastStartZoneID = SessionState.GetString(owner + "lastStart", "");
return CavesOfOoo.Editor.NativeSaveIsolation.Finish(owner, token, 0);
