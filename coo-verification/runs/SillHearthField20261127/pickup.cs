
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var ui=input.PickupUI;
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var type=ui.GetType();
var items=(System.Collections.IEnumerable)type.GetField("_items",flags).GetValue(ui);
return new {open=ui.IsOpen,cursor=type.GetField("_cursorIndex",flags).GetValue(ui),
    items=items.Cast<CavesOfOoo.Core.Entity>().Select(e=>new{e.ID,e.BlueprintName,name=e.GetDisplayName()}).ToArray()};