var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
return new { items=pack.Objects.Select(i=>new { i.ID, i.BlueprintName, n=i.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1 }).ToArray(),
 equipped=pack.EquippedItems.Values.Select(i=>new{i.ID,i.BlueprintName}).Distinct().ToArray(), parts=actor.Parts.Select(p=>p.GetType().Name).ToArray()};
