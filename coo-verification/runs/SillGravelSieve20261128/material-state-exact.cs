const string owner="Codex.SillGravelSieve20261128.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(!EditorApplication.isPlaying||root==null||root!=SessionState.GetString(owner+"root",""))throw new InvalidOperationException("No isolated trial.");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var z=input.CurrentZone;
var a=input.PlayerEntity;
var actor=z.GetEntityCell(a);
var inv=a.GetPart<CavesOfOoo.Core.InventoryPart>();
var items=inv.Objects.Select(e=>new{e.ID,e.BlueprintName,n=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1,p=e.GetPart<CavesOfOoo.Core.ReagentPart>()?.PropertiesRaw,brew=e.GetPart<CavesOfOoo.Core.BrewItemPart>()?.EffectsRaw,form=e.GetPart<CavesOfOoo.Core.BrewItemPart>()?.Form,label=e.GetDisplayName()}).ToArray();
var gear=inv.EquippedItems.Values.Distinct().Select(e=>new{e.ID,e.BlueprintName,cut=e.HasPart<CavesOfOoo.Core.CuttingToolPart>(),label=e.GetDisplayName()}).ToArray();
var context=z.GetReadOnlyEntities().Where(e=>e.HasPart<CavesOfOoo.Core.LiquidPoolPart>()||e.HasPart<CavesOfOoo.Core.AlchemyStillPart>()||e.HasPart<CavesOfOoo.Core.ScraperPart>()||e.HasPart<CavesOfOoo.Core.SourceStockPart>()||e.HasPart<CavesOfOoo.Core.FuelPart>()).Select(e=>{
    var c=z.GetEntityCell(e);var pool=e.GetPart<CavesOfOoo.Core.LiquidPoolPart>();var stock=e.GetPart<CavesOfOoo.Core.SourceStockPart>();
    return new{e.ID,e.BlueprintName,x=c?.X,y=c?.Y,visible=c?.IsVisible,volume=pool?.Volume,liquid=pool?.LiquidId,catchLeft=stock?.Available,capacity=stock?.Capacity};
}).ToArray();
return new{z.ZoneID,x=actor.X,y=actor.Y,tick=input.TurnManager.TickCount,hp=a.GetStatValue("Hitpoints"),items,gear,context};
