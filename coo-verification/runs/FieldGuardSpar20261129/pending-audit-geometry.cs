const string owner="Codex.FieldGuardSpar20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(string.IsNullOrEmpty(root)||root!=SessionState.GetString(owner+"root",""))throw new InvalidOperationException("Private run only");
var i=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=i.CurrentZone;var p=i.PlayerEntity;
var screen=zone.GetCell(14,19).Objects.Single(e=>e.ID=="causeway-audit-screen");
var brace=zone.GetCell(14,18).Objects.Single(e=>e.ID=="15194");
var guard=zone.GetCell(15,20).Objects.Single(e=>e.ID=="15195");
var toad=zone.GetCell(13,19).Objects.Single(e=>e.ID=="18104");
var site=brace.GetPart<CavesOfOoo.Core.FieldSitePart>();
var clock=CavesOfOoo.Core.WorldClock.CurrentTick;
if(site.Attacker!=toad||site.Attempted||site.Defense!=guard||toad.GetPart<CavesOfOoo.Core.BrainPart>().Target!=null
    ||zone.GetEntityCell(p)!=zone.GetCell(15,19)||zone.GetCell(14,20).BlocksMovement()||zone.GetCell(15,21).BlocksMovement())
    throw new InvalidOperationException("Expected exact reserved native contact and two clear audit placements.");
if(!zone.MoveEntity(screen,14,20)||!zone.MoveEntity(p,15,21))throw new InvalidOperationException("Audit geometry placement failed.");
if(CavesOfOoo.Core.AIHelpers.HasLineOfSight(zone,13,19,15,21)||!CavesOfOoo.Core.AIHelpers.HasLineOfSight(zone,13,19,15,20)
    ||!CavesOfOoo.Core.AIHelpers.HasLineOfSight(zone,13,19,14,18)||CavesOfOoo.Core.PlacementCheck.Hazard(zone,zone.GetCell(14,19))
    ||CavesOfOoo.Core.WorldClock.CurrentTick!=clock)throw new InvalidOperationException("The expected two-cell contact has different current sight.");
return new { tick=clock,guard=guard.ID,contact=toad.ID,screenFrom="14,19",screenTo="14,20",playerFrom="15,19",playerTo="15,21",
    frame="15,20",toadHome="13,19",clearMidpoint="14,19" };
