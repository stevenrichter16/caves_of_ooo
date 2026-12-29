var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity; var zone=input.CurrentZone; var at=zone.GetEntityCell(actor);
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var selected=new HashSet<string>{"5af19e50c1904d1bae18f0978a67e61a","25611"};
var objects=pack.Objects.Concat(pack.EquippedItems.Values).Concat(zone.GetReadOnlyEntities()).Where(e=>e!=null&&selected.Contains(e.ID)).Distinct().Select(e=>{
   var cell=zone.GetEntityCell(e); var phys=e.GetPart<CavesOfOoo.Core.PhysicsPart>(); var wet=e.GetEffect<CavesOfOoo.Core.WetEffect>();
   return new {e.ID,e.BlueprintName,name=e.GetDisplayName(),x=cell?.X,y=cell?.Y,visible=cell?.IsVisible,held=phys?.InInventory?.ID,equipped=phys?.Equipped?.ID,
        wet=wet?.Moisture??0f,wetDuration=wet?.Duration,fuel=e.GetPart<CavesOfOoo.Core.FuelPart>()?.FuelMass,
        light=e.GetPart<CavesOfOoo.Core.LightSourcePart>()?.Enabled,temperature=e.GetPart<CavesOfOoo.Core.ThermalPart>()?.Temperature};
}).ToArray();
return new {zone=zone.ZoneID,actor=actor.ID,x=at.X,y=at.Y,tick=input.TurnManager.TickCount,hp=actor.GetStatValue("Hitpoints"),sp=actor.GetStatValue("SP"),
    drams=CavesOfOoo.Core.TradeSystem.GetDrams(actor),objects,log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(24).Select(e=>e.Text).ToArray()};
