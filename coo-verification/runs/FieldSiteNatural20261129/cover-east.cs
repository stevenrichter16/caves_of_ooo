const string owner = "Codex.FieldSiteNatural20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", "")
    || input?.TurnManager?.TickCount != 9730 || input?.CurrentZone?.ZoneID != "Overworld.2.5.0")
    throw new InvalidOperationException("Only change the guard geometry on the private pending fork");
var zone = input.CurrentZone;
var box = zone.GetReadOnlyEntities().Single(e => e.ID == "71584");
var site = box.GetPart<CavesOfOoo.Core.FieldSitePart>();
var guard = site.Defense;
if (guard?.ID != "71585" || !zone.GetEntityPosition(guard).Equals((43,13))
    || site.Attacker?.ID != "urqu:-1:s2" || !zone.GetEntityPosition(site.Attacker).Equals((46,13)) || site.Attempted)
    throw new InvalidOperationException("The saved guard and pending actor must match the uncovered branch");
var manager = input.ZoneManager as CavesOfOoo.Core.OverworldZoneManager;
var spec = new CavesOfOoo.Core.PlacementSpec { GroundClass = CavesOfOoo.Core.PlacementCheck.OpenGround, Solid = false };
var check = CavesOfOoo.Core.PlacementCheck.Evaluate(manager, zone, 47, 13, spec, guard);
if (!check.Ok) throw new InvalidOperationException(string.Join(",", check.Reasons));
if (!zone.MoveEntity(guard, 47, 13)) throw new InvalidOperationException("No physical contrast");
return new { guard=guard.ID, from="43,13", to=zone.GetEntityPosition(guard).ToString(), tick=input.TurnManager.TickCount,
    actor=site.Attacker.ID, actorAt=zone.GetEntityPosition(site.Attacker).ToString(), nativePlacementCheck=check.Ok };
