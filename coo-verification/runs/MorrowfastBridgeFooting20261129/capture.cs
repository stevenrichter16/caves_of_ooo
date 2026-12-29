const string owner = "Codex.MorrowfastBridgeFooting20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No owned west-bank produce run");
const string file = "/Users/steven/coo-verification/runs/MorrowfastBridgeFooting20261129/screens/current.png";
UnityEngine.ScreenCapture.CaptureScreenshot(file);
return new { file };
