var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor = input.PlayerEntity;
var zone = input.CurrentZone;
var at = zone.GetEntityCell(actor);
var inventory = actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var flags = BindingFlags.Instance | BindingFlags.NonPublic;
Func<CavesOfOoo.Core.Entity, object> item = e => new
{
    e.ID, e.BlueprintName, name = e.GetDisplayName(),
    count = e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1,
    parent = e.GetPart<CavesOfOoo.Core.PhysicsPart>()?.InInventory?.ID,
    equipped = e.GetPart<CavesOfOoo.Core.PhysicsPart>()?.Equipped?.ID,
    fuel = e.GetPart<CavesOfOoo.Core.FuelPart>()?.FuelMass,
    light = e.GetPart<CavesOfOoo.Core.LightSourcePart>()?.Enabled
};
return new
{
    zone = zone.ZoneID, x = at.X, y = at.Y, tick = input.TurnManager.TickCount,
    actor = actor.ID, hp = actor.GetStatValue("Hitpoints"), drams = CavesOfOoo.Core.TradeSystem.GetDrams(actor),
    mode = input.GetType().GetField("_inputState", flags).GetValue(input).ToString(),
    pack = inventory.Objects.Select(item).ToArray(),
    equipped = inventory.EquippedItems.Values.Where(e => e != null).Distinct().Select(item).ToArray(),
    carts = zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "OverturnedCart").Select(e =>
    {
        var cell = zone.GetEntityCell(e);
        var burn = e.GetPart<CavesOfOoo.Core.StatusEffectsPart>()?.GetAllEffects().OfType<CavesOfOoo.Core.BurningEffect>().FirstOrDefault();
        return new
        {
            e.ID, x = cell.X, y = cell.Y, visible = cell.IsVisible,
            heat = e.GetPart<CavesOfOoo.Core.ThermalPart>()?.Temperature,
            health = e.GetPart<CavesOfOoo.Core.DestructiblePart>()?.HP,
            flameTurns = burn?.Duration, intensity = burn?.Intensity,
            fuel = e.GetPart<CavesOfOoo.Core.FuelPart>()?.FuelMass
        };
    }).ToArray(),
    log = CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(36).Select(e => e.Text).ToArray()
};