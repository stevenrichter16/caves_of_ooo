const string owner="Codex.CausewayMawReaction20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(string.IsNullOrEmpty(root)||root!=SessionState.GetString(owner+"root",""))throw new System.InvalidOperationException("Private run only");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;
var origin=zone.GetCell(13,19).Objects.Single(e=>e.BlueprintName=="MawToad");
var brain=origin.GetPart<CavesOfOoo.Core.BrainPart>();
if(zone.ZoneID!="Overworld.19.7.0"||brain.Target!=null||origin.GetStatValue("Hitpoints")!=22
    ||origin.GetProperty("MireResidentOrigin")!="Overworld.19.7.0/13/19"
    || CavesOfOoo.Core.TurnManager.World.GetProperty("MireResident:Overworld.19.7.0/13/19")!=origin.ID
    ||zone.GetCell(14,19).IsSolid()||CavesOfOoo.Core.PlacementCheck.Hazard(zone,zone.GetCell(14,19)))
    throw new System.InvalidOperationException("The expected original home and dry screen square are required");
var screen=new CavesOfOoo.Core.Entity{ID="causeway-audit-screen",BlueprintName="AuditSightScreen"};
screen.SetTag("Creature");screen.SetTag("Solid");
screen.SetTag(CavesOfOoo.Core.WorldInteractionSystem.WorldMetadataTag);
screen.AddPart(new CavesOfOoo.Core.PhysicsPart {Solid=true,Takeable=false});
if(CavesOfOoo.Core.FactionManager.IsHostile(origin,screen)||!zone.AddEntity(screen,14,19))
    throw new System.InvalidOperationException("Screen could not be placed as a neutral obstacle");
if(CavesOfOoo.Core.AIHelpers.HasLineOfSight(zone,13,19,15,19)||!CavesOfOoo.Core.AIHelpers.HasLineOfSight(zone,13,19,14,18)
    || !CavesOfOoo.Core.AIHelpers.HasLineOfSight(zone,13,19,14,20))
    throw new System.InvalidOperationException("Controlled screen must separate sight without masking bite contact");
return new {screen=screen.ID, pos="14,19", toad=origin.ID, home="13,19", toadSeesPlayerStand=false, toadSeesBrace=true, toadSeesCoverFrame=true};
