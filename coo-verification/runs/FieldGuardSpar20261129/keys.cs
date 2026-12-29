string owner="Codex.FieldGuardSpar20261129.",name="FieldGuardSpar20261129Keyboard";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new System.InvalidOperationException("No isolated Grovelands red detox session");
if(SessionState.GetBool(owner+"keyJob",false))throw new System.InvalidOperationException("A key sequence is already pending");
var keyboard=UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Keyboard>().Single(k=>k.name==name);
var keys=new [] {new [] {UnityEngine.InputSystem.Key.L},new [] {UnityEngine.InputSystem.Key.UpArrow},new [] {UnityEngine.InputSystem.Key.UpArrow},new [] {UnityEngine.InputSystem.Key.UpArrow},new [] {UnityEngine.InputSystem.Key.LeftArrow},new [] {UnityEngine.InputSystem.Key.Enter},new [] {UnityEngine.InputSystem.Key.X}};
int index=0, phase=0;
double due=0;
SessionState.SetBool(owner+"keyJob",true);
EditorApplication.CallbackFunction onInput=null;
onInput=()=>{
    if(EditorApplication.timeSinceStartup<due)return;
    if(phase==0){
        keyboard.MakeCurrent();
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(keys[index]));
        EditorApplication.QueuePlayerLoopUpdate();
        phase=1;
        due=EditorApplication.timeSinceStartup+.07;
        return;
    }
    UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState());
    EditorApplication.QueuePlayerLoopUpdate();
    phase=0;
    due=EditorApplication.timeSinceStartup+.18;
    if(++index<keys.Length)return;
    EditorApplication.update-=onInput;
    SessionState.SetBool(owner+"keyJob",false);
};
EditorApplication.update+=onInput;
return new{queued=keys.Length};
