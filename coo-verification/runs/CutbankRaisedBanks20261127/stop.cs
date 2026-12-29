string owner="Codex.CutbankRaisedBanks20261127.",name="CutbankRaisedBanks20261127Keyboard";
var keyboard=UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Keyboard>().SingleOrDefault(k=>k.name==name);
if(SessionState.GetBool(owner+"keyJob",false))throw new InvalidOperationException("Still sending keys");
if(keyboard!=null){
    UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);
    UnityEngine.InputSystem.InputSystem.settings.updateMode=(UnityEngine.InputSystem.InputSettings.UpdateMode)SessionState.GetInt(owner+"mode",1);
}
var mouse=UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Mouse>().SingleOrDefault(m=>m.name=="CutbankRaisedBanks20261127Mouse");
if(mouse!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(mouse);
UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Mouse>().FirstOrDefault()?.MakeCurrent();
UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Keyboard>().FirstOrDefault()?.MakeCurrent();
if(SessionState.GetBool(owner+"backgroundChanged",false)){
    var settings = UnityEngine.InputSystem.InputSystem.settings;
    settings.backgroundBehavior=(UnityEngine.InputSystem.InputSettings.BackgroundBehavior)SessionState.GetInt(owner+"background",0);
    settings.editorInputBehaviorInPlayMode=(UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode)SessionState.GetInt(owner+"editorInput",0);
    SessionState.SetBool(owner+"backgroundChanged",false);
}
if(SessionState.GetBool(owner+"gamepadChanged",false)){
    var ids=SessionState.GetString(owner+"gamepads","").Split(',');
    foreach(var pad in UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Gamepad>())
        if(ids.Contains(pad.deviceId.ToString())) UnityEngine.InputSystem.InputSystem.EnableDevice(pad);
    SessionState.SetBool(owner+"gamepadChanged",false);
}
return CavesOfOoo.Editor.NativeSaveIsolation.Finish(owner,SessionState.GetString(owner+"token",""),0);
