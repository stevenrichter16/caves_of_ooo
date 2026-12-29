const string owner = "Codex.StumpSprayLedge20261127.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No owned Stump run");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input?.CurrentZone;
var actor = input?.PlayerEntity;
if (zone == null || actor == null || zone.ZoneID != "Overworld.4.4.0")
    return new { ready = false };
var player = zone.GetEntityCell(actor);
var rows = new System.Collections.Generic.List<string>();
for (int y = 11; y <= 23; y++)
{
    var row = new System.Text.StringBuilder();
    for (int x = 24; x <= 55; x++)
    {
        var cell = zone.GetCell(x, y);
        row.Append(cell == player ? '@'
            : !cell.IsVisible ? '?'
            : cell.Objects.Any(entity => entity.HasTag("Creature")) ? '!'
            : cell.Objects.Any(entity => entity.BlueprintName == "StairsDown") ? '>'
            : cell.BlocksMovement() ? '#'
            : cell.Objects.Any(entity => entity.BlueprintName == "SprayPool") ? '~'
            : cell.Objects.Any(entity => entity.BlueprintName == "DescentLedge") ? '=' : '.');
    }
    rows.Add(row.ToString());
}
return new { ready = true, zone = zone.ZoneID, x = player.X, y = player.Y, firstX = 24, firstY = 11, rows };
