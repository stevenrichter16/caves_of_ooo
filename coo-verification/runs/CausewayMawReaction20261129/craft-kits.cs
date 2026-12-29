const string owner="Codex.CausewayMawReaction20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(string.IsNullOrEmpty(root)||root!=SessionState.GetString(owner+"root",""))throw new System.InvalidOperationException("Private run only");
var i=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var p=i.PlayerEntity;var z=i.CurrentZone;var c=z.GetEntityCell(p);
if(p.ID!="2699"||z.ZoneID!="Overworld.17.7.0"||c.X!=28||c.Y!=15)
    throw new System.InvalidOperationException("Expected the earned salvage location");
var pack=p.GetPart<CavesOfOoo.Core.InventoryPart>();
var timber=pack.Objects.Single(e=>e.BlueprintName=="SalvagedTimber");
string original=timber.ID;
if(timber.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount!=4)throw new System.InvalidOperationException("Exactly four earned timbers needed");
foreach(string cmd in new []{"PrepareRecipe|make_camp_pump_intake","PrepareRecipe|make_camp_guard"}){
 var row=CavesOfOoo.Core.InventorySystem.GetActions(p,timber).Single(r=>r.Command==cmd&&!r.IsDisabled);
 if(!CavesOfOoo.Core.InventorySystem.PerformAction(p,timber,row.Command,z))throw new System.InvalidOperationException(cmd);
}
return new {timber=original,spent=!pack.Objects.Contains(timber),brace=pack.Objects.Single(e=>e.BlueprintName=="CampPumpIntake").ID,
    guard=pack.Objects.Single(e=>e.BlueprintName=="CampGuard").ID};
