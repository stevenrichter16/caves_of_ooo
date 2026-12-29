const string owner="Codex.CausewayTradeComparison20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(string.IsNullOrEmpty(root)||root!=SessionState.GetString(owner+"root",""))throw new InvalidOperationException("Private run only");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var panel=input.AnnouncementUI;
var doc=panel.Document;
return new { open=panel.IsOpen, title=doc?.Title, sections=doc?.Sections.Select(s=>new {s.Heading,s.Text,s.DetailsOnly}).ToArray(),
    page=panel.CurrentPage,count=panel.PageCount, lines=panel.VisibleLines,footer=panel.FooterText,tick=CavesOfOoo.Core.WorldClock.CurrentTick };
