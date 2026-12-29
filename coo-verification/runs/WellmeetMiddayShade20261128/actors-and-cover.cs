var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var creatures = zone.GetReadOnlyEntities().Where(e => e.GetPart<CavesOfOoo.Core.BrainPart>() != null).Select(e =>
{
    var cell = zone.GetEntityCell(e);
    var brain = e.GetPart<CavesOfOoo.Core.BrainPart>();
    var effects = e.GetPart<CavesOfOoo.Core.StatusEffectsPart>()?.GetAllEffects().Select(x => x.GetType().Name).ToArray();
    var inCover = cell != null && (cell.IsInterior || CavesOfOoo.Core.ShadePart.Covers(zone, cell));
    return new { id = e.ID, bp = e.BlueprintName, name = e.GetDisplayName(), x = cell?.X, y = cell?.Y,
        cover = inCover, visible = cell?.IsVisible, hp = e.GetStatValue("Hitpoints"), effects,
        hat = CavesOfOoo.Core.BeatingGlareSystem.HasHeadCover(e), staying = brain.Staying,
        homeX = brain.StartingCellX, homeY = brain.StartingCellY, brain.LastThought,
        goals = brain.GetGoalsSnapshot().Select(g => g.GetDescription()).ToArray() };
}).ToArray();
var wells = zone.GetReadOnlyEntities().Where(e => e.GetPart<CavesOfOoo.Core.WellPart>() != null).Select(e =>
{
    var well = e.GetPart<CavesOfOoo.Core.WellPart>(); var cell = zone.GetEntityCell(e);
    return new { id = e.ID, bp = e.BlueprintName, x = cell?.X, y = cell?.Y, well.Stock, well.IsUsable };
}).ToArray();
var paramsField = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var playerPos = zone.GetEntityCell(input.PlayerEntity);
var local = zone.GetReadOnlyEntities().Where(e => e.HasPart<CavesOfOoo.Core.ShadePart>()).Select(e =>
{
    var cell = zone.GetEntityCell(e);
    return new { id = e.ID, bp = e.BlueprintName, x = cell?.X, y = cell?.Y, standing = e.GetPart<CavesOfOoo.Core.ShadePart>().Shading };
}).ToArray();
return new { zone = zone.ZoneID, tick = input.TurnManager.TickCount,
    band = CavesOfOoo.Core.WorldClock.GetBand(input.TurnManager.TickCount).ToString(),
    player = new { x = playerPos.X, y = playerPos.Y, hp = input.PlayerEntity.GetStatValue("Hitpoints") },
    creatures, wells, shade = local };
