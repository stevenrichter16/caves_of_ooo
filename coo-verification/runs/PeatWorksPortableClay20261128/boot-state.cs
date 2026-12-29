var flags=System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var i=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var b=i.GetType().GetField("_bootMenuController",flags).GetValue(i);
var pick=i.GetType().GetField("_buildMenuController",flags).GetValue(i);
return new { boot=b.GetType().GetProperty("IsActive").GetValue(b), picker=pick.GetType().GetProperty("IsOpen").GetValue(pick) };
