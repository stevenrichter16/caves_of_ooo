const string owner = "Codex.DialogueLedgerPopup20261128.";
const string directory = "/Users/steven/coo-verification/runs/DialogueLedgerPopup20261128/frames-conversation-popup-playtest";
const int fps = 12;
const int frames = 264;
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", "") || SessionState.GetBool(owner + "rec", false))
    throw new InvalidOperationException("No available owned gameplay session");
if (!System.IO.Directory.Exists(directory)) throw new InvalidOperationException("Missing frame directory");
int index = 0;
double next = EditorApplication.timeSinceStartup;
int lastFrame = -1;
SessionState.SetBool(owner + "rec", true);
EditorApplication.CallbackFunction onUpdate = null;
onUpdate = () => {
    if (!EditorApplication.isPlaying || index == frames)
    {
        EditorApplication.update -= onUpdate;
        SessionState.SetBool(owner + "rec", false);
        return;
    }
    double now = EditorApplication.timeSinceStartup;
    if (now < next || UnityEngine.Time.frameCount == lastFrame) return;
    next += 1.0 / fps;
    lastFrame = UnityEngine.Time.frameCount;
    var file = System.IO.Path.Combine(directory, "frame-" + index.ToString("D4") + ".png");
    UnityEngine.ScreenCapture.CaptureScreenshot(file);
    index++;
};
EditorApplication.update += onUpdate;
return new { directory, frames, fps, width = Screen.width, height = Screen.height };
