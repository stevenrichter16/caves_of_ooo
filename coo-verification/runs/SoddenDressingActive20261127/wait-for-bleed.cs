string owner="Codex.SoddenDressingActive20261127.",name="SoddenDressingActive20261127Keyboard";
if(SessionState.GetBool(owner+"keyJob",false))throw new System.InvalidOperationException("A key sequence is already pending");
var keyboard=UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Keyboard>().Single(k=>k.name==name);
var keys=Enumerable.Range(0,6).Select(i=>new[]{UnityEngine.InputSystem.Key.Period}).ToArray();
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor = input.PlayerEntity;
var startingZone = input.CurrentZone;
if(startingZone.ZoneID!="Overworld.16.8.0") throw new System.InvalidOperationException("Unexpected playtest region");
var status = actor.GetPart<CavesOfOoo.Core.StatusEffectsPart>();
int startTick = input.TurnManager.TickCount;
int index=0, phase=0;
double due=0;
SessionState.SetBool(owner+"keyJob",true);
System.Action onInput=null;
onInput=()=>{
    if(UnityEngine.InputSystem.LowLevel.InputState.currentUpdateType!=UnityEngine.InputSystem.LowLevel.InputUpdateType.Dynamic||EditorApplication.timeSinceStartup<due)return;
    if(phase==0){
        if(input.PlayerEntity!=actor || input.CurrentZone!=startingZone || actor.GetStatValue("Hitpoints")<=27
            || status.GetAllEffects().Any(e => e is CavesOfOoo.Core.BleedingEffect && e.Duration!=0)
            || (index>0 && input.TurnManager.TickCount<=startTick+(index-1)*10)) {
            UnityEngine.InputSystem.InputSystem.onBeforeUpdate-=onInput;
            SessionState.SetBool(owner+"keyJob",false);
            return;
        }
        keyboard.MakeCurrent();
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(keys[index]));
        phase=1;
        return;
    }
    UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState());
    phase=0;
    due=EditorApplication.timeSinceStartup+.08;
    if(++index<keys.Length)return;
    UnityEngine.InputSystem.InputSystem.onBeforeUpdate-=onInput;
    SessionState.SetBool(owner+"keyJob",false);
};
UnityEngine.InputSystem.InputSystem.onBeforeUpdate+=onInput;
return new{queued=keys.Length};
