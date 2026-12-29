const string owner = "Codex.WestBankProduceOrder20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No owned west-bank produce run");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var player = input.PlayerEntity;
var from = zone.GetEntityCell(player);
if (zone.ZoneID != "Overworld.3.6.0" || zone.GetCell(21,14).BlocksMovement(player))
    throw new InvalidOperationException("West-bank standing square is unavailable");
var path = CavesOfOoo.Core.FindPath.Search(zone, from.X, from.Y, 21, 14, actor: player, avoidHazards: true);
if (!path.Usable) throw new InvalidOperationException("No ordinary route to the west-bank standing square");
return new { from.X, from.Y, path = path.Steps.Select(d => new { dx = d.Item1, dy = d.Item2 }).ToArray() };
