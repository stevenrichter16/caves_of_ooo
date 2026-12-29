var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity; var zone=input.CurrentZone; var at=zone.GetEntityCell(actor);
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
return new {zone=zone.ZoneID,x=at.X,y=at.Y,tick=input.TurnManager.TickCount,hp=actor.GetStatValue("Hitpoints"),
  crops=zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="PrismreedCrop").Select(e=>{var c=zone.GetEntityCell(e);return new {e.ID,x=c.X,y=c.Y,c.IsVisible,stage=e.GetPart<CavesOfOoo.Core.CropPart>().GrowthStage};}).ToArray(),
  pith=pack.Objects.Where(e=>e.BlueprintName=="PrismreedPith").Select(e=>new {e.ID,n=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1}).ToArray(),
  fire=zone.GetReadOnlyEntities().Where(e=>e.HasPart<CavesOfOoo.Core.CampfirePart>()).Select(e=>{var c=zone.GetEntityCell(e);return new {e.ID,x=c.X,y=c.Y,temperature=e.GetPart<CavesOfOoo.Core.ThermalPart>()?.Temperature};}).ToArray()};
