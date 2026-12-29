const string owner = "Codex.InventoryEssentials20261129.";
if (!EditorApplication.isPlaying || CavesOfOoo.Core.SaveGameService.SaveRootOverride != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Private run only");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
return new { tick=CavesOfOoo.Core.WorldClock.CurrentTick, open=input.InventoryUI.IsOpen,
    labels=input.InventoryUI.GetComponentsInChildren<CavesOfOoo.Rendering.SkillScreenText>(false).Select(t=>t.Content).ToArray() };
