var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var shop=input.TradeUI;
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
var type=shop.GetType();
var rows=((System.Collections.IEnumerable)type.GetField("_leftRows",flags).GetValue(shop)).Cast<object>();
return new { open=shop.IsOpen, confirm=(bool)type.GetField("_confirmActive",flags).GetValue(shop),panel=(int)type.GetField("_panel",flags).GetValue(shop),cursor=(int)type.GetField("_leftCursor",flags).GetValue(shop),
    rows=rows.Select((row,i)=>{
        var t=row.GetType(); var item=(CavesOfOoo.Core.Entity)t.GetField("Item",flags).GetValue(row);
        return new {i,id=item?.ID,bp=item?.BlueprintName,units=item==null?0:item.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1, price=(int)t.GetField("Price",flags).GetValue(row)};
    }).ToArray(), status=shop.StatusMessage };
