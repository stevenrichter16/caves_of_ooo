var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var ui = input.InventoryUI;
var f = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var popup = ui.GetType().GetField("_itemActionPopup",f).GetValue(ui);
var labels = ui.GetComponentsInChildren<CavesOfOoo.Rendering.SkillScreenText>(false).Select(t => t.Content).ToArray();
var subject = popup?.GetType().GetField("Item",f)?.GetValue(popup) as CavesOfOoo.Core.Entity;
return new { subject = subject?.ID, name=subject?.GetDisplayName(), cursor=popup==null?-1:(int)popup.GetType().GetField("CursorIndex",f).GetValue(popup), mode = typeof(CavesOfOoo.Rendering.InputHandler).GetField("_inputState",f).GetValue(input).ToString(),
    panel = ui.GetType().GetField("_panel",f).GetValue(ui), equip = ui.GetType().GetField("_equipPopup",f).GetValue(ui)!=null, displace = ui.GetType().GetField("_displaceConfirm",f).GetValue(ui)!=null, query = ui.SearchQuery, search = ui.IsSearching, visible = labels.Where(t => t.IndexOf("lampvein", System.StringComparison.OrdinalIgnoreCase)>=0 || t.IndexOf("Apply", System.StringComparison.OrdinalIgnoreCase)>=0).ToArray(),
    actions = popup == null ? null : ((System.Collections.IEnumerable)popup.GetType().GetField("Actions",f).GetValue(popup)).Cast<object>().Select(a=>string.Join(" | ", a.GetType().GetFields(f).Select(field=>field.Name+"="+field.GetValue(a)))).ToArray() };
