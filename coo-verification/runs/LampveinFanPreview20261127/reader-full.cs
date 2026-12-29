var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var ui=input.AnnouncementUI;
return new {open=ui.IsOpen,title=ui.Document?.Title,blueprint=ui.Document?.BlueprintName,lines=ui.VisibleLines,sections=ui.Document?.Sections.Select(section=>new{section.Heading,section.Text}).ToArray()};
