var all = UnityEngine.Object.FindObjectsByType<CavesOfOoo.Rendering.InputHandler>(FindObjectsInactive.Include, FindObjectsSortMode.None);
var b = UnityEngine.Object.FindObjectsByType<CavesOfOoo.GameBootstrap>(FindObjectsInactive.Include, FindObjectsSortMode.None);
var f = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
return new
{
    focus = EditorWindow.focusedWindow?.GetType().FullName,
    timeScale = Time.timeScale,
    paused = EditorApplication.isPaused,
    keyJob = SessionState.GetBool("Codex.WellmeetMiddayShade20261128.keyJob", false),
    focused = Application.isFocused,
    keyboards = UnityEngine.InputSystem.InputSystem.devices.Where(d => d is UnityEngine.InputSystem.Keyboard).Select(d=>new { d.name,d.deviceId,d.enabled }).ToArray(),
    currentKeyboard = UnityEngine.InputSystem.Keyboard.current?.name,
    inputs = all.Select(i => new { name=i.gameObject.name, i.enabled, active=i.gameObject.activeInHierarchy,
        player=i.PlayerEntity?.ID, zone=i.CurrentZone?.ZoneID,
        mode=typeof(CavesOfOoo.Rendering.InputHandler).GetField("_inputState",f)?.GetValue(i)?.ToString(),
        controller=typeof(CavesOfOoo.Rendering.InputHandler).GetField("_bootMenuController",f)?.GetValue(i)?.GetType().FullName }).ToArray(),
    bootstrap=b.Select(i => new { name=i.gameObject.name, i.enabled, active=i.gameObject.activeInHierarchy,
        player=(typeof(CavesOfOoo.GameBootstrap).GetField("_player",f)?.GetValue(i) as CavesOfOoo.Core.Entity)?.ID }).ToArray()
};
