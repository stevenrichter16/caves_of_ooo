const string owner="Codex.FieldSiteContact20261128.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root==null || root!=SessionState.GetString(owner+"root",""))
    throw new System.InvalidOperationException("Outside the private field-site test");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var player=input.PlayerEntity;
var zone=input.CurrentZone;
var manager=(CavesOfOoo.Core.OverworldZoneManager)input.ZoneManager;
if (zone.ZoneID!="Overworld.2.5.0" || manager.WorldSeed!=65 || input.TurnManager.TickCount!=8460)
    throw new System.InvalidOperationException("Wrong field-site checkpoint");
var box=zone.GetReadOnlyEntities().Single(e=>e.ID=="71584" && e.BlueprintName=="CampBox");
var snake=zone.GetReadOnlyEntities().Single(e=>e.ID=="urqu:-1:s0" && e.BlueprintName=="SariSnake");
var at=zone.GetEntityCell(box);
var anchor=at.Objects.First(e=>e.HasTag("Terrain"));
var container=box.GetPart<CavesOfOoo.Core.ContainerPart>();
if (at.X!=45 || at.Y!=13 || box.HasPart<CavesOfOoo.Core.FieldSitePart>() || container.Contents.Count>1 || container.Contents.Any(e=>e.BlueprintName!="LakePerch"))
    throw new System.InvalidOperationException("Box is not the empty original");
if (zone.GetEntityCell(player)!=zone.GetCell(47,19) && !CavesOfOoo.Core.MovementSystem.TryMoveTo(player,zone,47,19))
    throw new System.InvalidOperationException("Cannot stage player on the dry observation cell");
var brain=snake.GetPart<CavesOfOoo.Core.BrainPart>();
brain.Target=null;
brain.RestoreGoalsForLoad(new System.Collections.Generic.List<CavesOfOoo.Core.GoalHandler> { new CavesOfOoo.Core.BoredGoal() });
var perch=container.Contents.SingleOrDefault();
if (perch == null) { perch=manager.Factory.CreateEntity("LakePerch"); if (!container.AddItem(perch)) throw new System.InvalidOperationException("Cannot stage one fish"); }
var defense=manager.Factory.CreateEntity("CampBench");
var placement=CavesOfOoo.Core.PlacementCheck.Evaluate(manager,zone,43,13,CavesOfOoo.Core.PackableFixtureRegistry.Get("camp-bench").Spec,defense);
if (!placement.Ok) throw new System.InvalidOperationException("Response cell refused: "+string.Join(",",placement.Reasons));
defense.AddPart(new CavesOfOoo.Core.InstallablePart {Mode=CavesOfOoo.Core.InstallablePart.Portable,State=CavesOfOoo.Core.InstallablePart.Installed});
defense.GetPart<CavesOfOoo.Core.PackableFixturePart>().SetTick=input.TurnManager.TickCount;
defense.GetPart<CavesOfOoo.Core.PhysicsPart>().Takeable=false;
defense.Tags["Owned"]="true";
defense.AddPart(new CavesOfOoo.Core.InstallationMarkerPart { Origin="Player", InstallationId="player:"+defense.ID, RetainZone=true });
if(!zone.AddEntity(defense,43,13)) throw new System.InvalidOperationException("Cannot stage one response");
box.AddPart(new CavesOfOoo.Core.FieldSitePart {
  SiteOwner=player, GroundAnchor=anchor, Defense=defense, Attacker=snake, AttackerID=snake.ID,
  InstallationID=box.GetPart<CavesOfOoo.Core.InstallationMarkerPart>().InstallationId, SetTick=box.GetPart<CavesOfOoo.Core.PackableFixturePart>().SetTick
});
defense.AddPart(new CavesOfOoo.Core.FieldSiteDefensePart { Site=box, Strength=5 });
snake.AddPart(new CavesOfOoo.Core.FieldSiteAttackerPart { Site=box });
return new { box=box.ID, defense=defense.ID, perch=perch.ID, snake=snake.ID,
    where=zone.GetEntityPosition(player).ToString(), snakeAt=zone.GetEntityPosition(snake).ToString(),
    tick=input.TurnManager.TickCount };
