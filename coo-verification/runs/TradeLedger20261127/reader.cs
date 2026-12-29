var n=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
return new {mode=typeof(CavesOfOoo.Rendering.InputHandler).GetField("_inputState",f).GetValue(n).ToString(),trade=n.TradeUI.IsOpen,visible=n.TradeUI.GetComponentsInChildren<UnityEngine.UI.Text>(false).Length,lines=n.AnnouncementUI.VisibleLines.ToArray(),n.AnnouncementUI.PageCount};
