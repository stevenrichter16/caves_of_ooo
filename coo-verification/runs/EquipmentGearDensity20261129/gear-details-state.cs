const string owner = "Codex.EquipmentGearDensity20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Observe only the owned private equipment screen.");

var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor = input?.PlayerEntity;
var ui = input?.InventoryUI;
if (input?.CurrentZone?.ZoneID != "Overworld.17.7.0" || actor?.ID != "2699" || ui?.IsOpen != true)
    throw new InvalidOperationException("Continue the exact Peat Works checkpoint and open Equipment.");

var fields = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
Func<string, object> read = name => ui.GetType().GetField(name, fields).GetValue(ui);
var selected = read("_equipmentGearItem") as CavesOfOoo.Core.Entity;
var content = (UnityEngine.RectTransform)read("_ledgerContent");
var bounds = (UnityEngine.Rect)ui.GetType().GetField("GearBounds",
    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
if ((int)read("_panel") != 0 || !(bool)read("_equipmentGearFocus") || selected == null
    || read("_equipPopup") != null || read("_displaceConfirm") != null)
    throw new InvalidOperationException("Select an available item without opening a choice modal.");

UnityEngine.Canvas.ForceUpdateCanvases();
var labels = content.GetComponentsInChildren<CavesOfOoo.Rendering.SkillScreenText>(false)
    .Where(label => label.isActiveAndEnabled && !string.IsNullOrWhiteSpace(label.Content))
    .Select(label =>
    {
        var rect = UnityEngine.RectTransformUtility.CalculateRelativeRectTransformBounds(content, label.rectTransform);
        float x = rect.min.x - content.rect.xMin;
        float y = content.rect.yMax - rect.max.y;
        return new { label.Content, x, y, width = rect.size.x, height = rect.size.y };
    }).Where(label => label.x >= bounds.xMin && label.x < bounds.xMax && label.y >= bounds.yMin && label.y < bounds.yMax).ToArray();
return new
{
    tick = input.TurnManager.TickCount,
    zone = input.CurrentZone.ZoneID,
    selected = selected.ID,
    blueprint = selected.BlueprintName,
    fitsOnly = (bool)read("_equipmentFitsOnly"),
    labels
};
