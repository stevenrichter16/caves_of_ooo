var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity; var zone=input.CurrentZone; var at=zone.GetEntityCell(actor);
var threats=zone.GetReadOnlyEntities().Where(e=>e!=actor&&e.HasTag("Creature")).Select(e=>{var cell=zone.GetEntityCell(e);return new {e.ID,e.BlueprintName,name=e.GetDisplayName(),x=cell.X,y=cell.Y,cell.IsVisible,hp=e.GetStatValue("Hitpoints")};}).Where(e=>Math.Max(Math.Abs(e.x-at.X),Math.Abs(e.y-at.Y))<=6).ToArray();
return new {x=at.X,y=at.Y,hp=actor.GetStatValue("Hitpoints"),tick=input.TurnManager.TickCount, threats};
