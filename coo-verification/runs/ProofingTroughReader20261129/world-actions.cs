var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
var menu=input.WorldActionMenuUI;
var actions=(System.Collections.IEnumerable)menu.GetType().GetField("_actions",flags).GetValue(menu);
var status=(System.Collections.IEnumerable)menu.GetType().GetField("_statusLines",flags).GetValue(menu);
var target=(CavesOfOoo.Core.Entity)menu.GetType().GetField("_target",flags).GetValue(menu);
return new {cursor=(int)menu.GetType().GetField("_cursorIndex",flags).GetValue(menu),target=target?.ID,status=status.Cast<string>().ToArray(),mode=input.GetType().GetField("_inputState",flags).GetValue(input).ToString(), selected=menu.HighlightedAction?.Display, rows=actions.Cast<CavesOfOoo.Core.InventoryAction>().Select(a=>new {a.Display, key=a.Key.ToString(), a.Command,a.IsDisabled,a.DisabledCode,a.DisabledReason,a.Hint,via=a.Via?.ID}).ToArray()};
