const string owner = "Codex.PeatWorksOpenedCrossing20261129.";
string root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Private run only");

var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var cutter = zone.GetReadOnlyEntitiesWithPart<CavesOfOoo.Core.PeatWorksCutterPart>().Single();
var notice = zone.GetCell(8,11).Objects.Single(e => e.BlueprintName == "SoddenRouteNotice");
var order = notice.GetPart<CavesOfOoo.Core.PeatWorksClayOrderPart>();
if (order == null || cutter.ID != "17836")
    throw new InvalidOperationException("Expected the booked original cutter");

string key = owner + "crossingWalk";
SessionState.SetString(key, "");
EditorApplication.CallbackFunction collect = null;
string previous = "";
collect = () =>
{
    if (!EditorApplication.isPlaying || root != CavesOfOoo.Core.SaveGameService.SaveRootOverride
        || input == null || input.CurrentZone != zone)
    {
        EditorApplication.update -= collect;
        return;
    }
    var cell = zone.GetEntityCell(cutter);
    if (cell == null) return;
    var stamp = $"{cell.X},{cell.Y},{order.Phase}";
    if (stamp == previous) return;
    previous = stamp;
    var log = SessionState.GetString(key, "");
    if (log.Length < 10000)
        SessionState.SetString(key, log + $"{input.TurnManager.TickCount},{stamp}\n");
    if (order.Phase.ToString() == "Delivered") EditorApplication.update -= collect;
};
EditorApplication.update += collect;
return new { cutter = cutter.ID, sampled = "buyer position and phase after native turns" };
