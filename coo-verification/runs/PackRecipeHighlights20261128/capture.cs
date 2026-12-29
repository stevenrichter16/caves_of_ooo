const string owner = "Codex.PackRecipeHighlights20261128.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No owned Pack Recipes run");
const string file = "/Users/steven/coo-verification/runs/PackRecipeHighlights20261128/screens/current.png";
UnityEngine.ScreenCapture.CaptureScreenshot(file);
return new { file };
