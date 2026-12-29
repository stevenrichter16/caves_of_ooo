const string owner="Codex.CausewayTradeComparison20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(root==null||root!=SessionState.GetString(owner+"root",""))throw new System.InvalidOperationException("Owned private save required");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var ui=input.TradeUI;
if(!ui.IsOpen)throw new System.InvalidOperationException("Trade menu not open");
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
var t=ui.GetType();
System.Func<string,object> get=name=>t.GetField(name,f).GetValue(ui);
var buyer=(CavesOfOoo.Core.Entity)get("_trader");
var pending=(bool)get("_confirmActive") && !(bool)get("_confirmDeal") ? get("_confirmRow") : null;
var pendingItem=(CavesOfOoo.Core.Entity)pending?.GetType().GetField("Item",f)?.GetValue(pending);
var price=pending?.GetType().GetField("Price",f)?.GetValue(pending);
var actor=input.PlayerEntity;
var at=input.CurrentZone.GetEntityCell(actor);
System.Func<CavesOfOoo.Core.Entity,object[]> stock=e=>e.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Where(o=>o.BlueprintName == "FireClay" || o.BlueprintName == "FrogOil")
    .Select(o=>(object)new {o.ID, o.BlueprintName, units=o.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1}).ToArray();
return new {tick=input.TurnManager.TickCount,x=at.X,y=at.Y,hp=actor.GetStatValue("Hitpoints"),
    buyer=buyer.GetDisplayName(),buyerId=buyer.ID,buyerPurse=CavesOfOoo.Core.TradeSystem.GetDrams(buyer),buyerStock=stock(buyer),
    drams=CavesOfOoo.Core.TradeSystem.GetDrams(actor),pack=stock(actor),
    quote=pendingItem==null?null:new {pendingItem.ID, pendingItem.BlueprintName, price, count=get("_confirmCount"), panel=get("_confirmPanel")},
    status=ui.StatusMessage };
