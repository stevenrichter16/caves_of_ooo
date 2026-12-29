var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var documents = zone.GetReadOnlyEntities().Where(e => e.HasPart<CavesOfOoo.Core.ReadableDocumentPart>() || e.BlueprintName=="GantryWayboard")
    .Select(e => new { id=e.ID, bp=e.BlueprintName, x=zone.GetEntityCell(e).X, y=zone.GetEntityCell(e).Y, document=e.GetPart<CavesOfOoo.Core.ReadableDocumentPart>()?.DocumentId }).ToArray();
return new { zone=zone.ZoneID, tick=input.TurnManager.TickCount, documents };
