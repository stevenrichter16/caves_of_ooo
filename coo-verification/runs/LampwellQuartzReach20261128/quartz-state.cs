var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var z=input.CurrentZone; var actor=input.PlayerEntity;var at=z.GetEntityCell(actor);
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var light=new CavesOfOoo.Core.LightMap(); light.Compute(z);
var source=z.GetReadOnlyEntities().FirstOrDefault(e=>e.ID=="68557");
var placed=z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="CrackedGlowQuartz").Select(e=>new{
    id=e.ID,x=z.GetEntityCell(e)?.X,y=z.GetEntityCell(e)?.Y,life=e.GetPart<CavesOfOoo.Core.LifespanPart>()?.TurnsRemaining,
    enabled=e.GetPart<CavesOfOoo.Core.LightSourcePart>()?.Enabled}).ToArray();
var samples=Enumerable.Range(Math.Max(0,at.X-7),Math.Min(CavesOfOoo.Core.Zone.Width-1,at.X+7)-Math.Max(0,at.X-7)+1)
    .SelectMany(x=>Enumerable.Range(Math.Max(0,at.Y-7),Math.Min(CavesOfOoo.Core.Zone.Height-1,at.Y+7)-Math.Max(0,at.Y-7)+1)
    .Select(y=>new {x,y,brightness=light.GetBrightness(x,y),visible=z.GetCell(x,y).IsVisible,solid=z.GetCell(x,y).BlocksMovement()})).ToArray();
return new {zone=z.ZoneID,x=at.X,y=at.Y,hp=actor.GetStatValue("Hitpoints"),tick=input.TurnManager.TickCount,
    ambient=light.AmbientLevel,source=source==null?null:new{id=source.ID,bp=source.BlueprintName,x=z.GetEntityCell(source)?.X,y=z.GetEntityCell(source)?.Y},
    quartz=pack.Objects.Where(e=>e.BlueprintName=="GlowQuartz").Select(e=>new{id=e.ID,n=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1}).ToArray(),
    worn=pack.EquippedItems.Values.Distinct().Select(e=>new{id=e.ID,bp=e.BlueprintName,light=e.GetPart<CavesOfOoo.Core.LightSourcePart>()?.Enabled}).ToArray(),
    placed,samples};
