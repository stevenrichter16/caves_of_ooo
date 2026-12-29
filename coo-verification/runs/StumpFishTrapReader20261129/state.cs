const string owner="Codex.StumpFishTrapReader20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(root==null||root!=SessionState.GetString(owner+"root",""))throw new InvalidOperationException("Private run only");
var ui=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=ui.PlayerEntity;
var zone=ui.CurrentZone;
var here=zone.GetEntityCell(actor);
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var trap=pack.Objects.Concat(zone.GetReadOnlyEntities()).Single(e=>e.ID=="71547");
var part=trap.GetPart<CavesOfOoo.Core.FishTrapPart>();
var stock=zone.GetCell(36,5).Objects.Single(e=>e.ID=="58374").GetPart<CavesOfOoo.Core.FishStockPart>();
var at=zone.GetEntityCell(trap);
var tick=ui.TurnManager.TickCount;
return new {
    zone=zone.ZoneID, position=new[]{here.X,here.Y}, tick, hp=actor.GetStatValue("Hitpoints"),
    pack=pack.Objects.Select(e=>new{e.ID,e.BlueprintName,units=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1}).ToArray(),
    trap=new {trap.ID, position=at==null?null:new[]{at.X,at.Y}, carried=pack.Contains(trap),
        part.Held, part.Progress, part.LastTick, projected=part.HeldNow(zone,tick),
        setTick=trap.GetPart<CavesOfOoo.Core.PackableFixturePart>().SetTick},
    stock=stock==null?null:new {stock.Available,stock.Capacity,stock.LastTick}
};
