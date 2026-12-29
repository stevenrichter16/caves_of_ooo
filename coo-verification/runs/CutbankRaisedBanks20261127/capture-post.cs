var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
if (!EditorApplication.isPlaying || input == null || input.PlayerEntity == null) throw new System.InvalidOperationException("No active game");
UnityEngine.ScreenCapture.CaptureScreenshot("/Users/steven/coo-verification/runs/CutbankRaisedBanks20261127/reader-screens/02-north-post.png");
return new { width = UnityEngine.Screen.width, height = UnityEngine.Screen.height };
