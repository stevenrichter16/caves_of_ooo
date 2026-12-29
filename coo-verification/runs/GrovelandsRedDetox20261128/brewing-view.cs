const string owner = "Codex.GrovelandsRedDetox20261128.";
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
if (!EditorApplication.isPlaying || CavesOfOoo.Core.SaveGameService.SaveRootOverride != SessionState.GetString(owner + "root", "") || input?.PlayerEntity == null)
    throw new InvalidOperationException("No owned live player");
var ui = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InventoryUI>();
var binding = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var type = ui.GetType();
var rows = (System.Collections.IEnumerable)type.GetField("_craftRows", binding).GetValue(ui);
var result = new System.Collections.Generic.List<object>();
foreach (object row in rows)
{
    var rt = row.GetType();
    var action = (CavesOfOoo.Core.InventoryAction)rt.GetField("RecipeAction", binding).GetValue(row);
    var item = (CavesOfOoo.Core.Entity)rt.GetField("Item", binding).GetValue(row);
    result.Add(new { label = rt.GetField("Text", binding).GetValue(row), header = (bool)rt.GetField("IsHeader", binding).GetValue(row),
        item = item?.BlueprintName, id = item?.ID, command = action?.Command, blocked = action?.DisabledReason,
        disabled = action?.IsDisabled, highlights = action?.RecipeHighlights, name = action?.Name, output = action?.RecipeResult });
}
var player = input.PlayerEntity;
var preview = (CavesOfOoo.Core.BrewPreview)type.GetField("_brewPreview", binding).GetValue(ui);
return new { panel = type.GetField("_panel", binding).GetValue(ui), subtab = type.GetField("_craftingMode", binding).GetValue(ui).ToString(),
    labels = ((System.Collections.Generic.List<CavesOfOoo.Rendering.SkillScreenText>)type.GetField("_ledgerLabels", binding).GetValue(ui)).Where(label => label.gameObject.activeSelf).Select(label => label.Content).ToArray(),
    cursor = type.GetField("_craftCursorIndex", binding).GetValue(ui), rows = result, tick = input.TurnManager.TickCount,
    preview = new { preview.IsValid, preview.DisplayName, preview.Properties, preview.Reason },
    items = player.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Select(o => new { bp = o.BlueprintName, id = o.ID,
        name = o.GetDisplayName(), count = o.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1 }).ToArray() };
