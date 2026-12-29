var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var weapon=pack.Objects.Concat(pack.EquippedItems.Values).SingleOrDefault(e=>e.ID=="2703");
var effect=weapon?.GetPart<CavesOfOoo.Core.EnhancementChoirIron>();
return new{weapon=weapon?.ID,slot=pack.EquippedItems.Where(p=>p.Value==weapon).Select(p=>p.Key).FirstOrDefault(),name=weapon?.GetDisplayName(),bonus=effect?.BonusDamage,modifications=weapon?.GetIntProperty("ModificationCount"),ore=pack.Objects.Where(e=>e.BlueprintName=="ChoirIron").Select(e=>new{e.ID,n=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1}).ToArray()};
