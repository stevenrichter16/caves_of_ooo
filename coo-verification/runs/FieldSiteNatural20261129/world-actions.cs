var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
var menu=input.WorldActionMenuUI;
var actions=(System.Collections.IEnumerable)menu.GetType().GetField("_actions",flags).GetValue(menu);
return new {mode=input.GetType().GetField("_inputState",flags).GetValue(input).ToString(), selected=menu.HighlightedAction?.Display, rows=actions.Cast<CavesOfOoo.Core.InventoryAction>().Select(a=>new {a.Display, key=a.Key.ToString(), a.Command,a.IsDisabled,a.DisabledCode,a.DisabledReason,a.Hint}).ToArray()};
