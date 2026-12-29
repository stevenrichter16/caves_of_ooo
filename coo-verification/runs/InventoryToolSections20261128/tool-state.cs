const string owner = "Codex.InventoryToolSections20261128.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No owned Tools playtest.");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;
var zone=input.CurrentZone;
var at=zone.GetEntityCell(actor);
var ui=input.InventoryUI;
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
Func<object, string, object> Field = (obj, name) => obj.GetType().GetField(name,flags).GetValue(obj);
Func<object, string, object> Prop = (obj, name) => obj.GetType().GetProperty(name,flags).GetValue(obj);
var rows=((System.Collections.IEnumerable)Field(ui,"_toolEntries")).Cast<object>()
    .Select((selection,index)=>{
        var entry=Field(selection,"Entry");
        var item=(CavesOfOoo.Core.Entity)Prop(entry,"Item");
        var operations=((System.Collections.IEnumerable)Prop(entry,"Operations")).Cast<object>()
            .Select(op=>new { title=Prop(op,"Title"),detail=Prop(op,"Detail"),ready=Prop(op,"IsReady"),setup=Prop(op,"IsSetup") }).ToArray();
        return new { index,item.ID,item.BlueprintName,name=Prop(entry,"Name"),location=Prop(entry,"Location"),section=Prop(entry,"Section").ToString(),units=Field(selection,"Units"),operations };
    }).ToArray();
var sources=zone.GetReadOnlyEntities().Where(e=>e.ID=="2105"||e.ID=="2106")
    .Select(e=>new { e.ID,available=e.GetPart<CavesOfOoo.Core.SourceStockPart>()?.Available }).ToArray();
var loot=actor.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Where(e=>e.ID=="2144"||e.ID=="2135"||e.BlueprintName=="VentScale")
    .Select(e=>new { e.ID,e.BlueprintName,n=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1 }).ToArray();
var labels=ui.GetComponentsInChildren<CavesOfOoo.Rendering.SkillScreenText>(true).Where(t=>t.isActiveAndEnabled).Select(t=>t.Content).ToArray();
var hits=((System.Collections.IEnumerable)Field(ui,"_ledgerHits")).Cast<object>().Count(hit=>Field(hit,"Kind").ToString()=="ToolRow");
return new{visibleToolRows=hits,labels,zone=zone.ZoneID,x=at.X,y=at.Y,tick=input.TurnManager.TickCount,hp=actor.GetStatValue("Hitpoints"),
    mode=Field(input,"_inputState").ToString(),isOpen=ui.IsOpen,panel=Field(ui,"_panel"),cursor=Field(ui,"_toolCursorIndex"),
    selected=((CavesOfOoo.Core.Entity)Field(ui,"_selectedTool"))?.ID,rows,sources,loot};
