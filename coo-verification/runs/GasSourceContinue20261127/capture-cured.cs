var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
if (!EditorApplication.isPlaying || input == null || input.PlayerEntity == null) throw new System.InvalidOperationException("No active game");
UnityEngine.ScreenCapture.CaptureScreenshot("/Users/steven/coo-verification/runs/GasSourceContinue20261127/screens/03-pad-after-reload.png");
return new { width = UnityEngine.Screen.width, height = UnityEngine.Screen.height };
