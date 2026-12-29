const string owner = "Codex.PeatWorksOpenedCrossing20261129.";
string root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Private run only");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var pools = new[] { 52, 53 }.Select(x => new { x,
    volume = zone.GetCell(x, 3).Objects.Select(e => e.GetPart<CavesOfOoo.Core.LiquidPoolPart>()).FirstOrDefault(p => p != null)?.Volume ?? 0 });
var walk = SessionState.GetString(owner + "crossingWalk", "").Split('\n', StringSplitOptions.RemoveEmptyEntries);
return new { pools = pools.ToArray(), walk };
