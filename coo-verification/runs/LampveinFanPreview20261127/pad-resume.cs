const string owner="Codex.LampveinFanPreview20261127.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(!EditorApplication.isPlaying||root==null||root!=SessionState.GetString(owner+"root","")||SessionState.GetBool(owner+"padJob",false))
    throw new InvalidOperationException("No isolated boot input");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var boot=input.GetType().GetField("_bootMenuController",flags).GetValue(input) as CavesOfOoo.Rendering.BootMenuController;
if(boot?.IsActive!=true)throw new InvalidOperationException("Continue prompt is closed");
var prior=UnityEngine.InputSystem.Gamepad.current;
var pad=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>("LampveinBootPad");
pad.MakeCurrent();
SessionState.SetBool(owner+"padJob",true);
int frame=0;
Action pump=null;
pump=()=>{
    if(UnityEngine.InputSystem.LowLevel.InputState.currentUpdateType!=UnityEngine.InputSystem.LowLevel.InputUpdateType.Dynamic)return;
    if(frame++==0){
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new UnityEngine.InputSystem.LowLevel.GamepadState().WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.South));
    }else{
        UnityEngine.InputSystem.InputSystem.onBeforeUpdate-=pump;
        UnityEngine.InputSystem.InputSystem.RemoveDevice(pad);
        if(prior!=null&&prior.added)prior.MakeCurrent();
        SessionState.SetBool(owner+"padJob",false);
    }
};
UnityEngine.InputSystem.InputSystem.onBeforeUpdate+=pump;
return true;
