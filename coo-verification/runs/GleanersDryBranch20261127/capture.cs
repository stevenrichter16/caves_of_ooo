const string owner = "Codex.GleanersDryBranch20261127.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No owned Lampvein run");
const string file = "/Users/steven/coo-verification/runs/GleanersDryBranch20261127/screens/current.png";
UnityEngine.ScreenCapture.CaptureScreenshot(file);
return new { file };
