const string owner = "Codex.WestBankCourier20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Expected the isolated courier run.");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var player = input.PlayerEntity;
if (zone.ZoneID != "Overworld.3.6.0") throw new InvalidOperationException("Expected Morrowfast.");
var counter = zone.GetReadOnlyEntities().Single(e => e.ID == "morrowfast-west-bank-produce");
var order = counter.GetPart<CavesOfOoo.Core.WestBankProduceOrderPart>();
var courier = order.Courier;
var at = zone.GetEntityCell(player);
var workerAt = zone.GetEntityCell(courier);
Func<CavesOfOoo.Core.Entity, object> item = e => e == null ? null : new {
    id = e.ID, blueprint = e.BlueprintName, count = e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1,
    owner = e.GetPart<CavesOfOoo.Core.PhysicsPart>()?.InInventory?.ID };
var registration = input.TurnManager.IsRegistered(courier);
return new { tick = input.TurnManager.TickCount, x=at.X, y=at.Y, player = player.ID, hp = player.GetStatValue("Hitpoints"),
    cx=workerAt?.X, cy=workerAt?.Y, courier = courier?.ID, registration,
    couriers = zone.GetReadOnlyEntities().Count(e => e.ID == "morrowfast-owner:west-bank-courier"),
    order.Note, order.Budget, order.CourierAttempt, pending=item(order.PendingCrop), pendingSeller=order.PendingSeller?.ID,
    received=item(order.ReceivedCrop), paidSeller=order.PaidSeller?.ID, purse=CavesOfOoo.Core.TradeSystem.GetDrams(player),
    playerPack=player.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Where(e=>e.BlueprintName.StartsWith("Hearthbulb")).Select(item).ToArray(),
    stock=counter.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Select(item).ToArray(),
    carrierPack=courier?.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Select(item).ToArray() };
