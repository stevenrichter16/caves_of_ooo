const string interruptedOwner = "Codex.StumpSprayLedge20261127.";
var interruptedRoot = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
var interruptedRuntime = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
if (interruptedRoot != null && interruptedRoot == SessionState.GetString(interruptedOwner + "root", "")
    && !EditorApplication.isCompiling && interruptedRuntime?.PlayerEntity == null)
    SessionState.SetBool(interruptedOwner + "keyJob", false);
const string owner = "Codex.StumpSprayLedge20261127.";
string token = SessionState.GetString(owner + "token", "");
string root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (root == null || root != SessionState.GetString(owner + "root", "") || !Guid.TryParseExact(token, "N", out _))
    throw new InvalidOperationException("The Stump owner no longer controls the save override");
if (SessionState.GetBool(owner + "keyJob", false))
    throw new InvalidOperationException("The Stump keyboard is still sending keys");

var settings = UnityEngine.InputSystem.InputSystem.settings;
var keyboard = UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Keyboard>()
    .SingleOrDefault(device => device.name == "StumpSprayLedge20261127Keyboard");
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
