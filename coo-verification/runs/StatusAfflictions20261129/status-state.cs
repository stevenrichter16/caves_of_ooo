const string owner = "Codex.EquipmentPlacement20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new System.InvalidOperationException("Expected the private status animation test.");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var targets = new[] { input.PlayerEntity, zone.GetReadOnlyEntities().Single(e => e.ID == "17836" && e.BlueprintName == "PeatCutter"),
    zone.GetReadOnlyEntities().Single(e => e.ID == "17880" && e.BlueprintName == "MarlbackScrabbler") };
return new { root, turn = input.TurnManager.TickCount, zone = zone.ZoneID, subjects = targets.Select(actor => {
    var status = actor.GetPart<CavesOfOoo.Core.StatusEffectsPart>();
    var cell = zone.GetEntityCell(actor);
    return new { actor.ID, actor.BlueprintName, cell.X, cell.Y,
        hp = actor.GetStatValue("Hitpoints"), visible = cell.IsVisible,
        pose = status?.GetBodyAfflictions().ToString(), 
        effect = status?.GetAllEffects().Where(e => e.BodyMotion != CavesOfOoo.Core.BodyAffliction.None).Select(e => new { e.DisplayName, e.Duration }).ToArray()};
}).ToArray() };
