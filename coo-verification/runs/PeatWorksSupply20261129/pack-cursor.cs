const string owner = "Codex.PeatWorksSupply20261129.";
var ownedRoot = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || ownedRoot == null || ownedRoot != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Observe only the owned private Peat Works session.");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var ui = input.InventoryUI;
var f = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var rows = ((System.Collections.IEnumerable)ui.GetType().GetField("_rows",f).GetValue(ui)).Cast<object>().ToArray();
var result=new System.Collections.Generic.List<object>();
foreach(var row in rows) {
    var display = row.GetType().GetField("Item",f).GetValue(row);
    var item = display==null?null:(CavesOfOoo.Core.Entity)display.GetType().GetField("Item",f).GetValue(display);
    result.Add(new {id=item?.ID,name=item?.GetDisplayName(),bp=item?.BlueprintName});
}
var popup = ui.GetType().GetField("_itemActionPopup",f).GetValue(ui);
return new {
    rows=result, cursor=ui.GetType().GetField("_cursorIndex",f).GetValue(ui),
    panel=ui.GetType().GetField("_panel",f).GetValue(ui), popupCursor=popup?.GetType().GetField("CursorIndex",f).GetValue(popup),
    actions=popup==null?null:((System.Collections.IEnumerable)popup.GetType().GetField("Actions",f).GetValue(popup)).Cast<object>()
        .Select(a=>new { command=a.GetType().GetField("Command",f).GetValue(a),display=a.GetType().GetField("Label",f)?.GetValue(a) }).ToArray()
    };
