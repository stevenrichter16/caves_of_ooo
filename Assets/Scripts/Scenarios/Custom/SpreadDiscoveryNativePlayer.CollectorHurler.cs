using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Rendering;
using CavesOfOoo.Skills;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        bool _collectorHurler, _collectorHasOriginal;
        const string CollectorHurlerTarget="Overworld.13.8.0";
        const string CollectorHurlerNeighbor="Overworld.12.8.0";
        const string CollectorHurlerIntent="Enter the seed 29 candidate across its west edge. Compare standing aside and intercepting the original hostile with ordinary starting daggers from the same earned arrival.";
        const string CollectorHurlerLimits="Single source-guided route with full-map pathfinding. Throws require a disclosed target and clear known trajectory. The paid arrival already runs local AI. Reload restores the decision, not the future combat rolls. The scout buys no skill and leaves the bird’s salvage alone.";
        static readonly string[] CollectorPassiveChecks={"ordinary_start","collector_fresh_hurler","collector_west_entry","collector_scout_outcome","collector_scout_restored"};
        string[] CollectorHurlerChecks=>CollectorFieldRun ? CollectorFieldChecks : _collectorHasOriginal ? CollectorPassiveChecks.Concat(new[]{"collector_active_same_arrival","collector_active_attack","collector_active_saved"}).ToArray() : CollectorPassiveChecks;
        bool CollectorHurlerEvidence=>CollectorFieldRun ? CollectorFieldEvidence : HasYardCapture("collector-west-arrival") && HasYardCapture("collector-scout-outcome") && HasYardCapture("collector-scout-restored")
            && (!_collectorHasOriginal || HasYardCapture("collector-active-outcome") && HasYardCapture("collector-active-restored"));

        public void InitializeCollectorHurler(ScenarioContext context,string fieldArm=null)
        {
            _collectorHurler=true;
            _collectorFieldArm=fieldArm;
            _openingExpectedSeed=29;
            foreach(var channel in new[]{"ai","worldgen"})
            {
                _oldChannels[channel]=Diag.IsChannelEnabled(channel);
                Diag.SetChannel(channel,true);
            }
            Initialize(context,connectedBuild:"hurler");
        }

        Entity[] CollectorOwners()=>Zone.GetReadOnlyEntities().Where(e=>e.GetPart<SpreadCollectorPart>()?.Configured==true).ToArray();
        static string CollectorContents(Entity home)=>home?.GetPart<ContainerPart>() is ContainerPart c
            ? string.Join("|",c.Contents.OrderBy(i=>i.ID).Select(i=>i.BlueprintName+"#"+i.ID+"x"+Units(i))) : null;
        string CollectorHolder(string targetId,string homeId)
        {
            if(Owner(targetId) is Entity floor)return "ground "+Zone.GetEntityPosition(floor);
            if(Owner(homeId)?.GetPart<ContainerPart>()?.Contents.Any(i=>i.ID==targetId)==true)return "home "+homeId;
            var carrier=Zone.GetReadOnlyEntities().FirstOrDefault(e=>e.GetPart<InventoryPart>()?.Objects.Any(i=>i.ID==targetId)==true);
            return carrier==null?"absent from surveyed owners":"pack "+carrier.ID;
        }
        object CollectorActors()=>Zone.GetReadOnlyEntities().Where(e=>e.HasPart<BrainPart>() && e!=Player).OrderBy(e=>e.ID).Select(e=>new
        {
            e.ID,e.BlueprintName,at=Zone.GetEntityPosition(e).ToString(),hp=e.GetStatValue("Hitpoints"),
            target=e.GetPart<BrainPart>().Target?.ID,visible=Zone.GetEntityCell(e)?.IsVisible,dead=CombatSystem.IsDeathHandled(e)
        }).ToArray();
        string CollectorSnapshot(string birdId,string itemId,string homeId)
        {
            if(birdId==null)return "unplaced "+Manager.Exploration.DispositionFor(CollectorHurlerTarget)+" configured="+CollectorOwners().Length;
            var bird=Owner(birdId);var role=bird?.GetPart<SpreadCollectorPart>();var home=Owner(homeId);
            return birdId+" "+(bird==null?"absent":Zone.GetEntityPosition(bird)+" hp="+bird.GetStatValue("Hitpoints"))
                +" phase="+role?.Phase+" actions="+role?.Actions+" item="+itemId+" "+CollectorHolder(itemId,homeId)
                +" copies="+CountGraphId(itemId)+" home="+homeId+" contents="+CollectorContents(home);
        }

        IEnumerable<Entity> CollectorOriginalDaggers()
        {
            var pack=Player.GetPart<InventoryPart>();
            return pack.Objects.Concat(pack.EquippedItems.Values).Where(e=>e?.BlueprintName=="Dagger" && Owns(Player,e)).Distinct();
        }

        static bool CollectorTripEnded(Entity bird,SpreadCollectorPart role)=>WetHurlerDead(bird) || role.Phase==SpreadCollectorPhase.Deposited || role.Phase==SpreadCollectorPhase.Stopped;

        bool CollectorKnownThrow(Entity dagger,Entity guard)
        {
            if(dagger==null || guard==null || WetHurlerDead(guard))return false;
            var at=Zone.GetEntityCell(guard);int range=HandlingService.GetThrowRange(Player,dagger);
            if(at==null || !ThrowTrajectory.IsKnownOwner(at,guard) || SpatialQuery.Distance(Zone,Player,guard)>range)return false;
            var shot=ThrowTrajectory.Trace(Zone,Player,dagger,ThrowIntent.AtEntity(guard,at.X,at.Y),range,knownOnly:true);
            return !shot.Uncertain && shot.HitEntity==guard;
        }

        string CollectorDaggerLocations(IEnumerable<string> original)
        {
            var all=Zone.GetReadOnlyEntities().Where(e=>e.GetPart<ThrownRecoveryPart>()?.ThrowerId==Player.ID && e.BlueprintName=="Dagger")
                .Select(e=>e.ID+"#"+e.GetPart<ThrownRecoveryPart>().Serial+"@"+Zone.GetEntityPosition(e));
            return string.Join("|",CollectorOriginalDaggers().Where(e=>original.Contains(e.ID)).Select(e=>e.ID+"x"+Units(e)+" held")
                .Concat(all).OrderBy(s=>s,StringComparer.Ordinal));
        }

        IEnumerator CollectorActiveControl(string birdId,string homeId,string itemId,string guardId,string[] daggerIds,string skills)
        {
            var bird=Owner(birdId);var role=bird.GetPart<SpreadCollectorPart>();var guard=guardId==null?null:Owner(guardId);
            int start=Tick,inputs=_localInputs,window=_windows.Count,throws=0,moves=0,playerHp=Player.GetStatValue("Hitpoints");
            string reason="action limit",startDaggers=CollectorDaggerLocations(daggerIds);
            var trace=new List<object>();
            for(int turn=0;turn<24;turn++)
            {
                if(WetHurlerDead(Player)){reason="traveler died";break;}
                if(guard==null || Zone.GetEntityCell(guard)==null || WetHurlerDead(guard)){reason="original guard absent or dead";break;}
                bool tripOver=CollectorTripEnded(bird,role);
                if(tripOver && throws>0){reason="bird trip ended";break;}
                var dagger=CollectorOriginalDaggers().FirstOrDefault(e=>daggerIds.Contains(e.ID));
                if(dagger==null){reason="starting daggers exhausted";break;}
                Cell current=At,target=Zone.GetEntityCell(guard);
                bool disclosed=ThrowTrajectory.IsKnownOwner(target,guard);
                int birdBefore=bird.GetStatValue("Hitpoints"),guardBefore=guard.GetStatValue("Hitpoints"),before=Tick;
                if(CollectorKnownThrow(dagger,guard))
                {
                    int serial=Player.GetPart<ThrowingStatePart>()?.ThrowSerial??0;
                    int units=Units(dagger),firstMessage=MessageLog.NextSerialValue,throwWindow=_windows.Count;
                    yield return ItemAction(dagger,"throw");
                    Require(State=="ThrowTargeting","ordinary throw cursor");
                    var pending=Field(_input,"_pendingThrowTarget");
                    Require(ReferenceEquals(Field(pending,"Item"),dagger) && !(bool)Field(pending,"GroundAim")
                        && (ThrowMode)Field(pending,"Mode")==ThrowMode.Ordinary,"exact starting dagger and ordinary body aim");
                    var cursor=(WorldCursorState)Field(_input,"_worldCursorState");
                    for(int n=0;cursor.X!=target.X || cursor.Y!=target.Y;n++)
                    {
                        Require(n<110,"bounded ordinary dagger aim");
                        yield return Tap(cursor.X<target.X?Key.RightArrow:cursor.X>target.X?Key.LeftArrow:cursor.Y<target.Y?Key.DownArrow:Key.UpArrow);
                    }
                    if(throws==0)yield return Capture("collector-active-first-dagger-aim");
                    Require(CollectorKnownThrow(dagger,guard) && Tick==before,"same disclosed original guard before ordinary confirmation");
                    yield return Paid(Tap(Key.Enter),"local","collector-intercept-dagger");
                    int afterSerial=Player.GetPart<ThrowingStatePart>()?.ThrowSerial??0;
                    bool committed=afterSerial==serial+1;
                    var messages=MessageLog.GetRecentEntries(60).Where(e=>e.Serial>=firstMessage).Select(e=>e.Text).ToArray();
                    var events=YardRows(throwWindow).Where(e=>e.Category=="damage").ToArray();
                    var hits=events.Where(e=>e.Kind=="DamageDealt" && e.ActorId==Player.ID && e.TargetId==guardId).ToArray();
                    string result=hits.Length>0?"damage":messages.Any(s=>s.IndexOf("but misses",StringComparison.OrdinalIgnoreCase)>=0)?"miss":
                        messages.Any(s=>s.IndexOf("fails to penetrate",StringComparison.OrdinalIgnoreCase)>=0)?"hit without penetration":"see raw damage and messages";
                    if(committed)throws++;
                    trace.Add(new{action="ordinary dagger",source=dagger.ID,unitsBefore=units,before,after=Tick,committed,serial=afterSerial,
                        fromX=current.X,fromY=current.Y,targetId=guardId,x=target.X,y=target.Y,guardBefore,guardAfter=guard.GetStatValue("Hitpoints"),
                        birdBefore,birdAfter=bird.GetStatValue("Hitpoints"),afterTripEnded=tripOver,result,messages,events,locations=CollectorDaggerLocations(daggerIds)});
                    if(!committed){reason="ordinary throw refused";break;}
                    continue;
                }
                // Surveyed terrain suggests a firing position. Only the live
                // disclosed trajectory above may authorize the actual throw.
                int range=HandlingService.GetThrowRange(Player,dagger);
                bool Vantage(Cell cell)
                {
                    if(cell==current || !cell.Explored || !cell.IsVisible)return false;
                    int distance=AIHelpers.ChebyshevDistance(cell.X,cell.Y,target.X,target.Y);
                    if(distance>range)return false;
                    var ray=LineTargeting.TraceFirstImpactToTarget(Zone,Player,cell.X,cell.Y,target.X,target.Y,range);
                    return ray.HitEntity==guard && !ray.BlockedBySolid;
                }
                var birdAt=Zone.GetEntityCell(bird);
                bool approachBird=birdAt!=null && ThrowTrajectory.IsKnownOwner(birdAt,bird);
                bool Goal(Cell c)=>disclosed?Vantage(c):approachBird && SpatialQuery.DistanceToCell(Zone,bird,c.X,c.Y)<=2;
                var path=(disclosed || approachBird)?PathTo(Goal,clearance:0):null;
                if(path==null || path.Count==0){reason=disclosed?"no reachable clear firing angle":"no disclosed guard angle or approach";break;}
                var step=path[0];
                yield return Paid(Tap(Direction(step.x-current.X,step.y-current.Y)),"local","collector-intercept-step");
                moves++;
                trace.Add(new{action="approach",before,after=Tick,fromX=current.X,fromY=current.Y,x=At?.X,y=At?.Y,
                    guardDisclosed=disclosed,guardBefore,guardAfter=guard.GetStatValue("Hitpoints"),birdBefore,birdAfter=bird.GetStatValue("Hitpoints"),
                    remainingSteps=path.Count,afterTripEnded=tripOver});
            }
            int followupWaits=0;
            while(!WetHurlerDead(Player) && !CollectorTripEnded(bird,role) && followupWaits<60)
            {
                if(Threats(Zone).Any(e=>SpatialQuery.Distance(Zone,Player,e)<=1))break;
                int before=Tick,birdBefore=bird.GetStatValue("Hitpoints");
                yield return Paid(Tap(Key.Period),"local","collector-intercept-follow-through");
                followupWaits++;
                trace.Add(new{action="observe remaining trip",before,after=Tick,birdBefore,birdAfter=bird.GetStatValue("Hitpoints"),
                    graph=CollectorSnapshot(birdId,itemId,homeId),actors=CollectorActors()});
            }
            bool playerDead=WetHurlerDead(Player);
            if(playerDead)reason="traveler died";
            var state=CollectorSnapshot(birdId,itemId,homeId);
            var eventsAll=YardRows(window).Where(e=>e.Kind=="CollectorProgress" || e.Category=="damage").ToArray();
            _observations.Add(new{phase="collector-active-outcome",reason,throws,moves,followupWaits,terminalTrip=CollectorTripEnded(bird,role),
                trace,startTick=start,endTick=Tick,elapsed=Tick-start,localActions=_localInputs-inputs,
                playerHp,finalHp=Player.GetStatValue("Hitpoints"),birdId,birdHp=bird.GetStatValue("Hitpoints"),birdDead=WetHurlerDead(bird),trip=role.Phase.ToString(),
                guardId,guardHp=guard?.GetStatValue("Hitpoints"),guardDead=guard!=null && WetHurlerDead(guard),itemId,homeId,state,actors=CollectorActors(),
                startDaggers,finalDaggers=CollectorDaggerLocations(daggerIds),events=eventsAll,checkpoint=_checkpointHash});
            Check("collector_active_attack",throws>0 && WetHurlerSkills()==skills);
            yield return Capture("collector-active-outcome");
            if(playerDead){Check("collector_active_saved",false);yield break;}
            var old=Player;int tick=Tick;var position=Zone.GetEntityPosition(old);
            string stats=Stats(old),gear=Gear(old),daggers=CollectorDaggerLocations(daggerIds);
            string savedGuard=guardId==null?null:WetHurlerGuardState(new[]{guardId});
            yield return CutbankSave("collector-active-outcome");
            string hash=_checkpointHash;
            yield return Reload(old);
            Check("collector_active_saved",HashFile(SaveFile())==hash && Player!=old && Player.ID==old.ID && Zone.ZoneID==CollectorHurlerTarget
                && Tick==tick && Zone.GetEntityPosition(Player)==position && Stats(Player)==stats && Gear(Player)==gear && WetHurlerSkills()==skills
                && CollectorDaggerLocations(daggerIds)==daggers && CollectorSnapshot(birdId,itemId,homeId)==state
                && (guardId==null || WetHurlerGuardState(new[]{guardId})==savedGuard));
            yield return Capture("collector-active-restored");
        }

        IEnumerator ApproachCollectorWest()
        {
            yield return TravelSurface(CollectorHurlerNeighbor);
            Require(!Manager.CachedZones.ContainsKey(CollectorHurlerTarget),"collector site has not been visited before the boundary approach");
            int edge=Zone.Width-1;
            // Prefer row 14. A blocked or occupied eastern edge on the
            // neighboring surface can move the crossing a few rows.
            var stand=Enumerable.Range(10,9).OrderBy(y=>Math.Abs(y-14))
                .Select(y=>Zone.GetCell(edge,y)).FirstOrDefault(c=>PathTo(at=>at==c)!=null);
            Require(stand!=null,"walkable approach to the eastern border of the neighboring surface near row 14");
            yield return DistrictWalk(stand,170);
        }

        IEnumerator CollectorHurlerJourney()
        {
            if(CollectorFieldRun){yield return CollectorFieldJourney();yield break;}
            int startTick=Tick,startLocal=_localInputs,startMap=_mapSteps;
            string skills=WetHurlerSkills(),playerId=Player.ID;
            Check("collector_fresh_hurler",Manager.WorldSeed==29 && Player.GetStatValue("SP")==0
                && Player.GetProperty(StartingBuildService.PropertyName)=="hurler" && StartingBuildService.PrimaryHandWeapon(Player)?.BlueprintName=="Dagger"
                && !Player.GetPart<SkillsPart>().HasSkill("Throwing_DrivingThrow") && !Player.GetPart<SkillsPart>().HasSkill("Throwing_FocusedSplash"));
            yield return ApproachCollectorWest();
            int edge=Zone.Width-1;
            var beforeCross=Zone.GetEntityPosition(Player);
            int crossingWindow=_windows.Count;
            yield return Paid(Tap(Direction(1,0)),"local","collector-west-boundary-entry");
            Check("collector_west_entry",Zone.ZoneID==CollectorHurlerTarget && beforeCross.x==edge && At!=null && At.X==0);
            Require(Zone.ZoneID==CollectorHurlerTarget,"normal eastward keyboard crossing entered the selected surface");
            int arrival=Tick,arrivalHP=Player.GetStatValue("Hitpoints");
            int disposition=Manager.Exploration.DispositionFor(CollectorHurlerTarget);
            var assignment=Manager.Exploration.Find(CollectorHurlerTarget);
            var birds=CollectorOwners();
            var bird=birds.SingleOrDefault();var role=bird?.GetPart<SpreadCollectorPart>();
            string birdId=bird?.ID,itemId=role?.Target?.ID,homeId=role?.Home?.ID;
            _collectorHasOriginal=bird!=null;
            var guard=bird==null?null:Threats(Zone).Where(e=>e.BlueprintName=="MarlbackScrabbler")
                .OrderBy(e=>SpatialQuery.Distance(Zone,bird,e)).ThenBy(e=>e.ID,StringComparer.Ordinal).FirstOrDefault();
            string guardId=guard?.ID,arrivalGraph=CollectorSnapshot(birdId,itemId,homeId);
            string arrivalGuard=guardId==null?null:WetHurlerGuardState(new[]{guardId});
            int arrivalEnergy=Energy,arrivalWorld=WorldClock.CurrentTick,arrivalWallet=TradeSystem.GetDrams(Player);
            var arrivalPosition=Zone.GetEntityPosition(Player);
            string arrivalGear=Gear(Player),arrivalStats=Stats(Player);
            var startingDaggers=CollectorOriginalDaggers().Select(e=>e.ID).ToArray();
            var contents=role?.Home?.GetPart<ContainerPart>()?.Contents;
            int? initialHomeRows=contents?.Count,initialHomeUnits=contents?.Sum(Units);
            _observations.Add(new{phase="collector-west-entry",worldSeed=Manager.WorldSeed,zone=Zone.ZoneID,version=Manager.Exploration.Version,
                neighbor=CollectorHurlerNeighbor,previousX=beforeCross.x,previousY=beforeCross.y,x=At?.X,y=At?.Y,
                startTick,arrival,routeLocal=_localInputs-startLocal,atlasSteps=_mapSteps-startMap,elapsed=arrival-startTick,arrivalHP,
                family=assignment?.Family.ToString(),eligible=assignment?.PlacementEligible,disposition,birdId,itemId,homeId,
                item=role?.Target?.BlueprintName,quantity=role?.Quantity,targetX=role?.TargetX,targetY=role?.TargetY,
                home=role?.Home?.BlueprintName,homeX=role?.HomeX,homeY=role?.HomeY,initialHomeRows,initialHomeUnits,homeStock=CollectorContents(role?.Home),
                graph=CollectorSnapshot(birdId,itemId,homeId),actors=CollectorActors()});
            yield return Capture("collector-west-arrival");
            yield return CutbankSave("collector-west-arrival");
            string arrivalHash=_checkpointHash,arrivalFile=_cutbankComparisonSave;
            int waits=0;
            bool FinishedTrip()=>bird!=null && (CombatSystem.IsDeathHandled(bird) || bird.GetStatValue("Hitpoints")<=0
                || role.Phase==SpreadCollectorPhase.Deposited || role.Phase==SpreadCollectorPhase.Stopped);
            // Waiting uses the ordinary clock and full active population. A
            // lethal or threatened observation is not a successful delivery.
            while(bird!=null && !FinishedTrip() && waits<60 && Player.GetStatValue("Hitpoints")>10)
            {
                if(Threats(Zone).Any(e=>SpatialQuery.Distance(Zone,Player,e)<=1))break;
                yield return Paid(Tap(Key.Period),"local","collector-stand-aside");
                waits++;
                _observations.Add(new{phase="collector-clock",waits,tick=Tick,hp=Player.GetStatValue("Hitpoints"),
                    graph=CollectorSnapshot(birdId,itemId,homeId),actors=CollectorActors()});
            }
            string outcome=bird==null ? (disposition==1?"site-refused":disposition==0?"site-unaccepted":"committed-site-without-observed-owner") :
                CombatSystem.IsDeathHandled(bird)||bird.GetStatValue("Hitpoints")<=0 ? "bird-died" :
                FinishedTrip() ? role.Phase.ToString() : "observation-interrupted";
            var events=YardRows(crossingWindow).Where(e=>e.Kind=="CollectorProgress" || e.Category=="damage" || e.Category=="worldgen").ToArray();
            string state=CollectorSnapshot(birdId,itemId,homeId);
            bool delivered=role?.Phase==SpreadCollectorPhase.Deposited && role.Home?.GetPart<ContainerPart>()?.Contents.Contains(role.Target)==true
                && role.Target?.GetPart<PhysicsPart>()?.InInventory==role.Home && CountGraphId(itemId)==1;
            _observations.Add(new{phase="collector-scout-outcome",outcome,waits,tick=Tick,elapsed=Tick-arrival,hp=Player.GetStatValue("Hitpoints"),
                arrivalHash,homeId,initialHomeRows,initialHomeUnits,finalHomeRows=contents?.Count,finalHomeUnits=contents?.Sum(Units),
                finalHomeStock=CollectorContents(role?.Home),graph=state,delivered,actors=CollectorActors(),events});
            bool negative=bird==null && disposition<2;
            Check("collector_scout_outcome",(negative || (FinishedTrip() && (role.Phase!=SpreadCollectorPhase.Deposited || delivered)))
                && WetHurlerSkills()==skills && Player.ID==playerId);
            yield return Capture("collector-scout-outcome");
            if(Player.GetStatValue("Hitpoints")<=10 || CombatSystem.IsDeathHandled(Player))yield break;
            string savedStats=Stats(Player),gear=Gear(Player);int savedTick=Tick;
            var savedPosition=Zone.GetEntityPosition(Player);var oldPlayer=Player;
            yield return CutbankSave("collector-west-outcome");
            string savedHash=_checkpointHash;
            yield return Reload(oldPlayer);
            Check("collector_scout_restored",HashFile(SaveFile())==savedHash && !ReferenceEquals(oldPlayer,Player) && Player.ID==playerId
                && Tick==savedTick && Zone.ZoneID==CollectorHurlerTarget && Zone.GetEntityPosition(Player)==savedPosition
                && CollectorSnapshot(birdId,itemId,homeId)==state && Stats(Player)==savedStats && Gear(Player)==gear && WetHurlerSkills()==skills);
            yield return Capture("collector-scout-restored");
            if(!_collectorHasOriginal)yield break;
            var passivePlayer=Player;
            _cutbankComparisonSave=arrivalFile;_checkpointHash=arrivalHash;
            yield return CutbankReloadComparison();
            bool matched=HashFile(SaveFile())==arrivalHash && Player!=passivePlayer && Player.ID==playerId
                && Zone.ZoneID==CollectorHurlerTarget && Zone.GetEntityPosition(Player)==arrivalPosition && Tick==arrival && Energy==arrivalEnergy
                && WorldClock.CurrentTick==arrivalWorld && TradeSystem.GetDrams(Player)==arrivalWallet && Gear(Player)==arrivalGear
                && Stats(Player)==arrivalStats && WetHurlerSkills()==skills && CollectorSnapshot(birdId,itemId,homeId)==arrivalGraph
                && (guardId==null || WetHurlerGuardState(new[]{guardId})==arrivalGuard);
            Check("collector_active_same_arrival",matched);
            Require(matched,"identical west-entry disk bytes, traveler, equipment, bird, guard, stock and time");
            yield return CollectorActiveControl(birdId,homeId,itemId,guardId,startingDaggers,skills);
        }
    }
}
