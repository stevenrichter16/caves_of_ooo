var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;
var actor=input.PlayerEntity;
var at=zone.GetEntityCell(actor);
var keeper=zone.GetReadOnlyEntities().Single(e=>e.ID=="22533" && e.BlueprintName=="Quartermaster");
var desk=zone.GetEntityCell(keeper);
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var stock=keeper.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Where(i=>i.BlueprintName.StartsWith("Loaner"))
    .Select(i=>new {id=i.ID,bp=i.BlueprintName,cost=CavesOfOoo.Core.RentalSystem.GetRentalCost(i,actor,keeper),held=i.GetPart<CavesOfOoo.Core.PhysicsPart>()?.InInventory?.ID}).ToArray();
var loans=pack.Objects.Concat(pack.EquippedItems.Values).Distinct().Where(i=>i.BlueprintName.StartsWith("Loaner"))
    .Select(i=>new {id=i.ID,bp=i.BlueprintName,paid=i.GetPart<CavesOfOoo.Core.RentalPart>()?.InkPaid,lessor=i.GetPart<CavesOfOoo.Core.RentalPart>()?.LessorBlueprintName,held=i.GetPart<CavesOfOoo.Core.PhysicsPart>()?.InInventory?.ID,worn=i.GetPart<CavesOfOoo.Core.PhysicsPart>()?.Equipped?.ID}).ToArray();
return new {zone=zone.ZoneID,x=at.X,y=at.Y,ownerX=desk.X,ownerY=desk.Y,desk=keeper.HasPart<CavesOfOoo.Core.RentalDeskPart>(),
    ink=CavesOfOoo.Core.RentalSystem.GetInk(actor),hp=actor.GetStatValue("Hitpoints"),tick=CavesOfOoo.Core.TurnManager.Active.TickCount,stock,loans};
