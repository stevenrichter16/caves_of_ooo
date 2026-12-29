const string owner = "Codex.WestBankProduceOrder20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No owned west-bank produce run");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var player = input.PlayerEntity;
if (zone.ZoneID != "Overworld.3.6.0" || player.ID != "2699") throw new InvalidOperationException("Wrong town replay");
var post = zone.GetReadOnlyEntities().Single(e => e.ID == "morrowfast-west-bank-produce");
var pc = zone.GetEntityCell(player);
var site = zone.GetEntityCell(post);
var order = post.GetPart<CavesOfOoo.Core.WestBankProduceOrderPart>();
var buyer = CavesOfOoo.Core.MorrowfastSceneRuntime.FindOwner(zone, "western-shopkeeper");
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
return new {
    tick = input.TurnManager.TickCount, zone = zone.ZoneID, player = player.ID, px = pc.X, py = pc.Y,
    hp = player.GetStatValue("Hitpoints"), drams = CavesOfOoo.Core.TradeSystem.GetDrams(player),
    post = post.ID, mx = site.X, my = site.Y, buyer = buyer.ID,
    budget = order.Budget, paidSeller = order.PaidSeller?.ID, received = order.ReceivedCrop?.ID,
    mode = input.GetType().GetField("_inputState", flags).GetValue(input).ToString(),
    crops = player.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Where(e => e.BlueprintName == "Hearthbulb" || e.BlueprintName == "HearthbulbSeed")
        .Select(e => new { id = e.ID, blueprint = e.BlueprintName, count = e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1,
            holder = e.GetPart<CavesOfOoo.Core.PhysicsPart>().InInventory?.ID }).ToArray(),
    stock = post.GetPart<CavesOfOoo.Core.InventoryPart>().Objects
        .Select(e => new { id = e.ID, blueprint = e.BlueprintName, count = e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1,
            holder = e.GetPart<CavesOfOoo.Core.PhysicsPart>().InInventory?.ID, ground = zone.GetEntityCell(e) == null ? null : zone.ZoneID }).ToArray(),
    log = CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(15).Select(e => e.Text).ToArray(),
    receipts = CavesOfOoo.Diagnostics.Diag.Snapshot(CavesOfOoo.Diagnostics.Diag.BufferCapacity)
        .Where(e => e.Kind == "WestBankProduceReceived" && e.TargetId == post.ID)
        .Select(e => new { e.Turn, e.ActorId, e.TargetId, e.PayloadJson }).ToArray()
};
