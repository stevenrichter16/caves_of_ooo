var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var panel=input.AnnouncementUI;
var doc=panel.Document;
return new { title=doc.Title, sections=doc.Sections.Select(s=>new {s.Heading,s.Text}).ToArray(),
    page=panel.CurrentPage,count=panel.PageCount, lines=panel.VisibleLines };
