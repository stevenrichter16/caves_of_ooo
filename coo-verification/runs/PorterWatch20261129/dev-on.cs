const string owner = "Codex.PorterWatch20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", "")
    || CavesOfOoo.Core.DevMode.Enabled)
    throw new InvalidOperationException("Expected an isolated retail-mode run.");
CavesOfOoo.Core.DevMode.Enabled = true;
return true;
