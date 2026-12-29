const string owner = "Codex.DryHemProduce20261129.";
const string townId = "Overworld.3.6.0";
const string counterId = "morrowfast-west-bank-produce";
const string doorComponent = "guesthouse-door";
const string ownerPrefix = "morrowfast-owner:";

var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || string.IsNullOrEmpty(root) || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Expected the isolated Dry Hem produce play run.");

var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input?.CurrentZone;
var player = input?.PlayerEntity;
var at = player == null ? null : zone?.GetEntityCell(player);
if (zone?.ZoneID != townId || player == null || at == null || !at.Objects.Contains(player))
    throw new InvalidOperationException("Expected the player in Morrowfast.");

var entities = zone.GetReadOnlyEntities();
Func<string, CavesOfOoo.Core.Entity> find = id => entities.SingleOrDefault(e => e.ID == id);
var counter = find(counterId);
var order = counter?.GetPart<CavesOfOoo.Core.WestBankProduceOrderPart>();
var stove = find(ownerPrefix + "guest-warming-stove");
var door = find(ownerPrefix + doorComponent);
var farra = find(ownerPrefix + "farra-sprig");
var table = find(ownerPrefix + "guest-supper-table");
var stool = find(ownerPrefix + "guest-stool-south");
var farraAt = farra == null ? null : zone.GetEntityCell(farra);
var tableAt = table == null ? null : zone.GetEntityCell(table);
var stoolAt = stool == null ? null : zone.GetEntityCell(stool);
var stoveAt = stove == null ? null : zone.GetEntityCell(stove);
var parcel = find(CavesOfOoo.Core.MorrowfastExpedition.ParcelId);
var story = CavesOfOoo.Storylets.StoryletPart.Current;
var pack = player.GetPart<CavesOfOoo.Core.InventoryPart>();
var counterPack = counter?.GetPart<CavesOfOoo.Core.InventoryPart>();
var stovePack = stove?.GetPart<CavesOfOoo.Core.InventoryPart>();
var meal = player.GetEffect<CavesOfOoo.Core.PreparedMealEffect>();
var hearth = stove?.GetPart<CavesOfOoo.Core.CampfirePart>();
var raw = order?.ReceivedCrop;
var dish = order?.KitchenDish;
var nell = order?.FieldCourier;
var mira = order?.Courier;
var worker = order?.KitchenRunner ?? nell ?? mira;
var spatialZone = typeof(CavesOfOoo.Core.Entity).GetField("SpatialZone",
    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
Func<CavesOfOoo.Core.Entity, CavesOfOoo.Core.Zone> zoneOf = e => e == null ? null
    : spatialZone?.GetValue(e) as CavesOfOoo.Core.Zone;
var workerAt = zoneOf(worker)?.GetEntityCell(worker);

Func<CavesOfOoo.Core.Entity, int> count = e => e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1;
Func<CavesOfOoo.Core.Entity, object> item = e => e == null ? null : new {
    id = e.ID, blueprint = e.BlueprintName, count = count(e),
    owner = e.GetPart<CavesOfOoo.Core.PhysicsPart>()?.InInventory?.ID,
    equipped = e.GetPart<CavesOfOoo.Core.PhysicsPart>()?.Equipped?.ID, zone = zoneOf(e)?.ZoneID };
Func<CavesOfOoo.Core.Entity, object> actor = e => {
    if (e == null) return null;
    var cell = zoneOf(e)?.GetEntityCell(e);
    return new {
        id = e.ID, x = cell?.X, y = cell?.Y, zone = cell?.ParentZone?.ZoneID,
        hp = e.GetStatValue("Hitpoints"), registered = input.TurnManager.IsRegistered(e),
        pack = e.GetPart<CavesOfOoo.Core.InventoryPart>()?.Objects.Select(item).ToArray()
    };
};
var playerProduce = pack.Objects.Where(e => e.BlueprintName == "Hearthbulb"
    || e.BlueprintName == "RoastedHearthbulb" || e.BlueprintName == "HearthbulbSeed").ToArray();

return new {
    tick = input.TurnManager.TickCount, x = at.X, y = at.Y, zone = zone.ZoneID, player = player.ID,
    room = CavesOfOoo.Core.MorrowfastSceneRuntime.GetRoomAt(zone, at.X, at.Y),
    hp = player.GetStatValue("Hitpoints"), purse = CavesOfOoo.Core.TradeSystem.GetDrams(player),
    ColdResistance = player.GetStatValue("ColdResistance"),
    meal = meal == null ? null : new { stat = meal.StatName, bonus = meal.Bonus, applied = meal.AppliedBonus, duration = meal.Duration },
    counter = counter?.ID, Budget = order?.Budget, PaidSeller = order?.PaidSeller?.ID,
    received = item(raw), rawAtCounter = raw != null && counterPack?.Objects.Contains(raw) == true,
    counterStock = counterPack?.Objects.Select(item).ToArray(),
    KitchenRunner = order?.KitchenRunner?.ID, KitchenAttempt = order?.KitchenAttempt,
    KitchenReturning = order?.KitchenReturning, KitchenNote = order?.KitchenNote, Note = order?.Note,
    KitchenDish = item(dish),
    courier = worker?.ID, cx = workerAt?.X, cy = workerAt?.Y, courierZone = workerAt?.ParentZone?.ZoneID,
    nell = actor(nell), mira = actor(mira),
    door = door?.ID, DoorOpen = CavesOfOoo.Core.MorrowfastSceneRuntime.IsDoorOpen(zone, doorComponent),
    doorPartOpen = door?.GetPart<CavesOfOoo.Core.MorrowfastDoorPart>()?.IsOpen,
    stove = stove?.ID, stoveX = stoveAt?.X, stoveY = stoveAt?.Y,
    stoveHasServingPart = stove?.GetPart<CavesOfOoo.Core.DryHemServingPart>() != null,
    stoveFinite = hearth?.FiniteCooking, stoveVisible = stoveAt?.IsVisible, stoveCapacity = stovePack?.MaxWeight,
    stoveStock = stovePack?.Objects.Select(item).ToArray(),
    playerPack = playerProduce.Select(item).ToArray(),
    playerRawCount = playerProduce.Where(e => e.BlueprintName == "Hearthbulb").Sum(count),
    playerCookedCount = playerProduce.Where(e => e.BlueprintName == "RoastedHearthbulb").Sum(count),
    playerSeedCount = playerProduce.Where(e => e.BlueprintName == "HearthbulbSeed").Sum(count),
    farraMarkers = new {
        farra = farra?.ID, x = farraAt?.X, y = farraAt?.Y,
        dryGoodsActive = story?.IsQuestActive(CavesOfOoo.Core.MorrowfastExpedition.QuestId),
        dryGoodsComplete = story?.IsQuestCompleted(CavesOfOoo.Core.MorrowfastExpedition.QuestId),
        dryGoodsRewarded = player.GetIntProperty("MorrowfastDryGoodsRewarded"),
        returnedCloth = item(parcel), clothReturned = parcel?.GetIntProperty("MorrowfastDryGoodsReturned"),
        supperActive = story?.IsQuestActive(CavesOfOoo.Core.MorrowfastQuests.SupperQuestId),
        supperComplete = story?.IsQuestCompleted(CavesOfOoo.Core.MorrowfastQuests.SupperQuestId),
        supperMoved = player.GetIntProperty(CavesOfOoo.Core.MorrowfastQuests.SupperMoved),
        table = table?.ID, tableX = tableAt?.X, tableY = tableAt?.Y,
        supperSupplied = table?.GetIntProperty("MorrowfastSupperSupplied"),
        stool = stool?.ID, stoolX = stoolAt?.X, stoolY = stoolAt?.Y
    }
};
