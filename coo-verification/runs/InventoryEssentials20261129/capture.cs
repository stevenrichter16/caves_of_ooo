const string owner = "Codex.InventoryEssentials20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No owned Perch run");
const string file = "/Users/steven/coo-verification/runs/InventoryEssentials20261129/screens/current.png";
UnityEngine.ScreenCapture.CaptureScreenshot(file);
return new { file };
