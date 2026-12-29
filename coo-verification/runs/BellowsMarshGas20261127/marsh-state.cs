var i=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=i.PlayerEntity;
var zone=i.CurrentZone;
var cell=zone.GetEntityCell(actor);
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var source=zone.GetReadOnlyEntities().FirstOrDefault(e=>e.ID=="11384");
var gases=zone.GetReadOnlyEntities().Where(e=>e.GetPart<CavesOfOoo.Core.GasPoolPart>()!=null).Select(e=>{
  var c=zone.GetEntityCell(e);
  var pool=e.GetPart<CavesOfOoo.Core.GasPoolPart>();
  return new{e.ID,pool.GasId,pool.Density,pool.Level,creator=pool.Creator?.ID,pool.Stable,x=c.X,y=c.Y,visible=c.IsVisible,explored=c.Explored};
}).ToArray();
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
return new{zone=zone.ZoneID,x=cell.X,y=cell.Y,tick=i.TurnManager.TickCount,hp=actor.GetStatValue("Hitpoints"),gas=gases,
    burning=source?.GetEffect<CavesOfOoo.Core.BurningEffect>()!=null,heat=source?.GetPart<CavesOfOoo.Core.ThermalPart>()?.Temperature,
    bellows=pack.Objects.Where(e=>e.BlueprintName=="HandBellows").Select(e=>e.ID).ToArray(),
    statuses=actor.GetPart<CavesOfOoo.Core.StatusEffectsPart>()?.GetAllEffects().Select(e=>new{type=e.GetType().Name,e.Duration}).ToArray(),
    mode=typeof(CavesOfOoo.Rendering.InputHandler).GetField("_inputState",f).GetValue(i).ToString(),
    log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(18).Select(e=>e.Text).ToArray()};
