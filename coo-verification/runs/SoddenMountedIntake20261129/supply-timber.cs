const string owner = "Codex.SoddenMountedIntake20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(string.IsNullOrEmpty(root)||root!=SessionState.GetString(owner+"root",""))throw new System.InvalidOperationException("Not the Sodden test");
var i=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var player=i.PlayerEntity; var zone=i.CurrentZone; var cell=zone.GetEntityCell(player);
if(player.ID!="2699"||zone.ZoneID!="Overworld.19.7.0"||cell.X!=40||cell.Y!=12)
    throw new System.InvalidOperationException("Wrong isolated staging point");
var pack=player.GetPart<CavesOfOoo.Core.InventoryPart>();
if(pack.Objects.Any(o=>o.BlueprintName=="SalvagedTimber"||o.BlueprintName=="CampPumpIntake"))
    throw new System.InvalidOperationException("Duplicate preparation");
var timber=CavesOfOoo.Core.HarvestablePart.Factory.CreateEntity("SalvagedTimber");
timber.GetPart<CavesOfOoo.Core.StackerPart>().StackCount=1;
if(!pack.AddObject(timber))throw new System.InvalidOperationException("Cannot stage one timber");
return new {timber=timber.ID,units=1};
