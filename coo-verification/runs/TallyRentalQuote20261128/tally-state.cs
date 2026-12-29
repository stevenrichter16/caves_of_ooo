var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;
var actor=input.PlayerEntity;
var at=zone.GetEntityCell(actor);
var owners=zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="Quartermaster")
  .Select(e=>{var cell=zone.GetEntityCell(e); var inv=e.GetPart<CavesOfOoo.Core.InventoryPart>(); return new{ id=e.ID,name=e.GetDisplayName(),x=cell.X,y=cell.Y,cell.IsVisible, stock=inv.Objects.Where(i=>i.GetPart<CavesOfOoo.Core.MeleeWeaponPart>()!=null).Select(i=>new {i.ID,i.BlueprintName}).ToArray() };}).ToArray();
return new {zone=zone.ZoneID,x=at.X,y=at.Y,ink=CavesOfOoo.Core.RentalSystem.GetInk(actor),tick=CavesOfOoo.Core.TurnManager.Active.TickCount,owners};
