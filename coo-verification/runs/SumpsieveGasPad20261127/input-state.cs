var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
var pause=input.GetType().GetField("_pauseMenuUI",f).GetValue(input);
return new { playing=EditorApplication.isPlaying, paused=EditorApplication.isPaused, UnityEngine.Application.isFocused,
 mode=input.GetType().GetField("_inputState",f).GetValue(input).ToString(),
 style=UnityEngine.InputSystem.InputSystem.settings.updateMode.ToString(), frame=UnityEngine.Time.frameCount, current=UnityEngine.InputSystem.Keyboard.current?.name, job=SessionState.GetBool("Codex.SumpsieveGasPad20261127.keyJob",false),
 pause=pause==null?null:pause.GetType().GetProperty("IsOpen").GetValue(pause), root=CavesOfOoo.Core.SaveGameService.SaveRootOverride, 
 focused=UnityEditor.EditorWindow.focusedWindow?.GetType().Name};
