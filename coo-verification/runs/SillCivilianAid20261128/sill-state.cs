var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var actor = input.PlayerEntity;
var at = zone.GetEntityCell(actor);
var targets = zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "Scribe" || e.BlueprintName.Contains("Snake") || e.BlueprintName == "Viper" || e.BlueprintName == "Weaponsmith")
    .Select(e => {
        var c = zone.GetEntityCell(e); var b = e.GetPart<CavesOfOoo.Core.BrainPart>();
        return new { id=e.ID, bp=e.BlueprintName, name=e.GetDisplayName(), x=c?.X, y=c?.Y, visible=c?.IsVisible,
            hp=e.GetStatValue("Hitpoints"), maxHp=e.GetStat("Hitpoints")?.Max, target=b?.Target?.ID,
            aid=e.HasPart<CavesOfOoo.Core.CivilianAidPart>(), goals=b?.GetGoalsSnapshot().OfType<CavesOfOoo.Core.KillGoal>().Select(g=>new { target=g.Target?.ID, active=!g.Finished() }).ToArray() };
    }).ToList();
var tonics = actor.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Where(e => e.BlueprintName=="HealingTonic")
    .Select(e => new {id=e.ID, units=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1}).ToArray();
return new { zone=zone.ZoneID, x=at.X,y=at.Y,hp=actor.GetStatValue("Hitpoints"),tick=CavesOfOoo.Core.TurnManager.Active.TickCount,tonics,targets };
