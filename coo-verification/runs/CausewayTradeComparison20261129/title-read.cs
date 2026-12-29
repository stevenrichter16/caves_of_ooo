const string owner="Codex.CausewayTradeComparison20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(!EditorApplication.isPlaying || root==null || root!=SessionState.GetString(owner+"root",""))throw new InvalidOperationException("Not the isolated Gleaners title");
var i=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var b=i.GetType().GetField("_bootMenuController",flags).GetValue(i);
return new { boot=b.GetType().GetProperty("IsActive").GetValue(b), i.PlayerEntity?.ID, zone=i.CurrentZone?.ZoneID,
  logs=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(12).Select(e=>e.Text).ToArray() };
