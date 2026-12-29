const string owner="Codex.PorterGritFooting20261128.";
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;
var actor=input.PlayerEntity;
var x=SessionState.GetInt(owner+"stepX",-1);var y=SessionState.GetInt(owner+"stepY",-1);
var step=zone.GetCell(x,y);
var order=zone.GetReadOnlyEntities().Select(e=>e.GetPart<CavesOfOoo.Core.LocalPorterLedgerPart>()).Single(p=>p?.Worker?.ID=="2697");
var cell=zone.GetEntityCell(order.Worker);
var state=zone.TileState.Get(x,y);
return new {tick=input.TurnManager.TickCount, x,y, worker=order.Worker.ID, ax=cell.X,ay=cell.Y, health=order.Worker.GetStatValue("Hitpoints"),phase=order.Phase.ToString(),
    note=order.Note, order.OrderID, order.Fare, source=order.Box.ID, holder=order.Box.GetPart<CavesOfOoo.Core.PhysicsPart>().InInventory?.ID,
    cargo=order.Box.GetPart<CavesOfOoo.Core.ContainerPart>().Contents.Select(e=>new{e.ID,e.BlueprintName,count=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1}).ToArray(),
    grit=state?.Residues?.SingleOrDefault(l=>l.Id=="grit")?.Turns??0, oil=state?.Coatings?.SingleOrDefault(l=>l.Id=="oil")?.Turns??0,
    count=actor.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Where(e=>e.BlueprintName=="CoarseGrit").Sum(e=>e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1),
    cost=CavesOfOoo.Core.TerrainNavigationWeight.ForStep(zone,x,y,order.Worker), hp=actor.GetStatValue("Hitpoints"),
    log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(8).Select(e=>e.Text).ToArray()};
