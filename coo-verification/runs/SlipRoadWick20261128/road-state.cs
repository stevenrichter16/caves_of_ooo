const string owner="Codex.SlipRoadWick20261128.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(!EditorApplication.isPlaying||root==null||root!=SessionState.GetString(owner+"root",""))throw new InvalidOperationException("No isolated road trial.");
var handler=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var world=(CavesOfOoo.Core.OverworldZoneManager)handler.ZoneManager;
var actor=handler.PlayerEntity;
var zone=handler.CurrentZone;
var at=zone.GetEntityCell(actor);
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var nearby=zone.GetReadOnlyEntities().Where(e=>e.HasPart<CavesOfOoo.Core.TorchLightPart>()||e.BlueprintName=="SlipEastLamp"||e.HasTag("Creature")&&!e.HasTag("Player")).Select(e=>{
 var cell=zone.GetEntityCell(e);
 var inv=e.GetPart<CavesOfOoo.Core.InventoryPart>();
 return new{e.ID,e.BlueprintName,label=e.GetDisplayName(),x=cell?.X,y=cell?.Y,v=cell?.IsVisible,light=e.GetPart<CavesOfOoo.Core.LightSourcePart>()?.Enabled,fuel=e.GetPart<CavesOfOoo.Core.FuelPart>()?.FuelMass,stock=inv?.Objects.Where(i=>i.HasPart<CavesOfOoo.Core.TorchLightPart>()||i.BlueprintName=="LampOil").Select(i=>new{i.ID,i.BlueprintName}).ToArray()};
}).ToArray();
var torch=pack.Objects.Concat(pack.EquippedItems.Values).Distinct().Where(e=>e.HasPart<CavesOfOoo.Core.TorchLightPart>()).Select(e=>new{e.ID,lit=e.GetPart<CavesOfOoo.Core.LightSourcePart>()?.Enabled,fuel=e.GetPart<CavesOfOoo.Core.FuelPart>()?.FuelMass,worn=e.GetPart<CavesOfOoo.Core.PhysicsPart>()?.Equipped==actor}).ToArray();
return new{zone=zone.ZoneID,x=at.X,y=at.Y,tick=handler.TurnManager.TickCount,hp=actor.GetStatValue("Hitpoints"),money=CavesOfOoo.Core.TradeSystem.GetDrams(actor),paid=world.SettlementManager.HasExistingCondition("Overworld.16.11.0","Slip.EastLampsLit"),torch,nearby};
