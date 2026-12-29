const string owner = "Codex.InventoryEssentials20261129.";
const string originalPerch = "f9aafc2806f34b5c81d1f11c52160e38";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No owned Perch run");

var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input?.CurrentZone;
var actor = input?.PlayerEntity;
if (zone == null || actor == null)
    return new { ready = false, root };

var position = zone.GetEntityCell(actor);
var inventory = actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var readyFires = CavesOfOoo.Core.CookingService.StationsBeside(actor, zone);
var fires = zone.GetReadOnlyEntitiesWithPart<CavesOfOoo.Core.CampfirePart>().Select(entity =>
{
    var cell = zone.GetEntityCell(entity);
    var campfire = entity.GetPart<CavesOfOoo.Core.CampfirePart>();
    var heat = entity.GetPart<CavesOfOoo.Core.ThermalPart>();
    var fuel = entity.GetPart<CavesOfOoo.Core.FuelPart>();
    var distance = CavesOfOoo.Core.SpatialQuery.Distance(zone, actor, entity);
    return new
    {
        entity.ID,
        entity.BlueprintName,
        name = entity.GetDisplayName(),
        x = cell?.X,
        y = cell?.Y,
        visible = cell?.IsVisible,
        distance,
        nearby = distance <= 1,
        ready = readyFires.Contains(entity),
        campfire.FiniteCooking,
        temperature = heat?.Temperature,
        flameTemperature = heat?.FlameTemperature,
        aflame = heat?.IsAflame,
        fuel = fuel?.FuelMass,
        maxFuel = fuel?.MaxFuel,
        burnRate = fuel?.BurnRate
    };
}).OrderBy(fire => fire.distance).ThenBy(fire => fire.ID).ToArray();

var fish = inventory?.Objects
    .Where(item => item.ID == originalPerch || item.BlueprintName == "LakePerch" || item.BlueprintName == "RoastedLakePerch")
    .Select(item =>
{
    var food = item.GetPart<CavesOfOoo.Core.FoodPart>();
    return new
    {
        item.ID,
        item.BlueprintName,
        name = item.GetDisplayName(),
        isOriginal = item.ID == originalPerch,
        count = item.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1,
        cooksInto = item.GetPart<CavesOfOoo.Core.CookablePart>()?.Into,
        heals = food?.Healing,
        stat = food?.MealStat,
        bonus = food?.MealBonus,
        duration = food?.MealDuration
    };
}).ToArray();

return new
{
    ready = true,
    root,
    zone = zone.ZoneID,
    seed = (input.ZoneManager as CavesOfOoo.Core.OverworldZoneManager)?.WorldSeed,
    player = actor.ID,
    x = position?.X,
    y = position?.Y,
    hp = actor.GetStatValue("Hitpoints"),
    tick = input.TurnManager.TickCount,
    clock = CavesOfOoo.Core.WorldClock.CurrentTick,
    originalPerch,
    fish,
    fires,
    log = CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(16).Select(entry => entry.Text).ToArray()
};
