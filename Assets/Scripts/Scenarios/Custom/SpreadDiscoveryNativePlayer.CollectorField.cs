using System;
using System.Collections;
using System.Linq;
using System.IO;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        string _collectorFieldArm;
        bool CollectorFieldRun => !string.IsNullOrEmpty(_collectorFieldArm);
        const string CollectorFieldIntent = "Travel from the original earned Hurler save and test an intervention at the living collector with the traveler's actual supplies.";
        const string CollectorFieldLimits = "A guided keyboard trip with known geography. The three archived builds share a common decision and stock. Wildlife rolls, identities of later-generated actors, and the opportunity to intervene can differ.";
        bool _collectorCompared;
        string[] CollectorFieldChecks
        {
            get
            {
                string trial=_collectorFieldArm=="driving" || _collectorFieldArm=="cudgel" ? "collector_"+_collectorFieldArm+"_trial"
                    : "collector_"+_collectorFieldArm+"_medicine_trial";
                var checks=new[]{"ordinary_start","collector_earned_departure","collector_west_entry","collector_original_job",trial,"collector_field_restored"};
                return _collectorCompared ? checks.Concat(new[]{"collector_control_start",
                    _collectorFieldArm=="driving" ? "collector_cudgel_trial" : "collector_same_wound_broad_medicine_trial","collector_control_restored"}).ToArray() : checks;
            }
        }
        bool CollectorFieldEvidence => HasYardCapture("collector-field-arrival") && HasYardCapture("collector-field-outcome") && HasYardCapture("collector-field-restored")
            && (!_collectorCompared || HasYardCapture("collector-control-outcome") && HasYardCapture("collector-control-restored"));

        IEnumerator CollectorFieldJourney()
        {
            bool driving=_collectorFieldArm=="driving", focused=_collectorFieldArm=="focused";
            bool ordinaryCudgel=_collectorFieldArm=="cudgel";
            Require(driving || focused || ordinaryCudgel || _collectorFieldArm=="broad","known collector policy");
            if(driving)
                yield return LoadArchivedHurler("driving-owned","737b04aea91eed9f69b4eb42d5fa7c4eb63d964ab366e854d26ba9f23a940ea7","c9e4504357fcc8600ca46a099ed1894d4dca911b8ef4d7aafe3f891ebb8d3cb6");
            else if(focused)
                yield return LoadArchivedHurler("splash-owned","f4ed624b78872e86b886b624b9e2c6f4c65c1f73f738c63073766b70564f2c50","fd442a842275c733ebb6aa44f9a9004483b99abe39cb0c1d628d05af61a324a2");
            else
                yield return LoadArchivedHurler("unspent-first-point","dce28fefb6c382746b32b47332b60e2071a6aeff7c316b60ee9efd30b428a8a9","4afdcaebae4e3b43acd9e85697060041fa5a24a66fdf9df9cb26cd0e73cbafd9");
            var skills=Player.GetPart<SkillsPart>();
            var cudgel=HurlerHeavyPack().Single(e=>e.BlueprintName=="Cudgel");
            var bottle=Player.GetPart<InventoryPart>().Objects.Single(e=>e.BlueprintName=="HealingTonic");
            int departure=Tick, startingActions=_localInputs, startingMap=_mapSteps;
            bool valid=Manager.WorldSeed==29 && Zone.ZoneID=="Overworld.13.12.0" && Tick==3750 && Player.GetStatValue("Hitpoints")==24
                && TradeSystem.GetDrams(Player)==2 && Player.GetStatValue("SP")==((driving||focused)?0:1) && Player.GetStatValue("Level")==2
                && skills.HasSkill(DrivingChild)==driving && skills.HasSkill(SplashChild)==focused && Packed("HealingTonic")==1
                && !Manager.CachedZones.ContainsKey(CollectorHurlerTarget);
            Check("collector_earned_departure",valid);
            Require(valid,"the chosen build and its living collector destination match the archived decision");
            yield return ApproachCollectorWest();
            int row=At.Y, edge=At.X, crossingWindow=_windows.Count;
            yield return Paid(Tap(Direction(1,0)),"local","collector-west-boundary-entry");
            bool entered=Zone.ZoneID==CollectorHurlerTarget && At!=null && At.X==0 && edge==Zone.Width-1;
            Check("collector_west_entry",entered);
            Require(entered,"the traveler crossed into the original target surface");
            var bird=CollectorOwners().SingleOrDefault();
            var job=bird?.GetPart<SpreadCollectorPart>();
            var guard=Zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="MarlbackScrabbler" && !WetHurlerDead(e))
                .OrderBy(e=>bird==null?0:SpatialQuery.Distance(Zone,bird,e)).FirstOrDefault();
            bool originals=job!=null && job.Target?.BlueprintName=="Hatchet" && job.Home?.BlueprintName=="Crate" && guard!=null;
            Check("collector_original_job",originals);
            _observations.Add(new{phase="collector-field-arrival",arm=_collectorFieldArm,departure,tick=Tick,world=WorldClock.CurrentTick,
                zone=Zone.ZoneID,boundaryRow=row,localActions=_localInputs-startingActions,atlasSteps=_mapSteps-startingMap,
                playerHp=Player.GetStatValue("Hitpoints"),cudgel=cudgel.ID,tonic=bottle.ID,bird=bird?.ID,guard=guard?.ID,
                home=job?.Home?.ID,tool=job?.Target?.ID,disposition=Manager.Exploration.DispositionFor(CollectorHurlerTarget),
                actors=CollectorActors(),homeStock=CollectorContents(job?.Home),gear=Gear(Player)});
            yield return Capture("collector-field-arrival");
            Require(originals,"observed collector, its own hatchet and crate, and original live marlback");
            string birdId=bird.ID, homeId=job.Home.ID, toolId=job.Target.ID,guardId=guard.ID;
            yield return HurlerRetainSource("field-"+_collectorFieldArm+"-arrival");
            string arrivalFile=_cutbankComparisonSave,arrivalHash=_checkpointHash;
            string arrivalGraph=CollectorSnapshot(birdId,toolId,homeId),arrivalGuard=WetHurlerGuardState(new[]{guardId});
            string arrivalGear=Gear(Player),arrivalStats=Stats(Player),arrivalSkills=WetHurlerSkills();
            int arrivalTick=Tick,arrivalEnergy=Energy;
            if(driving || ordinaryCudgel)yield return CollectorDrivingTrial(bird,guard,job.Home,job.Target,driving);
            else yield return CollectorMedicineTrial(bird,guard,job.Home,job.Target,focused);
            yield return RecordCollectorFieldEnding(_collectorFieldArm,bird,guard,job,cudgel,crossingWindow,false);
            if(WetHurlerDead(Player) || !(driving || focused && CollectorFocusedWoundedFork!=null))yield break;

            var wound=CollectorFocusedWoundedFork;
            string file=driving ? arrivalFile : wound.SavePath;
            string hash=driving ? arrivalHash : wound.Hash;
            string metadata=Path.ChangeExtension(Path.ChangeExtension(file,null),".json");
            Require(SaveGameService.FlushPendingSaves() && HashFile(file)==hash && File.Exists(metadata),"the archived field decision and its native metadata exist");
            File.Copy(metadata,Path.ChangeExtension(Path.ChangeExtension(SaveFile(),null),".json"),true);
            _cutbankComparisonSave=file;_checkpointHash=hash;
            yield return CutbankReloadComparison();
            bird=Owner(birdId);guard=Owner(guardId);job=bird?.GetPart<SpreadCollectorPart>();
            cudgel=HurlerHeavyPack().Single(e=>e.ID==cudgel.ID);
            bottle=Player.GetPart<InventoryPart>().Objects.Single(e=>e.ID==bottle.ID);
            bool matched=HashFile(SaveFile())==hash && job?.Home?.ID==homeId && job.Target?.ID==toolId && guard!=null
                && Gear(Player)==arrivalGear && WetHurlerSkills()==arrivalSkills;
            if(driving)
                matched=matched && Tick==arrivalTick && Energy==arrivalEnergy && Stats(Player)==arrivalStats
                    && CollectorSnapshot(birdId,toolId,homeId)==arrivalGraph && WetHurlerGuardState(new[]{guardId})==arrivalGuard;
            else matched=matched && CollectorWoundMatches(wound,bird,guard,job.Home,job.Target,bottle);
            _collectorCompared=true;
            Check("collector_control_start",matched);
            Require(matched,"restored original field decision, actors, tool and gear");
            int controlWindow=_windows.Count;
            if(driving)yield return CollectorDrivingTrial(bird,guard,job.Home,job.Target,false);
            else yield return CollectorMedicineTrial(bird,guard,job.Home,job.Target,false);
            yield return RecordCollectorFieldEnding(driving?"matched-cudgel":"same-wound-broad",bird,guard,job,cudgel,controlWindow,true);
        }

        IEnumerator RecordCollectorFieldEnding(string arm,Entity bird,Entity guard,SpreadCollectorPart job,Entity cudgel,int crossingWindow,bool control)
        {
            string birdId=bird.ID,homeId=job.Home.ID,toolId=job.Target.ID,guardId=guard.ID;
            string prefix=control?"collector-control":"collector-field";
            int saved=Tick;
            string stock=CollectorSnapshot(birdId,toolId,homeId),gear=Gear(Player),stats=Stats(Player),skillSet=WetHurlerSkills();
            string GuardPosition()
            {
                var actor=Owner(guardId);
                return actor==null?"absent":Zone.GetEntityPosition(actor)+" hp="+actor.GetStatValue("Hitpoints");
            }
            string guardState=GuardPosition();
            bool alive=!WetHurlerDead(bird),delivered=job.Home.GetPart<ContainerPart>().Contents.Any(e=>e.ID==toolId && e.GetPart<PhysicsPart>()?.InInventory==job.Home);
            string reason=WetHurlerDead(Player)?"traveler died":alive?(delivered?"living delivery":"bird alive without delivery"):"bird died";
            _observations.Add(new{phase=prefix+"-outcome",arm,reason,tick=Tick,playerHp=Player.GetStatValue("Hitpoints"),
                birdHp=bird.GetStatValue("Hitpoints"),guardHp=guard.GetStatValue("Hitpoints"),alive,delivered,job=job.Phase.ToString(),
                stock,guardState,remainingMedicine=Packed("HealingTonic"),cudgelOwned=Owns(Player,cudgel),cudgelAt=Zone.GetEntityCell(cudgel)?.ToString(),
                actors=CollectorActors(),events=YardRows(crossingWindow).Where(e=>e.Category=="damage" || e.Kind=="CollectorProgress").ToArray()});
            yield return Capture(prefix+"-outcome");
            if(WetHurlerDead(Player))yield break;
            yield return HurlerRetainSource("field-"+arm+"-outcome");
            var prior=Player;
            yield return Reload(prior);
            Check(control?"collector_control_restored":"collector_field_restored",!ReferenceEquals(prior,Player) && Tick==saved && HashFile(SaveFile())==_checkpointHash
                && CollectorSnapshot(birdId,toolId,homeId)==stock && GuardPosition()==guardState && Gear(Player)==gear && Stats(Player)==stats && WetHurlerSkills()==skillSet);
            yield return Capture(prefix+"-restored");
        }
    }
}
