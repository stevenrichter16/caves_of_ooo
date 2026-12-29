var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var ui = input.DialogueUI;
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var canvas = ui.GetComponentsInChildren<UnityEngine.Canvas>(false).SingleOrDefault(e => e.name == "ConversationLedger");
var card = ui.GetComponentsInChildren<UnityEngine.RectTransform>(false).SingleOrDefault(e => e.name == "DialogueCard");
UnityEngine.Canvas.ForceUpdateCanvases();
var labels = ui.GetComponentsInChildren<UnityEngine.UI.Text>(false)
    .Where(e => e.isActiveAndEnabled && !string.IsNullOrWhiteSpace(e.text))
    .Select(e => new {e.text, font = e.font?.name, e.fontSize, e.preferredWidth, width = e.rectTransform.rect.width,
                      e.preferredHeight, height = e.rectTransform.rect.height}).ToArray();
var portrait = ui.GetComponentsInChildren<UnityEngine.UI.RawImage>(false).SingleOrDefault(e => e.name == "DialoguePortrait");
return new {open = ui.IsOpen, revealing=(bool)typeof(CavesOfOoo.Rendering.DialogueUI).GetField("_revealing",flags).GetValue(ui), ledger = canvas != null, mode = canvas?.renderMode.ToString(), portrait = portrait?.texture?.name,
    card = card == null ? null : new {card.rect.width, card.rect.height},
    screen = new { UnityEngine.Screen.width, UnityEngine.Screen.height }, labels,
    phase = typeof(CavesOfOoo.Rendering.InputHandler).GetField("_inputState", flags).GetValue(input).ToString(),
    node = CavesOfOoo.Core.ConversationManager.CurrentNode?.ID,
    tick = input.TurnManager.TickCount};
