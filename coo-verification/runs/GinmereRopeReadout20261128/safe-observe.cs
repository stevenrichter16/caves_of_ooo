var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input?.PlayerEntity;
var zone=input?.CurrentZone;
var at=actor==null?null:zone?.GetEntityCell(actor);
return new { hp=actor?.GetStatValue("Hitpoints"), x=at?.X,y=at?.Y, tick=input?.TurnManager?.TickCount, zone=zone?.ZoneID,
    log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(20).Select(e=>e.Text).ToArray(),
    creatures=zone?.GetReadOnlyEntitiesWithPart<CavesOfOoo.Core.BrainPart>().Select(e=>new{e.ID,e.BlueprintName,at=zone.GetEntityCell(e)?.X,ay=zone.GetEntityCell(e)?.Y}).ToArray() };
