string owner="Codex.SoddenDressingActive20261127.",name="SoddenDressingActive20261127Keyboard";
if(!EditorApplication.isPlaying||CavesOfOoo.Core.SaveGameService.SaveRootOverride==null)throw new System.InvalidOperationException("No owned runtime");
if(UnityEngine.InputSystem.InputSystem.devices.Any(d=>d.name==name))return "ready";
SessionState.SetInt(owner+"mode",(int)UnityEngine.InputSystem.InputSystem.settings.updateMode);
UnityEngine.InputSystem.InputSystem.settings.updateMode=UnityEngine.InputSystem.InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
var kb=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>(name);
kb.MakeCurrent();
return new {keyboard=kb.name,view=EditorWindow.GetWindow(System.Type.GetType("UnityEditor.GameView,UnityEditor")).position};
