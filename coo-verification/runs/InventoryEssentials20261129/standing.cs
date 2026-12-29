const string owner="Codex.InventoryEssentials20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(root==null || root!=SessionState.GetString(owner+"root","") || !EditorApplication.isPlaying) throw new InvalidOperationException("Wrong Perch playtest");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;
var zone=input.CurrentZone;
var cell=zone.GetEntityCell(actor);
var focus=typeof(CavesOfOoo.Rendering.InputHandler).GetField("_worldCursorState",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(input);
const System.Reflection.BindingFlags members=System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
return new { zone=zone.ZoneID, x=cell.X,y=cell.Y, tick=input.TurnManager.TickCount, hp=actor.GetStatValue("Hitpoints"),
  pools=cell.Occupants.Count(e=>e.HasPart<CavesOfOoo.Core.LiquidPoolPart>()), blocks=cell.BlocksMovement(actor), effect=actor.GetPart<CavesOfOoo.Core.StatusEffectsPart>()?.GetAllEffects().Select(e=>e.GetType().Name).ToArray(),
  lookX=focus.GetType().GetProperty("X",members)?.GetValue(focus), lookY=focus.GetType().GetProperty("Y",members)?.GetValue(focus) };
