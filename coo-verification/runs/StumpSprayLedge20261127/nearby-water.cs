const string owner="Codex.StumpSprayLedge20261127.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(root==null || root!=SessionState.GetString(owner+"root","") || !EditorApplication.isPlaying) throw new InvalidOperationException("Wrong Stump playtest");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;
var zone=input.CurrentZone;
var at=zone.GetEntityCell(actor);
var pools = zone.GetReadOnlyEntities().Where(entity=>entity.BlueprintName=="SprayPool" && zone.GetEntityCell(entity)?.IsVisible==true
    && Math.Max(Math.Abs(zone.GetEntityCell(entity).X-at.X),Math.Abs(zone.GetEntityCell(entity).Y-at.Y))<=1)
    .Select(entity=>new { entity.ID, x=zone.GetEntityCell(entity).X, y=zone.GetEntityCell(entity).Y, volume=entity.GetPart<CavesOfOoo.Core.LiquidPoolPart>().Volume }).ToArray();
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
return new { zone=zone.ZoneID, at.X,at.Y,tick=input.TurnManager.TickCount,hp=actor.GetStatValue("Hitpoints"),waterUnderfoot=at.Objects.Any(entity=>entity.HasPart<CavesOfOoo.Core.LiquidPoolPart>()),pools,flasks=pack.Objects.Where(entity=>entity.GetPart<CavesOfOoo.Core.LiquidVesselPart>()!=null)
    .Select(entity=>new {entity.ID,entity.BlueprintName,entity.GetPart<CavesOfOoo.Core.LiquidVesselPart>().Volume,entity.GetPart<CavesOfOoo.Core.LiquidVesselPart>().LiquidId}).ToArray() };
