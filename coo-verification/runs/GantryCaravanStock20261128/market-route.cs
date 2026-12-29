var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var z=input.CurrentZone;
var actor=input.PlayerEntity;
var occupant=z.GetReadOnlyEntities().Single(e=>e.ID=="15262" && e.BlueprintName=="Merchant");
var a=z.GetEntityCell(actor); var b=z.GetEntityCell(occupant);
var route=CavesOfOoo.Core.FindPath.ToContact(z,actor,occupant,avoidHazards:true);
return new { id=occupant.ID, route.Usable, x=a.X,y=a.Y, merchantX=b.X, merchantY=b.Y, tick=input.TurnManager.TickCount,
    distance=CavesOfOoo.Core.SpatialQuery.Distance(z,actor,occupant), steps=route.Steps.Select(s=>new []{s.Item1,s.Item2}).ToArray() };
