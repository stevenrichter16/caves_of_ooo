var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var ui = input.DialogueUI;
var card = ui.GetComponentsInChildren<UnityEngine.RectTransform>(false).Single(e => e.name == "DialogueCard");
var canvas = card.GetComponentInParent<UnityEngine.Canvas>();
var world = input.CameraFollow.GetComponent<UnityEngine.Camera>();
UnityEngine.Canvas.ForceUpdateCanvases();
var corners = new UnityEngine.Vector3[4];
card.GetWorldCorners(corners);
var lower = UnityEngine.RectTransformUtility.WorldToScreenPoint(null, corners[0]);
var upper = UnityEngine.RectTransformUtility.WorldToScreenPoint(null, corners[2]);
var center = (lower + upper) / 2f;
return new {
    map = new {world.pixelRect.x, world.pixelRect.y, world.pixelRect.width, world.pixelRect.height},
    display = new {canvas.pixelRect.x,canvas.pixelRect.y,canvas.pixelRect.width,canvas.pixelRect.height},
    card = new {x=lower.x,y=lower.y,width=upper.x-lower.x,height=upper.y-lower.y},
    centerOffset = new {x=center.x-world.pixelRect.center.x,y=center.y-world.pixelRect.center.y},
    cardScale=card.localScale.x,
    revealing=(bool)typeof(CavesOfOoo.Rendering.DialogueUI).GetField("_revealing",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(ui),
    node=CavesOfOoo.Core.ConversationManager.CurrentNode?.ID,
    tick=input.TurnManager.TickCount
};
