var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var open=input?.TradeUI;
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
var merchant=open?.GetType().GetField("_trader",flags).GetValue(open) as CavesOfOoo.Core.Entity;
if(open?.IsOpen != true || merchant?.ID!="15262") throw new InvalidOperationException("Wrong native exchange screen");
var data=merchant.GetPart<CavesOfOoo.Core.MerchantStockPart>();
var rows=(System.Collections.IEnumerable)open.GetType().GetField("_leftRows",flags).GetValue(open);
var rendered=rows.Cast<object>().Select((r,index)=>{
    var t=r.GetType(); var item=(CavesOfOoo.Core.Entity)t.GetField("Item",flags).GetValue(r);
    return new { index, id=item.ID, blueprint=item.BlueprintName,name=(string)t.GetField("Name",flags).GetValue(r),
        price=(int)t.GetField("Price",flags).GetValue(r), special=(bool)t.GetField("Special",flags).GetValue(r) };
}).ToArray();
return new { tick=input.TurnManager.TickCount, cursor=(int)open.GetType().GetField("_leftCursor",flags).GetValue(open),
    purse=CavesOfOoo.Core.TradeSystem.GetDrams(input.PlayerEntity),
    vendorPurse=CavesOfOoo.Core.TradeSystem.GetDrams(merchant),
    confirms=(bool)open.GetType().GetField("_confirmActive",flags).GetValue(open),
    sourceId=merchant.ID, profile=data?.ProfileId, generation=data?.Generation,
    last=data?.LastSpecialTick, included=data?.BonusApplied,
    selection=data?.SelectionRaw, note=CavesOfOoo.Core.MerchantStockService.ProjectBenefit(merchant),
    labels=open.GetComponentsInChildren<UnityEngine.UI.Text>(false).Select(t=>t.text).ToArray(),rendered };
