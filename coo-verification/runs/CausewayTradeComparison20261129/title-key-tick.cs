const string owner = "Codex.CausewayTradeComparison20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(string.IsNullOrEmpty(root)||root!=SessionState.GetString(owner+"root","")||!EditorApplication.isPlaying)
    throw new System.InvalidOperationException("Wrong owned title");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var gate=input.GetType().GetField("_bootMenuController",flags).GetValue(input) as CavesOfOoo.Rendering.BootMenuController;
if (gate==null || !gate.IsActive || input.CurrentZone==null)
    throw new System.InvalidOperationException("Title not ready");
var keyboard=UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Keyboard>()
    .Single(k=>k.name=="CausewayTradeComparison20261129Keyboard");
keyboard.MakeCurrent();
UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.C));
UnityEngine.InputSystem.InputSystem.Update();
bool saw=keyboard.cKey.wasPressedThisFrame;
if(saw)input.GetType().GetMethod("UpdateInput",flags).Invoke(input,null);
UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState());
UnityEngine.InputSystem.InputSystem.Update();
SessionState.SetBool(owner+"keyJob",false);
return new { saw, player=input.PlayerEntity==null?null:input.PlayerEntity.ID, zone=input.CurrentZone==null?null:input.CurrentZone.ZoneID };
