const string owner = "Codex.InventoryToolSections20261128.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No isolated Tools playtest.");
var keyboard=UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Keyboard>()
    .Single(k=>k.name=="InventoryToolSections20261128Keyboard");
UnityEngine.InputSystem.InputSystem.EnableDevice(keyboard);
keyboard.MakeCurrent();
return new { keyboard = keyboard.name, keyboard.enabled };
