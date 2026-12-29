const string owner = "Codex.CompatibleRepairStock20261128.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root==null || root!=SessionState.GetString(owner+"root",""))
    throw new System.InvalidOperationException("No isolated Peat Works trial");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var ui=input.InventoryUI;
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
Func<object,string,object> get=(object x,string key)=>x.GetType().GetField(key,f).GetValue(x);
var rows=((System.Collections.IEnumerable)get(ui,"_toolEntries")).Cast<object>().Select((row,i)=>{
    var entry=get(row,"Entry");
    var item=(CavesOfOoo.Core.Entity)entry.GetType().GetProperty("Item",f).GetValue(entry);
    return new { index=i,id=item.ID,blueprint=item.BlueprintName };
}).ToArray();
var popup=get(ui,"_itemActionPopup");
return new { panel=get(ui,"_panel"),cursor=get(ui,"_toolCursorIndex"), rows,
    popupIndex=popup==null?null:get(popup,"CursorIndex"), owner=popup==null?null:((CavesOfOoo.Core.Entity)get(popup,"Item")).ID,
    actions=popup==null?null:((System.Collections.IEnumerable)get(popup,"Actions")).Cast<object>().Select((x,i)=>new {i,command=get(x,"Command"),label=get(x,"Label")}).ToArray() };
