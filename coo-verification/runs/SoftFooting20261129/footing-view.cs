const string owner = "Codex.EquipmentPlacement20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new System.InvalidOperationException("Expected the owned private Continue.");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var actor = input.PlayerEntity;
var at = zone.GetEntityCell(actor);
var floor = at.Objects.FirstOrDefault(e => e.GetPart<CavesOfOoo.Core.WalkingFootingPart>() != null);
var adjacent = zone.GetCell(57,13);
var soft = adjacent.Objects.FirstOrDefault(e => e.GetPart<CavesOfOoo.Core.WalkingFootingPart>() != null);
var cells = Enumerable.Range(2,14).SelectMany(y => Enumerable.Range(49,13).Select(x => zone.GetCell(x,y)))
    .Where(c => c.Explored).Select(c => new { c.X, c.Y, c.IsVisible, blocked = c.IsSolid(),
        top = c.GetTopVisibleObject()?.BlueprintName, 
        bodies = c.Objects.Select(e => e.BlueprintName).ToArray() }).ToArray();
return new { root, zone = zone.ZoneID, 
    underfoot = floor?.GetDisplayName(), soft = soft?.GetDisplayName(),
    softCost = soft?.GetPart<CavesOfOoo.Core.WalkingFootingPart>()?.ExtraStepEnergy ?? 0,
    x = at.X, y= at.Y, turn = input.TurnManager.TickCount, energy = input.TurnManager.GetEnergy(actor),
    hp = actor.GetStatValue("Hitpoints"), speed = actor.GetStatValue("Speed",100), cells };
