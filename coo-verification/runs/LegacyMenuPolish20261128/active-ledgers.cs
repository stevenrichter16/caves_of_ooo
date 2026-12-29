const string owner="Codex.LegacyMenuPolish20261128.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root==null || root != SessionState.GetString(owner+"root",""))
    throw new InvalidOperationException("No owned menu trial");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var mode=input.GetType().GetField("_inputState",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(input).ToString();
var canvases=UnityEngine.Object.FindObjectsByType<UnityEngine.Canvas>(UnityEngine.FindObjectsInactive.Exclude,UnityEngine.FindObjectsSortMode.None)
   .Where(c=>c.name.IndexOf("Ledger",StringComparison.OrdinalIgnoreCase)>=0).Select(c=>new{
       c.name, c.sortingOrder,
       labels=c.GetComponentsInChildren<UnityEngine.UI.Text>(false).Select(t=>t.text)
            .Where(t=>!string.IsNullOrWhiteSpace(t)).ToArray()
   }).ToArray();
return new {mode,tick=input?.TurnManager?.TickCount,hp=input?.PlayerEntity?.GetStatValue("Hitpoints"),canvases,
    selected=input.WorldActionMenuUI.HighlightedAction?.Command };
