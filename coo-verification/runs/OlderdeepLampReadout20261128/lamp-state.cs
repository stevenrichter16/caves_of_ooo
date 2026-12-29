var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;
var actor=input.PlayerEntity;
var at=zone.GetEntityCell(actor);
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var lamp=zone.GetReadOnlyEntities().Concat(pack.Objects).Concat(pack.EquippedItems.Values)
    .FirstOrDefault(e=>e?.ID=="26018" && e.BlueprintName=="BeetleJar");
var p=lamp?.GetPart<CavesOfOoo.Core.PhysicsPart>();
var source=lamp?.GetPart<CavesOfOoo.Core.LightSourcePart>();
var recovery=lamp?.GetPart<CavesOfOoo.Core.RecoverableLampPart>();
var lampCell=lamp==null?null:zone.GetEntityCell(lamp);
var light=new CavesOfOoo.Core.LightMap();
light.Compute(zone);
return new {zone=zone.ZoneID,x=at.X,y=at.Y,hp=actor.GetStatValue("Hitpoints"),tick=CavesOfOoo.Core.TurnManager.Active.TickCount,
    holder=p?.InInventory?.ID,wearer=p?.Equipped?.ID,ambient=light.AmbientLevel,seat=light.GetBrightness(20,5),
    west=light.GetBrightness(19,5),actorLight=light.GetBrightness(at.X,at.Y),
    lamp=lamp==null?null:new {id=lamp.ID, x=lampCell?.X,y=lampCell?.Y,recovered=recovery?.Recovered,
       packed=pack.Objects.Contains(lamp),worn=pack.EquippedItems.Values.Contains(lamp),
       source=source!=null,text=lamp.GetPart<CavesOfOoo.Core.ExaminablePart>()?.GetDescriptionText()}};
