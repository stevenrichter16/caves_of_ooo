var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var player=input.PlayerEntity;
var z=input.CurrentZone;
var at=z.GetEntityCell(player);
System.Func<CavesOfOoo.Core.Entity,object> item=e=>{
 var v=e.GetPart<CavesOfOoo.Core.LiquidVesselPart>();
 return new {e.ID,e.BlueprintName,name=e.GetDisplayName(),count=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1, weight=e.GetStatValue("Weight"),liquid=v?.LiquidId,vol=v?.Volume,value=e.GetPart<CavesOfOoo.Core.CommercePart>()?.Value};
};
var relevant=z.GetReadOnlyEntities().Where(e=>e.HasTag("Creature")||e.BlueprintName=="FishingWeir"||e.BlueprintName=="Well"||e.HasPart<CavesOfOoo.Core.TraderPart>()||e.BlueprintName=="CurationSorter"||e.ID=="concern:ledger.stakes:tenth").Select(e=>new{e.ID,e.BlueprintName,name=e.GetDisplayName(),cell=z.GetEntityCell(e),stock=e.GetPart<CavesOfOoo.Core.TraderPart>()==null?null:e.GetPart<CavesOfOoo.Core.InventoryPart>()?.Objects.Select(item).ToArray()}).Where(o=>o.cell!=null).Select(o=>new{o.ID,o.BlueprintName,o.name,x=o.cell.X,y=o.cell.Y,o.stock}).ToArray();
var pack=player.GetPart<CavesOfOoo.Core.InventoryPart>();
return new{zone=z.ZoneID,x=at.X,y=at.Y,drams=CavesOfOoo.Core.TradeSystem.GetDrams(player),pack=pack.Objects.Select(item).ToArray(),relevant};
