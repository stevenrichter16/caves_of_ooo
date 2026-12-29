const string owner = "Codex.CampBoxHearthLayout20261128.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No owned Grovelands red detox run");
const string file = "/Users/steven/coo-verification/runs/ScraperReach20261128/screens/current.png";
UnityEngine.ScreenCapture.CaptureScreenshot(file);
return new { file };
