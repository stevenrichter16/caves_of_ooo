const string owner = "Codex.FieldSiteCoverage20261128.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new System.InvalidOperationException("Outside the private coverage test");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var player = input.PlayerEntity;
var start = zone.GetEntityCell(player);
if(zone.ZoneID != "Overworld.2.5.0" || input.TurnManager.TickCount != 8460 || start.X != 47 || start.Y != 19)
    throw new System.InvalidOperationException("Expected the exact prepared archive");
var box = zone.GetReadOnlyEntities().Single(e => e.ID == "71584");
var site = box.GetPart<CavesOfOoo.Core.FieldSitePart>();
var response = site.Defense.GetPart<CavesOfOoo.Core.FieldSiteDefensePart>();
var defenseCell = zone.GetEntityCell(site.Defense);
if (site.Attempted || response.Strength != 5 || defenseCell.X != 43 || defenseCell.Y != 13)
    throw new System.InvalidOperationException("Expected the unresolved installed response");
response.Strength = 6;
if (!CavesOfOoo.Core.MovementSystem.TryMoveTo(player, zone, 44, 14))
    throw new System.InvalidOperationException("Cannot reach the test observation cell");
var renderer = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.ZoneRenderer>();
renderer.RenderZone();
bool move = CavesOfOoo.Core.HeldFixtureActions.CanMoveTo(player, site.Defense, zone, 45, 15, out string reason);
return new { tick = input.TurnManager.TickCount, observer = zone.GetEntityPosition(player).ToString(), move, reason};
