var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var view=input.TradeUI;
if (view==null || !view.IsOpen) throw new System.InvalidOperationException("Expected Trade");
var flags=System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var type=view.GetType();
System.Func<string,object> read=field=>type.GetField(field,flags).GetValue(view);
var deal=(CavesOfOoo.Core.BarterDeal)read("_deal");
System.Func<string,bool,object[]> items=(field, left)=>((System.Collections.IEnumerable)read(field)).Cast<object>().Select((r,i)=>{
   var item=(CavesOfOoo.Core.Entity)r.GetType().GetField("Item",flags).GetValue(r);
   return (object)new { index=i, item.ID, item.BlueprintName, units=CavesOfOoo.Core.BarterDeal.Units(item), selected=deal==null?0:left?deal.Taking(item):deal.Giving(item) };
}).ToArray();
return new { panel=(int)read("_panel"), left=(int)read("_leftCursor"), right=(int)read("_rightCursor"), balance=deal==null?0:deal.Balance,
    confirms=(bool)read("_confirmActive"), status=(string)read("_statusMessage"), leftRows=items("_leftRows",true), rightRows=items("_rightRows",false)};
