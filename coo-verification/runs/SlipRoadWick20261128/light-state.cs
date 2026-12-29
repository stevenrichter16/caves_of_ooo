const string prefix = "Codex.SlipRoadWick20261128.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(prefix + "root", "")) throw new InvalidOperationException("No isolated road trial.");
var handler = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = handler.CurrentZone;
var at = zone.GetEntityCell(handler.PlayerEntity);
var light = new CavesOfOoo.Core.LightMap();
light.Compute(zone);
return new { light.AmbientLevel, x=at.X, y=at.Y, who=light.GetBrightness(at.X,at.Y), west=light.GetBrightness(at.X-2, at.Y+1), south=light.GetBrightness(at.X,at.Y+3), east=light.GetBrightness(at.X+2,at.Y), far=light.GetBrightness(at.X-8,at.Y+6) };
