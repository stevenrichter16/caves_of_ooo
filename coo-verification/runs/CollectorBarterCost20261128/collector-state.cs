var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;
var z=input.CurrentZone;
var at=z.GetEntityCell(actor);
var held=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var manager=(CavesOfOoo.Core.OverworldZoneManager)input.ZoneManager;
return new {
    zone=z.ZoneID,x=at.X,y=at.Y,tick=input.TurnManager.TickCount,hp=actor.GetStatValue("Hitpoints"), player=actor.ID, seed=manager.WorldSeed,
    pack=held.Objects.Select(e=>new{e.ID,e.BlueprintName,n=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1,
        food=e.HasPart<CavesOfOoo.Core.FoodPart>(),carriedBy=e.GetPart<CavesOfOoo.Core.PhysicsPart>()?.InInventory?.ID}).ToArray(),
    groundFood=at.Objects.Where(e=>e.HasPart<CavesOfOoo.Core.FoodPart>()).Select(e=>new {e.ID,e.BlueprintName,n=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1}).ToArray(),
    birds=z.GetReadOnlyEntitiesWithPart<CavesOfOoo.Core.SpreadCollectorPart>().Select(e=>{
        var p=e.GetPart<CavesOfOoo.Core.SpreadCollectorPart>();var loc=z.GetEntityCell(e);var brain=e.GetPart<CavesOfOoo.Core.BrainPart>();
        return new { e.ID,e.BlueprintName,x=loc.X,y=loc.Y,visible=loc.IsVisible,p.Configured,phase=p.Phase.ToString(),p.Actions,barter=e.HasPart<CavesOfOoo.Core.CollectorBarterPart>(),
            targetId=p.Target?.ID,targetBlueprint=p.Target?.BlueprintName,carriedItem=p.CurrentCarriedItem?.ID,
            targetX=z.GetEntityCell(p.Target)?.X,targetY=z.GetEntityCell(p.Target)?.Y,storedAt=p.Target?.GetPart<CavesOfOoo.Core.PhysicsPart>()?.InInventory?.ID,
            p.HomeX,p.HomeY,combat=brain?.Target?.ID,hp=e.GetStatValue("Hitpoints") };
    }).ToArray(),
    log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(12).Select(e=>e.Text).ToArray()
};
