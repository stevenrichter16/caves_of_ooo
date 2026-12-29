const string owner="Codex.CinderholdForgeReader20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(string.IsNullOrEmpty(root)||root!=SessionState.GetString(owner+"root",""))throw new InvalidOperationException("Private run only");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var panel=input.AnnouncementUI;
var doc=panel.Document;
var subject = doc?.GetType().GetProperty("Subject", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.GetValue(doc) as CavesOfOoo.Core.Entity;
return new { open=panel.IsOpen, title=doc?.Title, subject=subject?.ID, sections=doc?.Sections.Select(s=>new {s.Heading,s.Text,s.OverviewText,s.DetailsOnly}).ToArray(),
    page=panel.CurrentPage,count=panel.PageCount, lines=panel.VisibleLines,footer=panel.FooterText,tick=CavesOfOoo.Core.WorldClock.CurrentTick };
