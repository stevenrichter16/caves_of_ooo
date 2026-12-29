var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
if (!EditorApplication.isPlaying || input == null || input.PlayerEntity == null) throw new System.InvalidOperationException("No active game");
UnityEngine.ScreenCapture.CaptureScreenshot("/Users/steven/coo-verification/runs/GasSourceContinue20261127/screens/02-reloaded-poison-tick.png");
return new { width = UnityEngine.Screen.width, height = UnityEngine.Screen.height };
