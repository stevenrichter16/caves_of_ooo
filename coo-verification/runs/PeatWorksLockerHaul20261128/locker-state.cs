var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var actor = input.PlayerEntity;
var pack = actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var locker = zone.GetReadOnlyEntitiesWithPart<CavesOfOoo.Core.ContainerLoadPart>().Single(e=>e.ID=="13286");
var container = locker.GetPart<CavesOfOoo.Core.ContainerPart>();
var p = zone.GetEntityCell(actor);
var l = zone.GetEntityCell(locker);
var handle = locker.GetPart<CavesOfOoo.Core.HandlingPart>();
var drag = actor.GetPart<CavesOfOoo.Core.DragPart>();
System.Func<CavesOfOoo.Core.Entity,object> details=e=>new {e.ID,e.BlueprintName,
    n=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1,
    weight=CavesOfOoo.Core.HandlingService.GetWeight(e),
    carriedBy=e.GetPart<CavesOfOoo.Core.PhysicsPart>()?.InInventory?.ID,
    equippedBy=e.GetPart<CavesOfOoo.Core.PhysicsPart>()?.Equipped?.ID};
return new {
    zone=zone.ZoneID,x=p.X,y=p.Y,lx=l.X,ly=l.Y,tick=input.TurnManager.TickCount,hp=actor.GetStatValue("Hitpoints"),speed=actor.GetStatValue("Speed"), strength=actor.GetStatValue("Strength"), actor=actor.ID,
    acidResistance=actor.GetStatValue("AcidResistance"),packCapacity=pack.MaxWeight,cap=CavesOfOoo.Core.DragRules.MaxDragWeight(actor),verdict=CavesOfOoo.Core.DragRules.CanDrag(actor,locker).ToString(),
    locker=locker.ID, shell=handle.Weight, weight=CavesOfOoo.Core.DragRules.WeightOf(locker), grip=drag?.Dragged?.ID, penalty=drag?.AppliedPenalty,
    items=container.Contents.Select(details).ToArray(), carried=pack.Objects.Select(details).ToArray(),worn=pack.EquippedItems.Values.Distinct().Select(details).ToArray(),
    log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(10).Select(e=>e.Text).ToArray()
};
