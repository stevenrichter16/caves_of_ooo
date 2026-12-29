var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var player = input.PlayerEntity;
var start = zone.GetEntityCell(player);
var near = zone.GetReadOnlyEntities().Where(e => {
    var cell = zone.GetEntityCell(e);
    return cell != null && (e.HasTag("Creature") || e.BlueprintName.IndexOf("Hearthbulb", StringComparison.OrdinalIgnoreCase) >= 0
        || e.GetDisplayName().IndexOf("hearthbulb", StringComparison.OrdinalIgnoreCase) >= 0);
}).Where(e => zone.GetEntityCell(e).X < 35 || zone.ZoneID == "Overworld.2.6.0")
    .Select(e => new {e.ID, e.BlueprintName, name = e.GetDisplayName(), zone.GetEntityCell(e).X, zone.GetEntityCell(e).Y }).ToArray();
var exits = new System.Collections.Generic.List<object>();
if (zone.ZoneID == "Overworld.2.6.0")
{
    for (int y = 1; y < CavesOfOoo.Core.Zone.Height - 1; y++)
    {
        var end = zone.GetCell(CavesOfOoo.Core.Zone.Width - 1, y);
        if (end.BlocksMovement(player)) continue;
        var route = CavesOfOoo.Core.FindPath.Search(zone, start.X, start.Y, end.X, end.Y, actor: player, avoidHazards: true);
        if (!route.Usable) continue;
        exits.Add(new {end.X, end.Y, steps = route.Steps.Select(step => new {dx = step.Item1, dy = step.Item2}).ToArray()});
    }
}
var pack = player.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Where(e => e.BlueprintName.IndexOf("Hearthbulb", StringComparison.OrdinalIgnoreCase) >= 0).Select(e => new { e.ID, e.BlueprintName, count=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1 }).ToArray();
return new { pack, zone = zone.ZoneID, tick = input.TurnManager.TickCount, player = player.ID, start.X, start.Y, hp = player.GetStatValue("Hitpoints"), near, exits };
