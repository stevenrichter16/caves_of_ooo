const string owner = "Codex.WestBankFieldRun20261129.";
const string fieldId = "Overworld.2.6.0";
const string townId = "Overworld.3.6.0";
const string counterId = "morrowfast-west-bank-produce";
const string runnerId = "morrowfast-owner:allotment-courier";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Expected the isolated west-bank field run.");

var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var player = input.PlayerEntity;
if (zone == null || player == null || (zone.ZoneID != fieldId && zone.ZoneID != townId))
    throw new InvalidOperationException("Expected the player in the allotment or Morrowfast.");
var at = zone.GetEntityCell(player);
if (at == null) throw new InvalidOperationException("Player has no physical cell.");

CavesOfOoo.Core.Zone town;
CavesOfOoo.Core.Zone field;
input.ZoneManager.CachedZones.TryGetValue(townId, out town);
input.ZoneManager.CachedZones.TryGetValue(fieldId, out field);
var counter = town == null ? null : town.GetReadOnlyEntities().SingleOrDefault(e => e.ID == counterId);
var order = counter?.GetPart<CavesOfOoo.Core.WestBankProduceOrderPart>();
var courier = order?.FieldCourier;
var courierZone = courier == null ? null : town?.GetEntityCell(courier) != null ? town : field?.GetEntityCell(courier) != null ? field : null;
var workerAt = courier == null || courierZone == null ? null : courierZone.GetEntityCell(courier);
var role = courier?.GetPart<CavesOfOoo.Core.WestBankProduceCourierPart>();
Func<CavesOfOoo.Core.Entity, object> item = e => e == null ? null : new {
    id = e.ID, blueprint = e.BlueprintName, count = e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1,
    owner = e.GetPart<CavesOfOoo.Core.PhysicsPart>()?.InInventory?.ID };

return new {
    tick = input.TurnManager.TickCount, x = at.X, y = at.Y, zone = zone.ZoneID, player = player.ID,
    hp = player.GetStatValue("Hitpoints"), purse = CavesOfOoo.Core.TradeSystem.GetDrams(player),
    cx = workerAt?.X, cy = workerAt?.Y, courier = courier?.ID, courierZone = courierZone?.ZoneID,
    ReadyToCross = role?.ReadyToCross == true, registration = courier != null && input.TurnManager.IsRegistered(courier),
    fieldCouriers = field == null ? 0 : field.GetReadOnlyEntities().Count(e => e.ID == runnerId),
    townCouriers = town == null ? 0 : town.GetReadOnlyEntities().Count(e => e.ID == runnerId),
    counter = counter?.ID, Note = order?.Note, Budget = order?.Budget, CourierAttempt = order?.CourierAttempt,
    pending = item(order?.PendingCrop), pendingSeller = order?.PendingSeller?.ID, pendingCarrier = order?.PendingCarrier?.ID,
    received = item(order?.ReceivedCrop), paidSeller = order?.PaidSeller?.ID,
    playerPack = player.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Where(e => e.BlueprintName.StartsWith("Hearthbulb")).Select(item).ToArray(),
    stock = counter?.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Select(item).ToArray(),
    carrierPack = courier?.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Select(item).ToArray()
};
