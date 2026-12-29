const string owner = "Codex.MorrowfastBridgeFooting20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No owned west-bank produce run");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var menu = input.WorldActionMenuUI;
var actions = (System.Collections.IEnumerable)menu.GetType().GetField("_actions", flags).GetValue(menu);
return new { mode = input.GetType().GetField("_inputState", flags).GetValue(input).ToString(), open = menu.IsOpen,
    target = menu.SelectedTarget?.ID, picker = menu.IsTargetPicker, selected = menu.HighlightedAction?.Display,
    status = (System.Collections.Generic.List<string>)menu.GetType().GetField("_statusLines", flags).GetValue(menu),
    cursor = (int)menu.GetType().GetField("_cursorIndex", flags).GetValue(menu),
    rows = actions.Cast<CavesOfOoo.Core.InventoryAction>().Select(a => new { display = a.Display, a.Command, a.IsDisabled, a.Hint }).ToArray() };
