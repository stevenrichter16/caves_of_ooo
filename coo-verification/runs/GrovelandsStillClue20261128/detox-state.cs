const string owner = "Codex.GrovelandsStillClue20261128.";
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", "") || input?.PlayerEntity == null)
    throw new InvalidOperationException("No owned Grovelands player");
var player = input.PlayerEntity;
var zone = input.CurrentZone;
var position = zone.GetEntityCell(player);
var inventory = player.GetPart<CavesOfOoo.Core.InventoryPart>();
var tracked = new[] { "GroveRed", "CleansedGrovePulp", "BrewedTonic" };
return new { zone = zone.ZoneID, x = position.X, y = position.Y, tick = input.TurnManager.TickCount,
    hp = player.GetStatValue("Hitpoints"),
    nearStill = CavesOfOoo.Core.AlchemyStillPart.IsNearStill(player, zone),
    focus = zone.GetReadOnlyEntities().Where(e => e.ID == "51714" || e.ID == "7412")
        .Select(e => new { e.ID, e.BlueprintName, x = zone.GetEntityCell(e).X, y = zone.GetEntityCell(e).Y,
            visible = zone.GetEntityCell(e).IsVisible,
            spent = e.GetPart<CavesOfOoo.Core.HarvestablePart>()?.Harvested }).ToArray(),
    items = inventory.Objects.Where(e => tracked.Contains(e.BlueprintName))
        .Select(e => new { id = e.ID, bp = e.BlueprintName, name = e.GetDisplayName(),
            count = e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1,
            reagent = e.GetPart<CavesOfOoo.Core.ReagentPart>()?.PropertiesRaw,
            healing = e.GetPart<CavesOfOoo.Core.TonicPart>()?.Healing }).ToArray(),
    log = CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(20).Select(entry => entry.Text).ToArray() };
