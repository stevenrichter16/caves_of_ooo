const string owner="Codex.FieldPickupDraft20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(string.IsNullOrEmpty(root)||root!=SessionState.GetString(owner+"root",""))throw new InvalidOperationException("Private run only");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;var actor=input.PlayerEntity;var at=zone.GetEntityCell(actor);
var manager=(CavesOfOoo.Core.OverworldZoneManager)input.ZoneManager;
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
if(manager.WorldSeed!=65||input.TurnManager.TickCount!=5620||zone.ZoneID!="Overworld.19.7.0"
   ||at.X!=15||at.Y!=19||pack.Objects.Any(e=>e.BlueprintName=="CampBox"))
   throw new InvalidOperationException("Unexpected exact Causeway fork");
var box=manager.Factory.CreateEntity("CampBox");
if(!pack.AddObject(box)||!pack.Objects.Contains(box))throw new InvalidOperationException("One box could not be supplied");
return new{box.ID,box.BlueprintName,tick=input.TurnManager.TickCount};
