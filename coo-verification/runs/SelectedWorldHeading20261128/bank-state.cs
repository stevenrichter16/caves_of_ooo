const string marker="Codex.SelectedWorldHeading20261128.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(!EditorApplication.isPlaying||root==null||root!=SessionState.GetString(marker+"root",""))throw new InvalidOperationException("No isolated trial.");
var h=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var z=h.CurrentZone;var a=h.PlayerEntity;var pos=z.GetEntityCell(a);
var reserve=z.GetReadOnlyEntitiesWithPart<CavesOfOoo.Core.SillSettlingDepositPart>().SingleOrDefault();
var part=reserve?.GetPart<CavesOfOoo.Core.SillSettlingDepositPart>();var rc=z.GetEntityCell(reserve);
var waters=rc?.Objects.Where(e=>e.HasPart<CavesOfOoo.Core.LiquidPoolPart>()).Select(e=>new{e.ID,vol=e.GetPart<CavesOfOoo.Core.LiquidPoolPart>().Volume}).ToArray();
var stock=a.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Select(e=>new{e.ID,e.BlueprintName,label=e.GetDisplayName(),n=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1,
  vol=e.GetPart<CavesOfOoo.Core.LiquidVesselPart>()?.Volume,contents=e.GetPart<CavesOfOoo.Core.SiftableStockPart>()?.Contents,weight=e.GetPart<CavesOfOoo.Core.PhysicsPart>()?.Weight}).ToArray();
var w=(CavesOfOoo.Core.OverworldZoneManager)h.ZoneManager;
var here=z.GetReadOnlyEntitiesWithPart<CavesOfOoo.Core.WellSitePart>().SingleOrDefault();
var ws=here?.GetPart<CavesOfOoo.Core.WellSitePart>();
CavesOfOoo.Core.RepairableSiteState repair=null;
if(ws!=null) w.SettlementManager.TryGetExistingSite(ws.SettlementId,ws.SiteId,out repair);
var local=z.GetReadOnlyEntities().Where(e=>e.HasPart<CavesOfOoo.Core.WellPart>()||e.BlueprintName=="Elder"||e.GetDisplayName().Contains("Dovrin")).Select(e=>{
 var c=z.GetEntityCell(e);return new{e.ID,e.BlueprintName,label=e.GetDisplayName(),dialogue=e.GetPart<CavesOfOoo.Core.ConversationPart>()?.ConversationID,x=c?.X,y=c?.Y};
}).ToArray();
return new{zone=z.ZoneID,x=pos.X,y=pos.Y,tick=h.TurnManager.TickCount,hp=a.GetStatValue("Hitpoints"),purse=CavesOfOoo.Core.TradeSystem.GetDrams(a),
 deposit=reserve==null?null:new{reserve.ID,x=rc?.X,y=rc?.Y,spent=part.Harvested,v=rc?.IsVisible,waters,yield=part.YieldBlueprint},stock,local,grit=CavesOfOoo.Core.LiquidSlipSystem.HasGrit(z,41,17),
 marks=z.GetReadOnlyEntitiesWithPart<CavesOfOoo.Core.TrailMarkPart>().Select(e=>new{e.ID,x=z.GetEntityCell(e)?.X,y=z.GetEntityCell(e)?.Y,note=e.GetPart<CavesOfOoo.Core.TrailMarkPart>().Note}).ToArray(),
 well=repair!=null?new{here.ID,stage=repair.Stage.ToString(),outcome=repair.OutcomeTier.ToString()}:null};
