var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var settings = UnityEngine.InputSystem.InputSystem.settings;
return new {playing=EditorApplication.isPlaying,paused=EditorApplication.isPaused,compiling=EditorApplication.isCompiling,
  zone=input?.CurrentZone?.ZoneID, player=input?.PlayerEntity?.ID, focus=EditorWindow.focusedWindow?.GetType().Name,
  keyboard=UnityEngine.InputSystem.Keyboard.current?.name, keyboardEnabled=UnityEngine.InputSystem.Keyboard.current?.enabled,
  keyJob=SessionState.GetBool("Codex.SoundingRodHearing20261127.keyJob",false),
  update=settings.updateMode.ToString(), bg=settings.backgroundBehavior.ToString()};
