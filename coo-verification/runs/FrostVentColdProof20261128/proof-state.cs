var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;
var actor=input.PlayerEntity;
var tile=zone.GetEntityCell(actor);
var held=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var freeze=actor.GetEffect<CavesOfOoo.Core.FrozenEffect>();
var wet=actor.GetEffect<CavesOfOoo.Core.WetEffect>();
return new {
    zone=zone.ZoneID, x=tile.X,y=tile.Y,tick=input.TurnManager.TickCount,
    hp=actor.GetStatValue("Hitpoints"),coldResistance=actor.GetStatValue("ColdResistance"),
    freeze=freeze?.Cold,thaw=freeze?.TurnsToThaw,moisture=wet?.Moisture,
    pack=held.Objects.Select(e=>new {e.ID,e.BlueprintName,count=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount,
        liquid=e.GetPart<CavesOfOoo.Core.LiquidVesselPart>()?.LiquidId,volume=e.GetPart<CavesOfOoo.Core.LiquidVesselPart>()?.Volume}).ToArray(),
    worn=held.EquippedItems.Values.Distinct().Select(e=>new {e.ID,e.BlueprintName,
        coat=e.Parts.OfType<CavesOfOoo.Core.EnhancementSteeped>().Select(c=>new {c.Kind,c.Amount,c.TurnsLeft}).ToArray()}).ToArray(),
    cellCold=zone.TileState.Cold(tile.X,tile.Y),
    layers=zone.TileState.Get(tile.X,tile.Y)?.Coatings.Select(l=>new{l.Id,l.Turns}).ToArray(),
    footing=tile.Objects.Select(e=>new {e.ID,e.BlueprintName,volume=e.GetPart<CavesOfOoo.Core.LiquidPoolPart>()?.Volume}).ToArray(),
    nearVents=Enumerable.Range(58,5).Select(x=>new {x,cold=zone.TileState.Cold(x,13),
        owners=zone.GetCell(x,13).Objects.Select(e=>e.BlueprintName).ToArray()}).ToArray(),
    log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(10).Select(e=>e.Text).ToArray()
};
