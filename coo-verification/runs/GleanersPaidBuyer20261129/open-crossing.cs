const string owner="Codex.GleanersPaidBuyer20261129.";
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(!EditorApplication.isPlaying || root==null || root!=SessionState.GetString(owner+"root","") || input?.TurnManager?.TickCount!=1070 || input?.CurrentZone?.ZoneID!="Overworld.11.10.0")
    throw new InvalidOperationException("Only the matched private booked branch may change the crossing");
var z=input.CurrentZone;
var wall=z.GetReadOnlyEntities().Single(e=>e.ID=="2692" && e.GetProperty(CavesOfOoo.Core.GleanersDistrict.RoleKey)=="crossing");
var position=z.GetEntityCell(wall);
if(position==null || position.X!=28 || position.Y!=17 || !z.RemoveEntity(wall)) throw new InvalidOperationException("The exact crossing geometry did not match");
return new { wall=wall.ID,x=position.X,y=position.Y,tick=input.TurnManager.TickCount,nowPasses=position.IsPassable() };
