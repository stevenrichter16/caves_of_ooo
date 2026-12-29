const string owner = "Codex.RouteJournal20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Expected an isolated route journal run.");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor = input.PlayerEntity;
var zone = input.CurrentZone;
var at = zone.GetEntityCell(actor);
var journal = CavesOfOoo.Core.RouteRecording.Get(actor);
Func<CavesOfOoo.Core.RecordedRoute, object> describe = route => route == null ? null : new { route.Name,
    route.Truncated, points = route.Points.Select(p => new {p.ZoneId, p.X, p.Y, kind = p.Kind.ToString(), p.Required}).ToArray() };
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
return new { tick = input.TurnManager.TickCount, zone = zone.ZoneID, at.X, at.Y, hp = actor.GetStatValue("Hitpoints"),
    draft = describe(journal?.Draft), saved = journal?.Saved.Select(describe).ToArray(),
    mode = input.GetType().GetField("_inputState", flags).GetValue(input).ToString(),
    reader = input.AnnouncementUI.GetType().GetField("_message", flags).GetValue(input.AnnouncementUI),
    pack = actor.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Where(e => e.BlueprintName.StartsWith("Hearthbulb"))
        .Select(e => new { e.ID, e.BlueprintName, count = e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1 }).ToArray() };
