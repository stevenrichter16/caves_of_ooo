string owner="Codex.SoddenDressingActive20261127.",name="SoddenDressingActive20261127Keyboard";
var keyboard=UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Keyboard>().SingleOrDefault(k=>k.name==name);
if(SessionState.GetBool(owner+"keyJob",false))throw new InvalidOperationException("Still sending keys");
if(keyboard!=null){
    UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);
    UnityEngine.InputSystem.InputSystem.settings.updateMode=(UnityEngine.InputSystem.InputSettings.UpdateMode)SessionState.GetInt(owner+"mode",1);
}
var mouse=UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Mouse>().SingleOrDefault(m=>m.name=="SoddenDressingActive20261127Mouse");
if(mouse!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(mouse);
UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Mouse>().FirstOrDefault()?.MakeCurrent();
UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Keyboard>().FirstOrDefault()?.MakeCurrent();
return CavesOfOoo.Editor.NativeSaveIsolation.Finish(owner,SessionState.GetString(owner+"token",""),0);
