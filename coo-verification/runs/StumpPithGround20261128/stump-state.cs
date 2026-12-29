var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var player=input.PlayerEntity;
var zone=input.CurrentZone;
var at=zone.GetEntityCell(player);
var pack=player.GetPart<CavesOfOoo.Core.InventoryPart>();
var cells=Enumerable.Range(0,9).Select(index=>zone.GetCell(at.X+index%3-1,at.Y+index/3-1)).Where(cell=>cell!=null);
return new {
    zone=zone.ZoneID, x=at.X,y=at.Y,tick=input.TurnManager.TickCount, hp=player.GetStatValue("Hitpoints"),
    drams=CavesOfOoo.Core.TradeSystem.GetDrams(player),
    items=pack.Objects.Where(e=>e.BlueprintName.Contains("Prismreed")||e.BlueprintName.Contains("LampOil")).Select(e=>new {id=e.ID,bp=e.BlueprintName,n=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1}).ToArray(),
    crop=zone.GetReadOnlyEntities().Where(e=>e.ID=="65121"||e.ID=="65122").Select(e=>new {id=e.ID, x=zone.GetEntityCell(e)?.X,y=zone.GetEntityCell(e)?.Y,stage=e.GetPart<CavesOfOoo.Core.CropPart>()?.GrowthStage}).ToArray(),
    nearby=cells.Select(c=>new {x=c.X,y=c.Y, coatings=zone.TileState.Get(c.X,c.Y)?.Coatings.Select(l=>new {l.Id,l.Turns}).ToArray(),
        objects=c.Objects.Where(e=>e.HasPart<CavesOfOoo.Core.LiquidPoolPart>()||e.HasTag("Creature")).Select(e=>new {id=e.ID,bp=e.BlueprintName, volume=e.GetPart<CavesOfOoo.Core.LiquidPoolPart>()?.Volume}).ToArray()}).ToArray()
};
