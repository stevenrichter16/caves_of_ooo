var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone; var tile=zone.GetEntityCell(input.PlayerEntity);
var world=tile.Objects.Select(e=>e.GetPart<CavesOfOoo.Core.WorldMapCellPart>()).FirstOrDefault(p=>p!=null);
return new { zone=zone.ZoneID,x=tile.X,y=tile.Y,worldX=world?.WorldX,worldY=world?.WorldY,hp=input.PlayerEntity.GetStatValue("Hitpoints"),tick=input.TurnManager.TickCount };
