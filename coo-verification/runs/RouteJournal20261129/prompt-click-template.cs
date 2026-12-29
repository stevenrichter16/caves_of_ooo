const string owner = "Codex.RouteJournal20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Expected the private route naming run.");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var announcement = input.AnnouncementUI;
string button = BUTTON;
var label = announcement.GetComponentsInChildren<UnityEngine.UI.Text>(false).Single(t => t.text == button);
var point = RectTransformUtility.WorldToScreenPoint(null, label.rectTransform.TransformPoint(label.rectTransform.rect.center));
const string mouseName = "RouteJournal20261129Mouse";
var mouse = UnityEngine.InputSystem.InputSystem.devices.OfType<UnityEngine.InputSystem.Mouse>().SingleOrDefault(m => m.name == mouseName);
if (mouse == null)
{
    SessionState.SetInt(owner + "originalMouse", UnityEngine.InputSystem.Mouse.current?.deviceId ?? -1);
    mouse = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>(mouseName);
}
int phase = 0;
System.Action next = null;
next = () => {
    if (UnityEngine.InputSystem.LowLevel.InputState.currentUpdateType != UnityEngine.InputSystem.LowLevel.InputUpdateType.Dynamic) return;
    mouse.MakeCurrent();
    var state = new UnityEngine.InputSystem.LowLevel.MouseState { position = point };
    if (phase == 0) state = state.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left);
    UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, state);
    if (++phase == 2) UnityEngine.InputSystem.InputSystem.onBeforeUpdate -= next;
};
UnityEngine.InputSystem.InputSystem.onBeforeUpdate += next;
return new { button, point.x, point.y, footer = announcement.FooterText };
