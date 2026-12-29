const string owner = "Codex.LampveinFanPreview20261127.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No isolated Lampvein runtime");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor = input.PlayerEntity;
var zone = input.CurrentZone;
var at = zone.GetEntityCell(actor);
var pack = actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var f = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var gases = zone.GetReadOnlyEntities().Where(e => e.GetPart<CavesOfOoo.Core.GasPoolPart>() != null).Select(e =>
{
    var c = zone.GetEntityCell(e);
    var gas = e.GetPart<CavesOfOoo.Core.GasPoolPart>();
    return new { e.ID, gas.GasId, gas.Density, gas.Level, gas.Stable, creator = gas.Creator?.ID, x = c.X, y = c.Y, visible = c.IsVisible };
}).ToArray();
return new { zone = zone.ZoneID, x = at.X, y = at.Y, tick = input.TurnManager.TickCount, hp = actor.GetStatValue("Hitpoints"),
    player = actor.ID, seed = (input.ZoneManager as CavesOfOoo.Core.OverworldZoneManager)?.WorldSeed,
    mode = input.GetType().GetField("_inputState", f).GetValue(input).ToString(), gas = gases,
    equipped = pack.EquippedItems.Select(s => new { slot = s.Key, s.Value.ID, s.Value.BlueprintName }).ToArray(),
    fans = pack.Objects.Where(e => e.BlueprintName == "LampveinFan").Select(e => e.ID).ToArray(),
    bellows = pack.Objects.Where(e => e.BlueprintName == "HandBellows").Select(e => e.ID).ToArray(),
    fanMessages = CavesOfOoo.Core.MessageLog.GetAllEntries().Select(e => e.Text).Where(t => t.StartsWith("You thin this cloud by")||t.StartsWith("You fan this cloud away")).ToArray(),
    log = CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(18).Select(e => e.Text).ToArray() };
