var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var tm=input.TurnManager;
return new {enabled=input.isActiveAndEnabled, wait=tm.WaitingForInput, owns=tm.CurrentActor==input.PlayerEntity, 
    keyboard=UnityEngine.InputSystem.Keyboard.current?.name, time=UnityEngine.Time.time, lastMove=input.GetType().GetField("_lastMoveTime",f).GetValue(input),
    release=input.GetType().GetField("_worldActionKeyToRelease",f).GetValue(input).ToString(), mode=input.GetType().GetField("_inputState",f).GetValue(input).ToString(),
    devices=UnityEngine.InputSystem.InputSystem.devices.Select(x=>new {x.name,x.enabled,x.added}).ToArray(),
    last=CavesOfOoo.Core.MessageLog.GetAllEntries().AsEnumerable().Reverse().Where(x=>!x.Text.StartsWith("ÍÍ")).Take(10).Select(x=>x.Text).ToArray()};
