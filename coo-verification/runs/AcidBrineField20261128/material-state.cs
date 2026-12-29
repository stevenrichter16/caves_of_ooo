const string owner="Codex.AcidBrineField20261128.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(!EditorApplication.isPlaying||root==null||root!=SessionState.GetString(owner+"root",""))throw new InvalidOperationException("No isolated trial.");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var z=input.CurrentZone;
var a=input.PlayerEntity;
var actor=z.GetEntityCell(a);
var inv=a.GetPart<CavesOfOoo.Core.InventoryPart>();
var items=inv.Objects.Select(e=>new{e.ID,e.BlueprintName,n=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1,p=e.GetPart<CavesOfOoo.Core.ReagentPart>()?.PropertiesRaw}).ToArray();
var context=z.GetReadOnlyEntities().Where(e=>e.HasPart<CavesOfOoo.Core.LiquidPoolPart>()||e.HasPart<CavesOfOoo.Core.AlchemyStillPart>()||e.HasPart<CavesOfOoo.Core.ScraperPart>()||e.HasPart<CavesOfOoo.Core.SourceStockPart>()).Select(e=>{
    var c=z.GetEntityCell(e);var pool=e.GetPart<CavesOfOoo.Core.LiquidPoolPart>();var stock=e.GetPart<CavesOfOoo.Core.SourceStockPart>();
    return new{e.ID,e.BlueprintName,x=c?.X,y=c?.Y,visible=c?.IsVisible,volume=pool?.Volume,liquid=pool?.LiquidId,catchLeft=stock?.Available};
}).ToArray();
return new{z.ZoneID,x=actor.X,y=actor.Y,tick=input.TurnManager.TickCount,hp=a.GetStatValue("Hitpoints"),items,context};
