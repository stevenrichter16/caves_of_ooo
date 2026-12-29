using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Skills;
using NUnit.Framework;
using UnityEngine;
namespace CavesOfOoo.Tests {
 public class CurrentTravelerProbe {
 [Test] public void WriteIsolatedConversationWalkthrough() {
 var root=Environment.GetEnvironmentVariable("COO_FIX_RUN");
 var factory=new EntityFactory();
 factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath,"Resources/Content/Blueprints/Objects.json")));
 var state=SaveGameService.LoadState(Path.Combine(root,"current-save/Quick.sav.gz"),factory);
 var actor=state.Player;var zone=state.ZoneManager.ActiveZone;var at=zone.GetEntityCell(actor);
 Assert.False(actor.GetPart<KnowledgePart>()?.Knows("morrowfast.nemm.reserve-coil",3)??false);
 foreach(var pair in new[]{("southwest-craftsperson",-1),("north-guard-west",1)}) {
 var n=MorrowfastContent.CreateResident(pair.Item1,factory);
 Assert.True(zone.AddEntity(n,at.X+pair.Item2,at.Y));
 }
 using(var fs=File.Create(Path.Combine(root,"dialogue-fixture.gz")))
 using(var zip=new System.IO.Compression.GZipStream(fs,System.IO.Compression.CompressionMode.Compress)) state.Save(new SaveWriter(zip));
 }
 [Test] public void InspectSavedTraveler() {
 var f=new EntityFactory();f.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath,"Resources/Content/Blueprints/Objects.json")));
 var r=Environment.GetEnvironmentVariable("COO_FIX_RUN");
 var state=SaveGameService.LoadState(Path.Combine(r,"current-save/Quick.sav.gz"),f);
 var a=state.Player; var body=a.GetPart<Body>(); var pack=a.GetPart<InventoryPart>();
 var rows=body.GetParts().Where(b=>b.Equipped!=null).Select(b=>b.GetDisplayName()+" "+b.Equipped.BlueprintName+" "+b.Equipped.GetDisplayName()+" "+b.Equipped.GetPart<MeleeWeaponPart>()?.Attributes+" first="+b.FirstSlotForEquipped);
 File.WriteAllLines(Path.Combine(r,"traveler.txt"),new[]{state.ActiveZoneID,"HP: "+a.GetStatValue("Hitpoints"),"Skill: "+a.GetPart<SkillsPart>()?.GetRank(nameof(LongBlades_Lunge)), "Lookup: "+SkillCombatHelpers.FindEquippedWeaponOfClass(a,"LongBlades")?.ParentEntity?.GetDisplayName(), "Pack: "+string.Join(", ",pack.Objects.Select(i=>i.BlueprintName))}.Concat(rows)); }

 [Test] public void ExistingTravelerEquipsOwnShieldDrinksOneDoseAndContinues() {
 var f=new EntityFactory();f.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath,"Resources/Content/Blueprints/Objects.json")));
 var root=Environment.GetEnvironmentVariable("COO_FIX_RUN");
 var state=SaveGameService.LoadState(Path.Combine(root,"current-save/Quick.sav.gz"),f);
 var actor=state.Player;var zone=state.ZoneManager.ActiveZone;var pack=actor.GetPart<InventoryPart>();
 var buckler=pack.Objects.Single(i=>i.BlueprintName=="Buckler"); var blade=SkillCombatHelpers.FindEquippedWeaponOfClass(actor,"LongBlades");
 Assert.NotNull(blade);Assert.True(InventorySystem.AutoEquip(actor,buckler));
 Assert.AreSame(blade,SkillCombatHelpers.FindEquippedWeaponOfClass(actor,"LongBlades"));
 Assert.True(actor.GetPart<Body>().GetParts().Any(b=>b.Equipped==buckler));
 int units(string id,Entity owner)=>owner.GetPart<InventoryPart>().Objects.Where(i=>i.BlueprintName==id).Sum(i=>i.GetPart<StackerPart>()?.StackCount??1);
 int before=units("HealingTonic",actor), flasks=units("TonicFlask",actor);
 Assert.True(InventorySystem.PerformAction(actor,pack.Objects.First(i=>i.BlueprintName=="HealingTonic"),"ApplyTonic",zone));
 Assert.AreEqual(before-1,units("HealingTonic",actor));Assert.AreEqual(flasks+1,units("TonicFlask",actor));
 var oldFires=zone.GetReadOnlyEntities().Where(i=>i.BlueprintName=="FieldCampfire").ToList();
 Assert.True(oldFires.All(i=>i.GetPart<HearthRestPart>()!=null));
 var at=zone.GetEntityCell(actor);
 var near=Enumerable.Range(0,8).Select(d=>zone.GetCellInDirection(at.X,at.Y,d)).First(c=>c!=null && !c.BlocksMovement() && !c.Occupants.Any(o=>o.HasTag("Creature")));
 var target=f.CreateEntity("SariSnake");Assert.True(zone.AddEntity(target,near.X,near.Y));
 var ability=actor.GetPart<ActivatedAbilitiesPart>().AbilityList.Single(ab=>ab.Command=="CommandLunge"); ability.CooldownRemaining=0;
 Assert.True(actor.GetPart<SkillsPart>().TryRouteSkillCommand("CommandLunge",zone,new System.Random(4),near.X-at.X,near.Y-at.Y));
 string output=Path.Combine(root,"verified-copy.sav.gz");
 using(var fs=File.Create(output)) using(var zip=new System.IO.Compression.GZipStream(fs,System.IO.Compression.CompressionMode.Compress)) state.Save(new SaveWriter(zip));
 var checkedSave=SaveGameService.LoadState(output,f);var saved=checkedSave.Player;
 Assert.AreEqual(state.GameID,checkedSave.GameID);Assert.AreEqual(state.ActiveZoneID,checkedSave.ActiveZoneID);
 Assert.AreEqual(state.TurnManager.TickCount,checkedSave.TurnManager.TickCount);
 Assert.AreEqual(actor.GetStatValue("Hitpoints"),saved.GetStatValue("Hitpoints"));Assert.AreEqual(before-1,units("HealingTonic",saved));
 Assert.AreEqual(flasks+1,units("TonicFlask",saved));Assert.True(saved.GetPart<Body>().GetParts().Any(b=>b.Equipped?.BlueprintName=="Buckler"));
 File.WriteAllText(Path.Combine(root,"verified-traveler.txt"),$"{state.GameID} {state.ActiveZoneID} turn={state.TurnManager.TickCount}; saved fires in active zone={oldFires.Count}; sword+buckler lunge={ability.CooldownRemaining}; old tonics={before}, remaining={units("HealingTonic",saved)}, empty flasks={units("TonicFlask",saved)}, HP after drink={saved.GetStatValue("Hitpoints")}.");
 }
 }}
