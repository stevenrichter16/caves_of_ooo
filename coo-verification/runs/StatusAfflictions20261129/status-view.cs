const string owner = "Codex.EquipmentPlacement20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new System.InvalidOperationException("Expected the owned private Continue.");

var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var playerCell = zone.GetEntityCell(input.PlayerEntity);
var actors = zone.GetReadOnlyEntities().Where(e =>
    e.HasTag("Player") || e.GetPart<CavesOfOoo.Core.BrainPart>() != null || e.HasTag("Creature"))
    .Select(e => new { e, c = zone.GetEntityCell(e) })
    .Where(x => x.c?.IsVisible == true && x.c.Explored)
    .Select(x => new { x.e.ID, x.e.BlueprintName, name = x.e.GetDisplayName(), x.c.X, x.c.Y });
var cells = Enumerable.Range(playerCell.Y - 2, 6).Where(y => y >= 0).SelectMany(y =>
    Enumerable.Range(playerCell.X - 4, 9).Select(x => zone.GetCell(x,y))).Where(c =>
    c?.IsVisible == true && c.Explored && !c.IsSolid())
    .Select(c => new { c.X, c.Y, top = c.GetTopVisibleObject()?.BlueprintName });
return new { zone = zone.ZoneID, turn = input.TurnManager.TickCount, actors = actors.ToArray(),
    cells = cells.ToArray(), player = new { playerCell.X, playerCell.Y }, camera = UnityEngine.Camera.main?.name,
    size = new[] { UnityEngine.Screen.width, UnityEngine.Screen.height } };
