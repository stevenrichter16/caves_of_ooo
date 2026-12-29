const string owner = "Codex.SoddenMountedIntake20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(string.IsNullOrEmpty(root)||root!=SessionState.GetString(owner+"root",""))throw new System.InvalidOperationException("Not the Sodden test");
var i=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var player=i.PlayerEntity; var zone=i.CurrentZone; var cell=zone.GetEntityCell(player);
if(player.ID!="2699"||zone.ZoneID!="Overworld.19.7.0"||cell.X!=40||cell.Y!=12)
    throw new System.InvalidOperationException("Wrong isolated preparation point");
var pack=player.GetPart<CavesOfOoo.Core.InventoryPart>();
var timber=pack.Objects.Single(o=>o.BlueprintName=="SalvagedTimber");
var row=CavesOfOoo.Core.InventorySystem.GetActions(player,timber)
    .Single(a=>a.Command=="PrepareRecipe|make_camp_pump_intake"&&!a.IsDisabled);
if(!CavesOfOoo.Core.InventorySystem.PerformAction(player,timber,row.Command,zone))
    throw new System.InvalidOperationException("Normal recipe failed");
var intake=pack.Objects.Single(o=>o.BlueprintName=="CampPumpIntake");
return new {intake=intake.ID,cost=1,timberSpent=!pack.Objects.Contains(timber),command=row.Command};
