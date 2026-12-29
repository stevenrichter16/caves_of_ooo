const string owner = "Codex.GleanersBuyerQualification20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No isolated Tools playtest.");
var keyboard=UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Keyboard>()
    .Single(k=>k.name=="GleanersBuyerQualification20261129Keyboard");
UnityEngine.InputSystem.InputSystem.EnableDevice(keyboard);
keyboard.MakeCurrent();
return new { keyboard = keyboard.name, keyboard.enabled };
