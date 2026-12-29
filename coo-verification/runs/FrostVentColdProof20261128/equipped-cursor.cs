var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var ui=input.InventoryUI;
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
var slots=((System.Collections.IEnumerable)ui.GetType().GetField("_equipSlots",flags).GetValue(ui)).Cast<object>().ToArray();
return new {panel=ui.GetType().GetField("_panel",flags).GetValue(ui),cursor=ui.GetType().GetField("_equipCursorIndex",flags).GetValue(ui),
    ids=slots.Select(s=>((CavesOfOoo.Core.Entity)(s.GetType().GetProperty("EquippedItem",flags)?.GetValue(s)
        ?? s.GetType().GetField("EquippedItem",flags)?.GetValue(s)))?.ID).ToArray()};
