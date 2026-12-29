var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var ui = input.PickupUI;
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var items = (System.Collections.Generic.List<CavesOfOoo.Core.Entity>)ui.GetType().GetField("_items",flags).GetValue(ui);
return new {
    open=ui.IsOpen,
    cursor=(int)ui.GetType().GetField("_cursorIndex",flags).GetValue(ui),
    container=(ui.GetType().GetField("_sourceContainer",flags).GetValue(ui) as CavesOfOoo.Core.Entity)?.ID,
    items=items.Select(e=>new {e.ID,e.BlueprintName,name=e.GetDisplayName()}).ToArray()
};
