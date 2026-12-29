var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var ui=input.AnnouncementUI;
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var subject=ui.Document==null?null:(CavesOfOoo.Core.Entity)ui.Document.GetType().GetProperty("Subject",f).GetValue(ui.Document,null);
return new {open=ui.IsOpen,title=ui.Document?.Title,blueprint=ui.Document?.BlueprintName,owner=subject?.ID,lines=ui.VisibleLines};
