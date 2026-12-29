const string owner="Codex.PeatWorksBuyerRoute20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(string.IsNullOrEmpty(root)||root!=SessionState.GetString(owner+"root",""))throw new InvalidOperationException("Private run only");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var panel=input.AnnouncementUI;
return new {panel.IsOpen, title=panel.Document?.Title, lines=panel.VisibleLines, tick=CavesOfOoo.Core.WorldClock.CurrentTick};
