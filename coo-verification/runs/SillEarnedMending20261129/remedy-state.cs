const string owner = "Codex.SillEarnedMending20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (root == null || root != SessionState.GetString(owner + "root", "")) throw new InvalidOperationException("Owned private save required");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor = input.PlayerEntity;
var zone = input.CurrentZone;
var at = zone.GetEntityCell(actor);
var tracked = new[] { "GroveRed", "Mendleaf", "MendleafSprig", "ConcentratedMendleaf", "BrewedTonic", "HealingTonic" };
return new {
    zone = zone.ZoneID, x = at.X, y = at.Y, hp = actor.GetStatValue("Hitpoints"), tick = input.TurnManager.TickCount,
    targets = zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "MendleafPlant" || e.BlueprintName == "Scribe" || e.HasPart<CavesOfOoo.Core.AlchemyStillPart>())
        .Select(e => new { e.ID, bp=e.BlueprintName, name=e.GetDisplayName(), x=zone.GetEntityCell(e)?.X, y=zone.GetEntityCell(e)?.Y,
            visible=zone.GetEntityCell(e)?.IsVisible, hp=e.GetStatValue("Hitpoints"), spent=e.GetPart<CavesOfOoo.Core.HarvestablePart>()?.Harvested,
            part=e.GetPart<CavesOfOoo.Core.HarvestablePart>()?.GetType().Name,
            actions=e.BlueprintName == "MendleafPlant" && CavesOfOoo.Core.SpatialQuery.Distance(zone, actor, e) <= 1
                ? CavesOfOoo.Core.WorldInteractionSystem.GatherActions(e,actor).Select(a=>a.Command).ToArray() : null }).ToArray(),
    items = actor.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Where(e => tracked.Contains(e.BlueprintName))
        .Select(e => new { id = e.ID, bp = e.BlueprintName, name = e.GetDisplayName(),
            count = e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1,
            reagent = e.GetPart<CavesOfOoo.Core.ReagentPart>()?.PropertiesRaw,
            healing = e.GetPart<CavesOfOoo.Core.TonicPart>()?.Healing, mixed = e.HasPart<CavesOfOoo.Core.BrewItemPart>() }).ToArray(),
    nearStill=CavesOfOoo.Core.AlchemyStillPart.IsNearStill(actor, zone)
};
