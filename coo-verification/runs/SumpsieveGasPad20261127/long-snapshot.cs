var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
if(input==null||input.PlayerEntity==null)return new{playing=EditorApplication.isPlaying,missing=true};
var actor=input.PlayerEntity;
var zone=input.CurrentZone;
var cell=zone.GetEntityCell(actor);
return new{
  zone=zone.ZoneID,tick=input.TurnManager.TickCount,hp=actor.GetStatValue("Hitpoints"),x=cell.X,y=cell.Y,drams=CavesOfOoo.Core.TradeSystem.GetDrams(actor),
  mode=typeof(CavesOfOoo.Rendering.InputHandler).GetField("_inputState",f).GetValue(input).ToString(),
  status=actor.GetPart<CavesOfOoo.Core.StatusEffectsPart>().GetAllEffects().Select(e=>new{kind=e.GetType().Name,e.Duration}).ToArray(),
  dressing=actor.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Where(i=>i.BlueprintName=="SoddenFieldDressing"||i.BlueprintName=="SumpsievePad").Select(i=>new{i.ID,i.BlueprintName,n=i.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1}).ToArray(),
  log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(24).Select(m=>m.Text).ToArray()
};
