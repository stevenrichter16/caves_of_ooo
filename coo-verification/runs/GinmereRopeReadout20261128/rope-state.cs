var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var actor = input.PlayerEntity;
var at = zone.GetEntityCell(actor);
var held = actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var manager = (CavesOfOoo.Core.OverworldZoneManager)input.ZoneManager;
return new {
    zone=zone.ZoneID, x=at?.X,y=at?.Y,tick=input.TurnManager.TickCount,hp=actor.GetStatValue("Hitpoints"),
    drams=CavesOfOoo.Core.TradeSystem.GetDrams(actor), cached=manager.CachedZones.Keys.ToArray(),
    cord=held.Objects.Where(e=>e.BlueprintName=="KnotflaxCord").Select(e=>new{e.ID,count=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1}).ToArray(),
    stairs=zone.GetReadOnlyEntitiesWithPart<CavesOfOoo.Core.StairsDownPart>().Concat(zone.GetReadOnlyEntitiesWithPart<CavesOfOoo.Core.StairsUpPart>()).Distinct().Select(e=>new { e.ID,e.BlueprintName,x=zone.GetEntityCell(e)?.X,y=zone.GetEntityCell(e)?.Y }).ToArray(),
    anchors=zone.GetReadOnlyEntitiesWithPart<CavesOfOoo.Core.RopeShortcutPart>().Select(e=>{
        var rope=e.GetPart<CavesOfOoo.Core.RopeShortcutPart>();
        return new {e.ID,rope.Installed,rope.Down,rope.X,rope.Y,rope.OtherZoneID,
           visible=zone.GetCell(rope.X,rope.Y).IsVisible,flavor=e.GetPart<CavesOfOoo.Core.ExaminablePart>()?.Text};}).ToArray(),
    log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(10).Select(e=>e.Text).ToArray()
};
