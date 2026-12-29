const string owner = "Codex.PorterGritStop20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No owned Porter grit run");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var actor = input.PlayerEntity;
if (zone.ZoneID != "Overworld.11.10.0") throw new InvalidOperationException("Wrong Gleaners zone");
var marker = zone.GetReadOnlyEntities().Single(e => e.ID == "2696" && e.BlueprintName == "GleanersLoadingMarker");
var order = marker.GetPart<CavesOfOoo.Core.LocalPorterLedgerPart>();
if (order.Worker.ID != "2697" || order.Box.ID != "2694" || order.Shelf.ID != "2695")
    throw new InvalidOperationException("Not the earned freight");
var x = SessionState.GetInt(owner + "stepX", -1);
var y = SessionState.GetInt(owner + "stepY", -1);
if (x != 27 || y != 20) throw new InvalidOperationException("Wrong staged crossing");
var at = zone.GetEntityCell(actor);
var post = zone.GetEntityCell(marker);
var worker = zone.GetEntityCell(order.Worker);
var state = zone.TileState.Get(x, y);
var holder = order.Box.GetPart<CavesOfOoo.Core.PhysicsPart>().InInventory;
var stock = marker.GetPart<CavesOfOoo.Core.InventoryPart>();
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
return new {
    tick = input.TurnManager.TickCount, zone = zone.ZoneID, mode = input.GetType().GetField("_inputState", flags).GetValue(input).ToString(),
    player = actor.ID, px = at.X, py = at.Y, playerHp = actor.GetStatValue("Hitpoints"),
    marker = marker.ID, mx = post.X, my = post.Y, worker = order.Worker.ID, wx = worker.X, wy = worker.Y,
    workerHp = order.Worker.GetStatValue("Hitpoints"), order = order.OrderID, phase = order.Phase.ToString(), note = order.Note,
    fare = order.Fare, escrow = CavesOfOoo.Core.TradeSystem.GetDrams(marker), workerDram = CavesOfOoo.Core.TradeSystem.GetDrams(order.Worker),
    playerDram = CavesOfOoo.Core.TradeSystem.GetDrams(actor), box = order.Box.ID, holder = holder?.ID,
    cargo = order.Box.GetPart<CavesOfOoo.Core.ContainerPart>().Contents.Select(e => new { id = e.ID, blueprint = e.BlueprintName, count = e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1 }).ToArray(),
    shelf = order.Shelf.ID, shelfItems = order.Shelf.GetPart<CavesOfOoo.Core.ContainerPart>().Contents.Select(e => e.ID).ToArray(),
    supply = stock?.Objects.Select(e => new { id = e.ID, blueprint = e.BlueprintName, count = e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1,
        holder = e.GetPart<CavesOfOoo.Core.PhysicsPart>().InInventory?.ID }).ToArray(),
    supplyOwner = order.GritSupplyOwner?.ID, supplyOrder = order.GritSupplyOrder,
    packGrit = actor.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Where(e => e.BlueprintName == "CoarseGrit")
        .Select(e => new { id = e.ID, count = e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1 }).ToArray(),
    x, y, grit = state?.Residues?.SingleOrDefault(l => l.Id == "grit")?.Turns ?? 0,
    oil = state?.Coatings?.SingleOrDefault(l => l.Id == "oil")?.Turns ?? 0,
    log = CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(18).Select(e => e.Text).ToArray()
};
