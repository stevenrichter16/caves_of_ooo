var native=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
if(native.TradeUI==null||!native.TradeUI.IsOpen||!native.TradeUI.IsDealMode)throw new System.InvalidOperationException("Shop is not visible");
ScreenCapture.CaptureScreenshot("/Users/steven/coo-verification/runs/TradeLedger20261127/screens/03-counted-offer.png");
return new {width=Screen.width,height=Screen.height};
