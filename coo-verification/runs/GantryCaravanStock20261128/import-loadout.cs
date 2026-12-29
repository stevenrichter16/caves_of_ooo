var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;
var bag=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var weapon=bag.Objects.Concat(bag.EquippedItems.Values).SingleOrDefault(e=>e!=null && e.ID=="2703");
var bonus=weapon?.GetPart<CavesOfOoo.Core.EnhancementPaleSalt>();
return new { turn=input.TurnManager.TickCount, zone=input.CurrentZone.ZoneID, hp=actor.GetStatValue("Hitpoints"),
    purse=CavesOfOoo.Core.TradeSystem.GetDrams(actor),
    salt=bag.Objects.Where(e=>e.BlueprintName=="PaleSalt").Select(e=>new { e.ID,count=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1 }).ToArray(),
    dagger=weapon?.ID, daggerName=weapon?.GetDisplayName(), active=weapon!=null && bag.EquippedItems.Values.Contains(weapon),
    tier=bonus?.Tier, damage=bonus?.BonusDamage, kind=bonus?.TargetMaterialTag };
