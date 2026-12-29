var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var snap=(CavesOfOoo.Core.LookSnapshot)input.ZoneRenderer.GetType().GetField("_currentLookSnapshot",f).GetValue(input.ZoneRenderer);
return new {x=snap.X,y=snap.Y,snap.Header,snap.Summary,snap.DetailLines,id=snap.PrimaryEntity?.ID,bp=snap.PrimaryEntity?.BlueprintName,visible=snap.Cell.IsVisible};
