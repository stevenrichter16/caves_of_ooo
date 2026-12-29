var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;var zone=input.CurrentZone;var origin=zone.GetEntityCell(actor);
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var scratch=pack.Objects.FirstOrDefault(e=>e.BlueprintName=="Scraper");
var shafts=zone.GetReadOnlyEntities().Where(e=>e.HasPart<CavesOfOoo.Core.StairsDownPart>()||e.HasPart<CavesOfOoo.Core.StairsUpPart>()).Select(e=>{
 var at=zone.GetEntityCell(e);return new{e.ID,e.BlueprintName,x=at.X,y=at.Y,visible=at.IsVisible};
}).ToArray();
var sources=zone.GetReadOnlyEntities().Where(e=>CavesOfOoo.Core.ProofingSources.ElementOf(e)!=null && e.GetPart<CavesOfOoo.Core.RenderPart>()!=null && e.GetPart<CavesOfOoo.Core.RenderPart>().Visible).Select(e=>{
 var at=zone.GetEntityCell(e);var element=CavesOfOoo.Core.ProofingSources.ElementOf(e);
 var stock=CavesOfOoo.Core.ProofingSources.StockHolder(zone,e,element);
 return new{e.ID,e.BlueprintName,name=e.GetDisplayName(),x=at.X,y=at.Y,visible=at.IsVisible,explored=at.Explored,
 rawDistance=Math.Max(Math.Abs(at.X-origin.X),Math.Abs(at.Y-origin.Y)),
 ray=CavesOfOoo.Core.AIHelpers.HasLineOfSight(zone,origin.X,origin.Y,at.X,at.Y),
 element=element.Id,reagent=element.Collects,holder=stock.ID,
 remaining=stock.GetPart<CavesOfOoo.Core.SourceStockPart>()?.AvailableAt(CavesOfOoo.Core.WorldClock.CurrentTick)
     ??CavesOfOoo.Core.SourceStockPart.CapacityFor(zone,stock),
 volume=e.GetPart<CavesOfOoo.Core.LiquidPoolPart>()?.Volume};
}).OrderBy(o=>o.rawDistance).ThenBy(o=>o.ID).ToArray();
var rows=new List<string>();
for(int y=0;y<CavesOfOoo.Core.Zone.Height;y++)
{
 var text=new System.Text.StringBuilder();
 for(int x=0;x<CavesOfOoo.Core.Zone.Width;x++)
 {
  var c=zone.GetCell(x,y);
  text.Append(c.IsSolid()||zone.TileState.ObscuresSight(x,y)?'#':c.Objects.Any(e=>e!=actor&&e.HasTag("Creature"))?'!':c.Objects.Any(e=>e.HasPart<CavesOfOoo.Core.LiquidPoolPart>())?'~':x==origin.X&&y==origin.Y?'@':'.');
 }
 rows.Add(text.ToString());
}
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var scrapeRows=scratch==null?null:CavesOfOoo.Core.InventorySystem.GetActions(actor,scratch).Where(a=>a.Name=="ScrapeSource").Select(a=>new {a.Display,a.Command,a.IsDisabled,a.Hint}).ToArray();
return new{zone=zone.ZoneID,x=origin.X,y=origin.Y,tick=input.TurnManager.TickCount,hp=actor.GetStatValue("Hitpoints"),
 mode=input.GetType().GetField("_inputState",flags).GetValue(input).ToString(),actor=actor.ID,drams=CavesOfOoo.Core.TradeSystem.GetDrams(actor),
 sources,shafts,rows,scrapeRows,purseWeight=pack.GetCarriedWeight(),inventory=pack.Objects.Select(e=>new{e.ID,e.BlueprintName,units=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1}).ToArray(),
 log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(9).Select(e=>e.Text).ToArray()};
