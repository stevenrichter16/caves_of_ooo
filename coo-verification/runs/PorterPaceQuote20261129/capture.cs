const string owner = "Codex.PorterPaceQuote20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No owned Porter shallow footing supply run");
const string file = "/Users/steven/coo-verification/runs/PorterPaceQuote20261129/screens/current.png";
UnityEngine.ScreenCapture.CaptureScreenshot(file);
return new { file };
