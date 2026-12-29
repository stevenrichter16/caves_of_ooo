const string owner="Codex.PeatStillPickup20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(string.IsNullOrEmpty(root)||root!=SessionState.GetString(owner+"root",""))throw new InvalidOperationException("Private run only");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;var actor=input.PlayerEntity;var at=zone.GetEntityCell(actor);
var manager=(CavesOfOoo.Core.OverworldZoneManager)input.ZoneManager;
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
if(manager.WorldSeed!=65||input.TurnManager.TickCount!=5020||zone.ZoneID!="Overworld.17.7.0"
   ||at.X!=41||at.Y!=3||pack.Objects.Any(e=>e.BlueprintName=="CampBox"))
   throw new InvalidOperationException("Unexpected exact Peat Works fork");
var box=manager.Factory.CreateEntity("CampBox");
if(!pack.AddObject(box)||!pack.Objects.Contains(box))throw new InvalidOperationException("One box could not be supplied");
return new{box.ID,box.BlueprintName,tick=input.TurnManager.TickCount};
