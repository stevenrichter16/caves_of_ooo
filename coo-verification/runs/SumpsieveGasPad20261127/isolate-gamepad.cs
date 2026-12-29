const string owner="Codex.SumpsieveGasPad20261127.";
if(!EditorApplication.isPlaying || CavesOfOoo.Core.SaveGameService.SaveRootOverride==null) throw new System.InvalidOperationException("No isolated session");
if(SessionState.GetBool(owner+"gamepadChanged",false))return "already isolated";
var pads=UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Gamepad>().Where(p=>p.enabled).ToArray();
SessionState.SetString(owner+"gamepads",string.Join(",",pads.Select(p=>p.deviceId.ToString()).ToArray()));
SessionState.SetBool(owner+"gamepadChanged",true);
foreach(var pad in pads)UnityEngine.InputSystem.InputSystem.DisableDevice(pad,true);
return new{excluded=pads.Select(p=>p.name).ToArray()};
