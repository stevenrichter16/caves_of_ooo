var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var menu=input.WorldActionMenuUI;
var actions=(System.Collections.IEnumerable)menu.GetType().GetField("_actions",flags).GetValue(menu);
return new {selected=menu.HighlightedAction.Display,rows=actions.Cast<CavesOfOoo.Core.InventoryAction>().Select(a=>a.Display+" ["+a.Key+"] "+a.Command).ToArray(),choices=CavesOfOoo.Core.ConversationManager.VisibleChoices.Select(c=>c.Text).ToArray()};
