var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var labels = input.TradeUI.GetComponentsInChildren<UnityEngine.UI.Text>(false)
    .Where(e => e.isActiveAndEnabled && !string.IsNullOrWhiteSpace(e.text)).Select(e => e.text).ToArray();
return new { labels, tick = input.TurnManager.TickCount, chatOpen = input.DialogueUI.IsOpen,
    chatCanvasActive = input.DialogueUI.GetComponentsInChildren<UnityEngine.Canvas>(false).Any(e => e.name == "ConversationLedger") };
