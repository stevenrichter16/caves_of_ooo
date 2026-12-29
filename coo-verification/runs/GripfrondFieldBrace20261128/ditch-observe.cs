var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;
var zone=input.CurrentZone;
var at=zone.GetEntityCell(actor);
var rivals=zone.GetReadOnlyEntities().Where(e=>e.BlueprintName.Contains("Ditch")).Select(e=>new {id=e.ID,bp=e.BlueprintName,
  x=zone.GetEntityCell(e)?.X,y=zone.GetEntityCell(e)?.Y,visible=zone.GetEntityCell(e)?.IsVisible,
  worn=e.GetPart<CavesOfOoo.Core.InventoryPart>()?.EquippedItems.Values.Distinct().Select(a=>new{a.ID,a.BlueprintName}).ToArray()}).ToArray();
return new {zone=zone.ZoneID,x=at.X,y=at.Y,tick=input.TurnManager.TickCount,hp=actor.GetStatValue("Hitpoints"),rivals};
