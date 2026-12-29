var i=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var kb=UnityEngine.InputSystem.Keyboard.current;
var devices=UnityEngine.InputSystem.InputSystem.devices.Select(d=>new{d.name,d.enabled,d.deviceId}).ToArray();
return new { paused=EditorApplication.isPaused, frame=Time.frameCount, timeScale=Time.timeScale,
    focusedWindow=UnityEditor.EditorWindow.focusedWindow?.GetType().Name, gameFocused=Application.isFocused,
    enabled=i?.enabled, keyboard=kb?.name, devices, update=UnityEngine.InputSystem.InputSystem.settings.updateMode.ToString(),
    keyJob=SessionState.GetBool("Codex.InventoryTools20261128.keyJob",false) };
