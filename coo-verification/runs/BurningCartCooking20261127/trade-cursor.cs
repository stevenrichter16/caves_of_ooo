var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var ui=input.TradeUI;
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
if(!ui.IsOpen)throw new System.InvalidOperationException("Trade closed");
var t=ui.GetType();
System.Func<string,object> read=name=>t.GetField(name,f).GetValue(ui);
System.Func<string,object[]> rows=name=>((System.Collections.IEnumerable)read(name)).Cast<object>().Select((r,i)=>{
 var item=(CavesOfOoo.Core.Entity)r.GetType().GetField("Item",f).GetValue(r);
 return (object)new {i,item.ID,item.BlueprintName,name=item.GetDisplayName(),count=item.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1};
}).ToArray();
UnityEngine.Color color;
return new{panel=read("_panel"),left=read("_leftCursor"),right=read("_rightCursor"),shop=rows("_leftRows"),pack=rows("_rightRows"),deal=ui.IsDealMode,confirm=read("_confirmActive"),drams=CavesOfOoo.Core.TradeSystem.GetDrams(input.PlayerEntity),summary=ui.IsDealMode?ui.DealSummary(out color):null,status=ui.StatusMessage};
