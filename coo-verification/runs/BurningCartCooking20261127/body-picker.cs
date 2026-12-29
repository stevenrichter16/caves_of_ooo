var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var ui = input.InventoryUI;
var f = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
var popup = ui.GetType().GetField("_itemActionPopup", f).GetValue(ui);
if (popup == null) return null;
var body = popup.GetType();
var parts = body.GetField("BodyParts", f).GetValue(popup) as System.Collections.IEnumerable;
if (parts == null) return null;
return new { cursor = body.GetField("BodyPartCursor", f).GetValue(popup),
    slots = parts.Cast<CavesOfOoo.Core.Anatomy.BodyPart>().Select(p => new {p.Name, held = p.Equipped?.BlueprintName}).ToArray() };