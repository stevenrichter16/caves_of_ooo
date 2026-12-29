const string owner = "Codex.EquipmentPlacement20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new System.InvalidOperationException("Expected the owned private Continue.");

var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;

var renderer = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.ZoneRenderer>();
var targets = new[] { input.PlayerEntity,
    zone.GetReadOnlyEntities().Single(e => e.ID == "17836" && e.BlueprintName == "PeatCutter"),
    zone.GetCell(58, 6).GetTopVisibleObject() };
if (targets[2]?.BlueprintName != "MarlbackScrabbler") throw new System.InvalidOperationException("Missing the capture creature.");
var tiles = (UnityEngine.Tilemaps.Tilemap)typeof(CavesOfOoo.Rendering.ZoneRenderer).GetField(
    "_tilemap", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(renderer);
var camera = UnityEngine.Camera.main;
var anchors = targets.Select((actor, index) =>
{
    var cell = zone.GetEntityCell(actor);
    var tile = new UnityEngine.Vector3Int(cell.X, CavesOfOoo.Core.Zone.Height - 1 - cell.Y, 0);
    var center = tiles.GetCellCenterWorld(tile);
    var normalized = camera.WorldToViewportPoint(center);
    var east = camera.WorldToViewportPoint(tiles.GetCellCenterWorld(tile + UnityEngine.Vector3Int.right));
    var north = camera.WorldToViewportPoint(tiles.GetCellCenterWorld(tile + UnityEngine.Vector3Int.up));
    return new { actor.ID, actor.BlueprintName, name = actor.GetDisplayName(), cell.X, cell.Y,
        label = new[] { "burning", "poison", "shock" }[index], u = normalized.x, v = normalized.y,
        du = east.x - normalized.x, dv = north.y - normalized.y };
}).ToArray();

return new { anchors, rect = new[]{ camera.rect.x, camera.rect.y, camera.rect.width, camera.rect.height }, px = new[]{camera.pixelRect.x, camera.pixelRect.y, camera.pixelRect.width, camera.pixelRect.height}, size = new[] { UnityEngine.Screen.width, UnityEngine.Screen.height } };
