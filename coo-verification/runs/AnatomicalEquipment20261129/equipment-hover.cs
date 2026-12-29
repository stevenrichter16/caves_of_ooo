const string owner = "Codex.AnatomicalEquipment20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Expected the owned private equipment screen.");
var ui = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>().InventoryUI;
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
Func<object, string, object> read = (source, name) => source.GetType().GetField(name, flags).GetValue(source);
if (!ui.IsOpen || (int)read(ui, "_panel") != 0 || (bool)read(ui, "_equipmentGearFocus")
    || read(ui, "_equipPopup") != null || read(ui, "_displaceConfirm") != null)
    throw new InvalidOperationException("The equipment tab must have body focus, without a modal.");

var gear = ((System.Collections.IEnumerable)read(ui, "_equipmentGear")).Cast<object>().ToArray();
int index = Enumerable.Range(0, gear.Length).Single(i =>
    (read(gear[i], "Item2") as CavesOfOoo.Core.Entity)?.BlueprintName == "Torch");
var torch = (CavesOfOoo.Core.Entity)read(gear[index], "Item2");
var hits = ((System.Collections.IEnumerable)read(ui, "_ledgerHits")).Cast<object>();
var row = hits.Single(hit => read(hit, "Kind").ToString() == "EquipmentGear" && (int)read(hit, "Index") == index);
var rowBounds = (UnityEngine.Rect)read(row, "Bounds");
var gearBounds = (UnityEngine.Rect)ui.GetType().GetField("GearBounds",
    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
if (!gearBounds.Contains(rowBounds.center))
    throw new InvalidOperationException("A retained Torch row must be visible inside the equipment gear pane.");

var content = (UnityEngine.RectTransform)read(ui, "_ledgerContent");
var canvas = (UnityEngine.Canvas)read(ui, "_ledgerCanvas");
UnityEngine.Canvas.ForceUpdateCanvases();
Func<UnityEngine.Vector2, UnityEngine.Vector2> point = ledger => UnityEngine.RectTransformUtility.WorldToScreenPoint(
    canvas.worldCamera, content.TransformPoint(new UnityEngine.Vector3(content.rect.xMin + ledger.x,
        content.rect.yMax - ledger.y, 0)));
var outside = point(new UnityEngine.Vector2(gearBounds.xMin - 8, rowBounds.center.y));
var inside = point(rowBounds.center);

const string mouseName = "AnatomicalEquipment20261129Mouse";
var mouse = UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Mouse>()
    .SingleOrDefault(device => device.name == mouseName);
if (mouse == null)
{
    SessionState.SetInt(owner + "originalMouse", UnityEngine.InputSystem.Mouse.current?.deviceId ?? -1);
    mouse = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>(mouseName);
}
int phase = 0;
Action next = null;
next = () =>
{
    if (UnityEngine.InputSystem.LowLevel.InputState.currentUpdateType != UnityEngine.InputSystem.LowLevel.InputUpdateType.Dynamic) return;
    mouse.MakeCurrent();
    UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,
        new UnityEngine.InputSystem.LowLevel.MouseState { position = phase == 0 ? outside : inside });
    if (++phase == 2) UnityEngine.InputSystem.InputSystem.onBeforeUpdate -= next;
};
UnityEngine.InputSystem.InputSystem.onBeforeUpdate += next;
return new
{
    torch = torch.ID,
    index,
    from = new[] { outside.x, outside.y },
    to = new[] { inside.x, inside.y },
    buttonPressed = false
};
