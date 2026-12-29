string owner="Codex.FieldSiteNatural20261129.",name="FieldSiteNatural20261129Keyboard";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new System.InvalidOperationException("No isolated Grovelands red detox session");
if(SessionState.GetBool(owner+"keyJob",false))throw new System.InvalidOperationException("A key sequence is already pending");
var keyboard=UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Keyboard>().Single(k=>k.name==name);
var keys=new [] {new [] {UnityEngine.InputSystem.Key.Slash},new [] {UnityEngine.InputSystem.Key.V},new [] {UnityEngine.InputSystem.Key.E},new [] {UnityEngine.InputSystem.Key.N},new [] {UnityEngine.InputSystem.Key.O},new [] {UnityEngine.InputSystem.Key.M},new [] {UnityEngine.InputSystem.Key.Enter}};
int index=0, phase=0;
double due=0;
SessionState.SetBool(owner+"keyJob",true);
System.Action onInput=null;
onInput=()=>{
    if(UnityEngine.InputSystem.LowLevel.InputState.currentUpdateType!=UnityEngine.InputSystem.LowLevel.InputUpdateType.Dynamic||EditorApplication.timeSinceStartup<due)return;
    if(phase==0){
        keyboard.MakeCurrent();
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(keys[index]));
        phase=1;
        return;
    }
    UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState());
    phase=0;
    due=EditorApplication.timeSinceStartup+.18;
    if(++index<keys.Length)return;
    UnityEngine.InputSystem.InputSystem.onBeforeUpdate-=onInput;
    SessionState.SetBool(owner+"keyJob",false);
};
UnityEngine.InputSystem.InputSystem.onBeforeUpdate+=onInput;
return new{queued=keys.Length};
