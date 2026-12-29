const string owner = "Codex.WestBankSavedWalk20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Expected the isolated west-bank field run.");

var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var player = input.PlayerEntity;
var from = zone.GetEntityCell(player);
int goalX = GOAL_X;
int goalY = GOAL_Y;
var goal = zone.GetCell(goalX, goalY);
if (from == null || goal == null) throw new InvalidOperationException("The ordinary walk needs two real cells in the current zone.");

Func<CavesOfOoo.Core.Cell, bool> safe = candidate => {
    if (candidate == null || !zone.CanPlaceFootprint(player, candidate.X, candidate.Y)) return false;
    foreach (var tile in zone.GetOccupiedCells(player, candidate.X, candidate.Y))
    {
        if (tile == null) return false;
        foreach (var entity in tile.Occupants)
            if (entity != player && (entity.HasTag("Creature") || entity.HasPart<CavesOfOoo.Core.LiquidPoolPart>()
                || entity.HasPart<CavesOfOoo.Core.TriggerOnStepPart>() || entity.HasEffect<CavesOfOoo.Core.BurningEffect>()
                || entity.GetPart<CavesOfOoo.Core.ThermalPart>()?.IsAflame == true)) return false;
        var state = zone.TileState.Get(tile.X, tile.Y);
        if (state != null && (state.Heat != 0 || state.Cold != 0 || state.Charge != 0
            || !string.IsNullOrEmpty(state.Cloud) || state.Residues.Any(r => r.Id == "embers" && r.Turns > 0))) return false;
    }
    return CavesOfOoo.Core.TerrainNavigationWeight.ForStep(zone, candidate.X, candidate.Y, player) == 0;
};

var prior = new System.Collections.Generic.Dictionary<CavesOfOoo.Core.Cell, CavesOfOoo.Core.Cell>();
var queue = new System.Collections.Generic.Queue<CavesOfOoo.Core.Cell>();
int[] dx = { 0, 1, 1, 1, 0, -1, -1, -1 };
int[] dy = { -1, -1, 0, 1, 1, 1, 0, -1 };
prior.Add(from, null);
queue.Enqueue(from);
while (queue.Count > 0 && !prior.ContainsKey(goal))
{
    var here = queue.Dequeue();
    for (int direction = 0; direction < dx.Length; direction++)
    {
        var step = zone.GetCell(here.X + dx[direction], here.Y + dy[direction]);
        if (step == null || prior.ContainsKey(step) || !safe(step)) continue;
        if (dx[direction] != 0 && dy[direction] != 0
            && zone.GetCell(step.X, here.Y).BlocksMovement(player)
            && zone.GetCell(here.X, step.Y).BlocksMovement(player)) continue;
        prior.Add(step, here);
        queue.Enqueue(step);
    }
}
if (!prior.ContainsKey(goal))
    throw new InvalidOperationException(string.Format("No safe ordinary walk in {0} from ({1},{2}) to ({3},{4}).",
        zone.ZoneID, from.X, from.Y, goalX, goalY));

var cells = new System.Collections.Generic.List<CavesOfOoo.Core.Cell>();
for (var step = goal; step != from; step = prior[step]) cells.Add(step);
cells.Reverse();
var previous = from;
var path = cells.Select(step => {
    var delta = new { dx = step.X - previous.X, dy = step.Y - previous.Y };
    previous = step;
    return delta;
}).ToArray();
return new { zone = zone.ZoneID, from.X, from.Y, goalX, goalY, path };
