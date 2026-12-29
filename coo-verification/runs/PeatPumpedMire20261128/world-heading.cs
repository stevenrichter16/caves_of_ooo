var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
var menu=input.WorldActionMenuUI;
var reader=input.AnnouncementUI;
var actions=(System.Collections.IEnumerable)menu.GetType().GetField("_actions",flags).GetValue(menu);
return new {
    mode=input.GetType().GetField("_inputState",flags).GetValue(input).ToString(),
    open=menu.IsOpen,
    title=menu.IsOpen?(string)menu.GetType().GetMethod("BuildTitle",flags).Invoke(menu,null):null,
    target=menu.SelectedTarget?.ID,
    name=menu.SelectedTarget?.GetDisplayName(),
    pile=menu.SelectedCellIsPile,
    picker=menu.IsTargetPicker,
    selected=menu.HighlightedAction?.Command,
    reader=reader.IsOpen?(string)reader.GetType().GetField("_message",flags).GetValue(reader):null,
    rows=actions.Cast<CavesOfOoo.Core.InventoryAction>().Select(a=>new {a.Command,a.Display,a.IsDisabled,a.Hint}).ToArray()
};
