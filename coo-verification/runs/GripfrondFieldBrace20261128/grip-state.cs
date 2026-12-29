var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity; var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var zone=input.CurrentZone; var at=zone.GetEntityCell(actor);
var crop=zone.GetReadOnlyEntities().FirstOrDefault(e=>e.ID=="31017");
var young=zone.GetReadOnlyEntities().FirstOrDefault(e=>e.ID=="31018");
var brace=actor.GetEffect<CavesOfOoo.Core.EquipmentBraceEffect>();
var wall=zone.GetReadOnlyEntities().FirstOrDefault(e=>e.ID=="30316");
var wallAt=wall==null?null:zone.GetEntityCell(wall);
return new {zone=zone.ZoneID,x=at.X,y=at.Y,tick=input.TurnManager.TickCount,hp=actor.GetStatValue("Hitpoints"),
    ripe=crop?.GetPart<CavesOfOoo.Core.CropPart>()?.GrowthStage, young=young?.GetPart<CavesOfOoo.Core.CropPart>()?.GrowthStage,
    wraps=pack.Objects.Concat(pack.EquippedItems.Values).Where(e=>e.BlueprintName=="GripfrondWrap"||e.BlueprintName=="GripfrondSeed")
      .Distinct().Select(e=>new {id=e.ID,bp=e.BlueprintName,worn=pack.EquippedItems.Values.Contains(e),
                                  count=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1}).ToArray(),
    wall=wall==null?null:new{id=wall.ID,bp=wall.BlueprintName,x=wallAt?.X,y=wallAt?.Y},
    brace=brace==null?null:new{brace.Duration,brace.Armed,brace.OriginX,brace.OriginY,handhold=brace.Handhold?.ID,
                                    equipment=brace.Equipment?.ID,current=brace.IsCurrent(actor,zone)}};
