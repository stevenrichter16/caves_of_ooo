const string owner = "Codex.FieldToolExamine20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No owned Stump layout run");
const string file = "/Users/steven/coo-verification/runs/FieldToolExamine20261129/screens/current.png";
UnityEngine.ScreenCapture.CaptureScreenshot(file);
return new { file };
