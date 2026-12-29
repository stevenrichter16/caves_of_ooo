const string owner = "Codex.PorterShallowFooting20261129.";
const string keyboardName = "PorterShallowFooting20261129Keyboard";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No owned Porter shallow footing supply runtime");
if (UnityEngine.InputSystem.InputSystem.devices.Any(device => device.name == keyboardName))
    return "ready";
var input = UnityEngine.InputSystem.InputSystem.settings;
SessionState.SetInt(owner + "mode", (int)input.updateMode);
SessionState.SetInt(owner + "originalKeyboard", UnityEngine.InputSystem.Keyboard.current?.deviceId ?? -1);
SessionState.SetBool(owner + "inputModeChanged", true);
input.updateMode = UnityEngine.InputSystem.InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
var keyboard = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>(keyboardName);
keyboard.MakeCurrent();
return new { keyboard = keyboard.name };
