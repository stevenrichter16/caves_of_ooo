const string owner = "Codex.HotbarReadablePack20261128.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("UI observation requires the isolated playtest.");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var player = input.PlayerEntity;
var f = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var packs = input.InventoryUI;
var bar = input.ZoneRenderer.transform.Find("GameplayHotbarLedger");
var paneLabels = packs.GetComponentsInChildren<CavesOfOoo.Rendering.SkillScreenText>(true).Where(label => label.isActiveAndEnabled).Select(label => label.Content).ToArray();
var rowCount = packs.GetType().GetField("_denseRows",f).GetValue(packs) as System.Collections.ICollection;
var barCards = bar == null ? Array.Empty<string>() : bar.GetComponentsInChildren<UnityEngine.UI.Text>(true).Where(t => t.gameObject.activeInHierarchy).Select(t => t.text).ToArray();
return new { zone = zone?.ZoneID, x = zone?.GetEntityCell(player)?.X, y = zone?.GetEntityCell(player)?.Y,
    hp = player?.GetStatValue("Hitpoints"), tick = input.TurnManager.TickCount,
    mode = typeof(CavesOfOoo.Rendering.InputHandler).GetField("_inputState",f).GetValue(input).ToString(),
    pack = packs.IsOpen, panel = packs.GetType().GetField("_panel",f).GetValue(packs), rows = rowCount?.Count, paneLabels, barCards, barActive = bar != null && bar.gameObject.activeInHierarchy };
