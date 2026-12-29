var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity; var zone=input.CurrentZone;
var at=zone.GetEntityCell(actor);
var objects=zone.GetReadOnlyEntities()
    .Where(e => e.BlueprintName.Contains("Door") || e.GetPart<CavesOfOoo.Core.BedPart>()!=null || e.ID=="7200" || e.ID=="7198" || e.ID=="7199")
    .Select(e => {var cell=zone.GetEntityCell(e); var bed=e.GetPart<CavesOfOoo.Core.BedPart>();
        return new {e.ID,e.BlueprintName,name=e.GetDisplayName(),x=cell.X,y=cell.Y,cell.IsVisible,cell.IsInterior,
                    owner=bed?.Owner,occupied=bed?.Occupied,blocks=cell.BlocksMovement()};}).ToArray();
return new {zone=zone.ZoneID,x=at.X,y=at.Y,interior=at.IsInterior,tick=input.TurnManager.TickCount,objects};
