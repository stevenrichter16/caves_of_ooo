var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;
var pe=zone.GetEntityCell(input.PlayerEntity);
var merchant=zone.GetReadOnlyEntitiesWithPart<CavesOfOoo.Core.TraderPart>().Single(a=>a.BlueprintName=="MorrowfastOrrit");
var at=zone.GetEntityCell(merchant);
return new { id=merchant.ID, x=pe.X, y=pe.Y, merchantX=at.X, merchantY=at.Y, name=merchant.GetDisplayName(), stock=merchant.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Where(e=>e.BlueprintName=="KnotflaxCord").Select(e=>new {e.ID,n=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1}).ToArray() };
