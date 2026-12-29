const string owner = "Codex.WestBankSavedWalk20261129.";
const string fieldId = "Overworld.2.6.0";
const string townId = "Overworld.3.6.0";
const string counterId = "morrowfast-west-bank-produce";
const string runnerId = "morrowfast-owner:allotment-courier";
const string miraId = "morrowfast-owner:west-bank-courier";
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
var mira = town == null ? null : town.GetReadOnlyEntities().SingleOrDefault(e => e.ID == miraId);
var miraAt = mira == null ? null : town.GetEntityCell(mira);
Func<CavesOfOoo.Core.Entity, object> item = e => e == null ? null : new {
    id = e.ID, blueprint = e.BlueprintName, count = e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1,
    owner = e.GetPart<CavesOfOoo.Core.PhysicsPart>()?.InInventory?.ID };

var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
Func<object, string, object> read = (instance, name) => instance == null ? null
    : instance.GetType().GetField(name, flags)?.GetValue(instance)
        ?? instance.GetType().GetProperty(name, flags)?.GetValue(instance, null);
var booked = read(order, "BookedWalk");
var route = read(booked, "Route") ?? booked;
var nextValue = read(order, "Next") ?? read(booked, "Next") ?? read(role, "Next");
int? next = nextValue == null ? (int?)null : Convert.ToInt32(nextValue);
var points = read(route, "Points") as System.Collections.IEnumerable;
var itinerary = (points == null ? Enumerable.Empty<object>() : points.Cast<object>()).Select((point, index) => new {
    index, zone = read(point, "ZoneId") as string, x = read(point, "X"), y = read(point, "Y"),
    kind = Convert.ToString(read(point, "Kind")), required = object.Equals(read(point, "Required"), true)
}).ToArray();
var requiredVisits = itinerary.Where(point => point.required).Select(point => new {
    point.index, point.zone, point.x, point.y, passed = next.HasValue && point.index < next.Value,
    standingHere = courierZone?.ZoneID == point.zone && object.Equals(workerAt?.X, point.x) && object.Equals(workerAt?.Y, point.y)
}).ToArray();

return new {
    tick = input.TurnManager.TickCount, x = at.X, y = at.Y, zone = zone.ZoneID, player = player.ID,
    hp = player.GetStatValue("Hitpoints"), purse = CavesOfOoo.Core.TradeSystem.GetDrams(player),
    cx = workerAt?.X, cy = workerAt?.Y, courier = courier?.ID, courierZone = courierZone?.ZoneID,
    ReadyToCross = role?.ReadyToCross == true, registration = courier != null && input.TurnManager.IsRegistered(courier),
    miraX = miraAt?.X, miraY = miraAt?.Y,
    fieldCouriers = field == null ? 0 : field.GetReadOnlyEntities().Count(e => e.ID == runnerId),
    townCouriers = town == null ? 0 : town.GetReadOnlyEntities().Count(e => e.ID == runnerId),
    counter = counter?.ID, Note = order?.Note, Budget = order?.Budget, CourierAttempt = order?.CourierAttempt,
    pending = item(order?.PendingCrop), pendingSeller = order?.PendingSeller?.ID, pendingCarrier = order?.PendingCarrier?.ID,
    BookedWalk = booked == null ? null : new { Name = read(route, "Name") as string, points = itinerary },
    Next = next, DetourTarget = read(booked, "DetourTarget"), DetourRemaining = read(booked, "DetourRemaining"), requiredVisits,
    received = item(order?.ReceivedCrop), paidSeller = order?.PaidSeller?.ID,
    playerPack = player.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Where(e => e.BlueprintName.StartsWith("Hearthbulb")).Select(item).ToArray(),
    stock = counter?.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Select(item).ToArray(),
    carrierPack = courier?.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Select(item).ToArray()
};
