const string owner = "Codex.PeatWorksSupply20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No owned Peat Works supply run");
const string file = "/Users/steven/coo-verification/runs/PeatWorksSupply20261129/screens/current.png";
UnityEngine.ScreenCapture.CaptureScreenshot(file);
return new { file };
