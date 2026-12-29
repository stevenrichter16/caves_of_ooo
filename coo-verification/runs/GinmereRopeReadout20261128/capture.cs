const string owner = "Codex.GinmereRopeReadout20261128.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No owned Wellmeet shade run");
const string file = "/Users/steven/coo-verification/runs/GinmereRopeReadout20261128/screens/current.png";
UnityEngine.ScreenCapture.CaptureScreenshot(file);
return new { file };
