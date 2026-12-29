const string owner = "Codex.FarmerUsableWater20261128.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No owned Farmer water run");
const string file = "/Users/steven/coo-verification/runs/FarmerUsableWater20261128/screens/current.png";
UnityEngine.ScreenCapture.CaptureScreenshot(file);
return new { file };
