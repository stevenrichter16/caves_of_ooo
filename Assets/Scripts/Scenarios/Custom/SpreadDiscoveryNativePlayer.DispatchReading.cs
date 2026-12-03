using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using Newtonsoft.Json.Linq;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        bool _yardReading, _yardScout, _yardReplay;
        const string WesternStore="Overworld.9.12.0";
        string YardReadingIntent => _yardReplay
            ? "Read the southern dispatch yard wall from two independently earned seed 64 decisions at the same corner. Compare front and service routes from a native F5 for each displayed condition and recover the original goods by keyboard."
            : "Approach original dispatch yards on foot and read the outer wall before seeing the wicket. The comparison attempts both routes for each naturally observed condition.";
        string YardReadingLimits => _yardReplay
            ? "The two archived games contain separate original owners at the same southern yard. The spent wicket fired before the first wall reading in its original approach. Each route pair restores the same earned F5. Future AI draws can vary. A guided keyboard reader cannot establish human discovery, comprehension or typical injury."
            : "Guided seed 64 travel can visit both the southern and western yards. Wild actors determine which conditions occur. Future AI draws can vary. This scripted reader cannot establish human discovery or typical injury.";
        static readonly string[] YardScoutChecks={"ordinary_start","southern_yard_scouted","western_yard_scouted"};
        static readonly string[] YardFullChecks={"ordinary_start","dropped_fork","dropped_front","dropped_service","taut_fork","taut_front","taut_service","yard_policy_comparison"};
        string[] YardReadingChecks=>_yardScout?YardScoutChecks:YardFullChecks;
        bool HasYardCapture(string name) => _screenshots.Any(path => Path.GetFileName(path) == name + ".png");
        bool YardReadingEvidence
        {
            get
            {
                if (_yardScout) return HasYardCapture("yard-southern-fork") && HasYardCapture("yard-western-fork");
                bool sawApproach = _yardReplay
                    ? HasYardCapture("yard-southern-earned-armed-fork") && HasYardCapture("yard-southern-earned-spent-fork")
                    : HasYardCapture("yard-southern-fork");
                return sawApproach && HasYardCapture("yard-taut-saved-fork") && HasYardCapture("yard-dropped-saved-fork")
                    && new[] {"taut_front","taut_service","dropped_front","dropped_service"}
                        .All(route => HasYardCapture("yard-" + route + "-cache-recovered"));
            }
        }
        string _yardBoardId, _yardActiveRoute;
        bool _yardTravelerFell;
        int _yardRouteTick;
        int _yardSide;

        public void InitializeDispatchReading(ScenarioContext context,string mode)
        {
            _yardReading=true;_yardScout=mode=="scout";_yardReplay=mode=="replay";
            Initialize(context,connectedBuild:"duelist",fieldwork:true);
        }

        IEnumerator YardReadingJourney()
        {
            if(_yardReplay)
            {
                foreach(bool armed in new[]{false,true})
                {
                    string condition=armed?"armed":"spent";
                    string id=armed?"3c4f01185f6a42d9946475c4e9a056a4":"0f181a1d313d4e32a6c50f792be376dc";
                    string sha=armed?"896ab896a2d836552b89ce3f26f700560e00cf9f6cd1184066c21caa4dc814a5":"b570a9c6e1a2b2c497962621520983b3ed48a7e96b68529ffeca72884f9a20d4";
                    string archive=Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath,"../Docs/DesignLab/evidence/2026-12-03-dispatch-yard","southern-"+condition+".sav.gz"));
                    Require(HashFile(archive)==sha && SaveGameService.FlushPendingSaves(),"authenticated unchanged earned decision archive and flushed owned slot");
                    string dir=Path.Combine(_ownedRoot,id);Directory.CreateDirectory(dir);
                    string slot=Path.Combine(dir,"Quick.sav.gz");File.Copy(archive,slot,true);
                    Require(HashFile(slot)==sha,"the local selection contains the literal earned bytes");
                    SaveGameService.SetActiveGameID(id);
                    yield return Reload(Player);
                    _connectedOriginalDaggerId=StartingBuildService.PrimaryHandWeapon(Player)?.ID;
                    Require(Manager.WorldSeed==64 && Zone.ZoneID==TrapJammingZone && At.X==67 && At.Y==13,
                        "native F6 restores the exact previously earned southern decision");
                    _observations.Add(new {phase="yard-earned-fork-replay",condition,id,sha,tick=Tick,zone=Zone.ZoneID,at=Zone.GetEntityPosition(Player).ToString()});
                    string trial="southern-earned-"+condition;
                    yield return YardReadApproach(trial);
                    Require((ReadYardState()=="taut")==armed,"player-facing words corroborate the independent archived condition");
                    yield return YardForkComparison(trial);
                }
            }
            else
            foreach(bool west in new[]{false,true})
            {
                string name=west?"western":"southern";
                yield return TravelSurface(west?"Overworld.9.11.0":GleanersDistrict.SurfaceID);
                int column=west?52:66;
                yield return DistrictWalk(Zone.GetCell(column,Zone.Height-1),170);
                yield return Paid(Tap(Direction(0,1)),"local","yard-"+name+"-north-boundary-arrival");
                Require(Zone.ZoneID==(west?WesternStore:TrapJammingZone),"ordinary local crossing reaches the expected store surface");
                yield return YardReadApproach(name);
                if(_yardScout)
                {
                    if(!west && YardBoard!=null && ReadYardState()=="taut") yield return YardWaitForWildlife();
                    Check(name+"_yard_scouted",At==TrapYardCell(1,_yardSide*3));
                    continue;
                }
                string state=ReadYardState();
                bool newState=!_yardResults.ContainsKey(state+"_front");
                if(newState) yield return YardForkComparison(name);
                if(newState && state=="taut" && !_yardResults.ContainsKey("dropped_front"))
                {
                    yield return CutbankReloadComparison();
                    yield return YardWaitForWildlife();
                    if(ReadYardState()=="dropped")
                        yield return YardForkComparison(name+"-wildlife");
                }
                if(_yardResults.Count==4)break;
            }
            if(!_yardScout)
            {
                Check("yard_policy_comparison",_yardResults.Count==4 && _yardResults["dropped_front"].Ticks<_yardResults["dropped_service"].Ticks
                    && _yardResults["dropped_front"].SpikeHarm==0 && _yardResults["dropped_service"].SpikeHarm==0
                    && _yardResults["taut_front"].SpikeHarm>0 && _yardResults["taut_service"].SpikeHarm==0);
            }
        }

        IEnumerator YardReadApproach(string name)
        {
            var beam=Zone.GetReadOnlyEntities().SingleOrDefault(e=>e.GetProperty(SpreadExplorationWorksites.RoleKey)=="haul-bypass");
            Require(beam!=null,"the actual generated dispatch yard exists at "+Zone.ZoneID);
            var walls=Zone.GetReadOnlyEntities().Where(e=>e.GetProperty(SpreadExplorationWorksites.RoleKey)=="broken-wall").ToArray();
            Require(walls.Length==18,"original dispatch stockade perimeter has eighteen walls");
            int minX=walls.Min(e=>Zone.GetEntityCell(e).X),maxX=walls.Max(e=>Zone.GetEntityCell(e).X);
            int minY=walls.Min(e=>Zone.GetEntityCell(e).Y),maxY=walls.Max(e=>Zone.GetEntityCell(e).Y);
            _trapCenterX=(minX+maxX)/2; _trapCenterY=(minY+maxY)/2;
            var b=Zone.GetEntityCell(beam);
            _trapAxisX=(_trapCenterX-b.X)/3; _trapAxisY=(_trapCenterY-b.Y)/3;
            Require(Math.Abs(_trapAxisX)+Math.Abs(_trapAxisY)==1,"the live service beam is at its original shoulder");
            var cache=TrapYardCell(0,0).Objects.Single(e=>e.HasPart<ContainerPart>());
            var plate=TrapYardCell(3,0);
            var trap=plate.Objects.SingleOrDefault(e=>e.GetProperty(SpreadExplorationWorksites.RoleKey)=="trap");
            _trapBeamId=beam.ID;_trapStockId=cache.ID;_trapOwnerId=trap?.ID;
            var board=walls.SingleOrDefault(e=>e.HasPart<DispatchWicketIndicatorPart>());
            _yardBoardId=board?.ID;
            var indicator=board?.GetPart<DispatchWicketIndicatorPart>();
            if(indicator!=null) _trapOwnerId=indicator.TriggerId;
            _yardSide=board!=null && Zone.GetEntityCell(board)==TrapYardCell(1,2)?1:-1;
            var wall=TrapYardCell(1,_yardSide*2);var stand=TrapYardCell(1,_yardSide*3);
            _observations.Add(new {phase="yard-ordinary-arrival",name,zone=Zone.ZoneID,tick=Tick,at=Zone.GetEntityPosition(Player).ToString(),
                center=new{x=_trapCenterX,y=_trapCenterY},wall=new{wall.X,wall.Y},stand=new{stand.X,stand.Y},
                front=new {plate.X,plate.Y,plate.IsVisible,plate.Explored},trap=_trapOwnerId,beam=beam.ID,stock=TrapCacheRows(cache),board=_yardBoardId,
                threats=Threats(Zone).Select(e=>new{e.ID,e.BlueprintName,at=Zone.GetEntityPosition(e).ToString()}).ToArray()});
            WriteReport();
            yield return DistrictWalk(stand,150);
            var rear=TrapYardCell(-3,0);
            _observations.Add(new {phase="yard-visible-decision",name,zone=Zone.ZoneID,tick=Tick,at=Zone.GetEntityPosition(Player).ToString(),
                board=_yardBoardId,wallSeen=wall.IsVisible,frontVisible=plate.IsVisible,frontEverExplored=plate.Explored,
                rearVisible=rear.IsVisible,rearEverExplored=rear.Explored,frontOwners=plate.Objects.Select(e=>e.BlueprintName+"#"+e.ID).ToArray(),
                hp=Player.GetStatValue("Hitpoints"),stock=TrapCacheRows(cache)});
            yield return Capture("yard-"+name+"-fork");
            if(board!=null)
            {
                yield return WorldAction(board,"Examine");
                yield return CutbankReadAndClose("yard-"+name+"-indicator");
            }
            else Require(_yardScout,"the generated wall has its authored live indicator");
        }

        IEnumerator YardWaitForWildlife()
        {
            var board=YardBoard;var plate=TrapYardCell(3,0);var stand=At;
            for(int waits=0;waits<20;waits++)
            {
                Require(!plate.Explored && At==stand,"the observer waits behind the same wall");
                yield return Paid(Tap(Key.Period),"local","yard-wait-behind-the-southern-wall");
                if(waits%5!=4)continue;
                yield return WorldAction(board,"Examine");
                yield return CutbankReadAndClose("yard-southern-observation-"+(waits+1));
                string current=ReadYardState();
                _observations.Add(new {phase="yard-southern-observation",waits=waits+1,current,tick=Tick,frontEverExplored=plate.Explored,
                    actors=Zone.GetReadOnlyEntities().Where(e=>e.HasTag("Creature")&&e!=Player).Select(e=>new {e.ID,e.BlueprintName,at=Zone.GetEntityPosition(e).ToString(),target=e.GetPart<BrainPart>()?.Target?.ID}).ToArray()});
                if(current=="dropped")break;
            }
        }

        sealed class YardResult
        {
            public int Ticks;
            public int SpikeHarm;
        }
        readonly Dictionary<string,YardResult> _yardResults=new Dictionary<string,YardResult>();
        Entity YardBoard=>Owner(_yardBoardId);
        string ReadYardState()
        {
            string prose=NormalizeText(_readerText).ToLowerInvariant();
            bool taut=prose.Contains("taut"),dropped=prose.Contains("dropped");
            Require(taut!=dropped,"the current condition is unambiguous in the native wall reader: "+prose);
            return taut?"taut":"dropped";
        }

        IEnumerator YardForkComparison(string name)
        {
            string state=ReadYardState();
            bool service=state=="taut";
            var plate=TrapYardCell(3,0);
            Require(!plate.IsVisible && !plate.Explored && Zone.GetEntityCell(YardBoard).IsVisible,
                "the actual close reading precedes any disclosure of the wicket on this approach");
            Require(_trapOwnerId!=null && !_yardResults.ContainsKey(state+"_front"),
                "the two ordinary visits supply distinct observed states");
            var original=TrapYardCache.GetPart<ContainerPart>().Contents.ToArray();
            var witness=YardBoard.GetPart<DispatchWicketIndicatorPart>();
            Require(original.Length>0 && witness.TriggerId==_trapOwnerId && witness.Fired==!service && (TrapOwner!=null)==service,
                "the original trigger identity and confirmed firing agree with the visible reading");
            string stock=TrapCacheRows(TrapYardCache),gear=Gear(Player),stats=Stats(Player);
            int tick=Tick,energy=Energy,defenses=_connectedDefenses;
            yield return CutbankSave("dispatch-"+name+"-"+state);
            Check(state+"_fork",At==TrapYardCell(1,_yardSide*3) && _checkpointHash!=null);
            yield return Capture("yard-"+state+"-saved-fork");
            yield return YardTakeRoute(state,service,true);
            yield return CutbankReloadComparison();
            Require(Tick==tick && Energy==energy && Gear(Player)==gear && Stats(Player)==stats && TrapCacheRows(TrapYardCache)==stock
                && At==TrapYardCell(1,_yardSide*3) && Zone.GetEntityCell(TrapYardBeam)==TrapYardCell(-3,0) && (TrapOwner!=null)==service,
                "both routes start at the identical earned decision with the same player, stock, beam and gate");
            _connectedDefenses=defenses;
            yield return WorldAction(YardBoard,"Examine");
            yield return CutbankReadAndClose("yard-"+name+"-restored-indicator");
            Require(ReadYardState()==state && !TrapYardCell(3,0).IsVisible,"matched F6 restores the view and read");
            yield return YardTakeRoute(state,!service,false);
        }

        bool YardOutside(Cell cell)
        {
            int dx=cell.X-_trapCenterX,dy=cell.Y-_trapCenterY;
            return Math.Abs(dx*_trapAxisX+dy*_trapAxisY)>3 || Math.Abs(-dx*_trapAxisY+dy*_trapAxisX)>2;
        }

        IEnumerator YardWalk(Func<Cell,bool> goal,Func<Cell,bool> bounds=null)
        {
            for(int i=0;i<120;i++)
            {
                if(goal(At))yield break;
                var path=PathTo(goal,bounds);
                if(path==null || path.Count==0)path=PathTo(goal,bounds,0);
                var adjacent=Threats(Zone).Where(e=>SpatialQuery.Distance(Zone,Player,e)==1)
                    .OrderBy(e=>e.GetStatValue("Hitpoints")).FirstOrDefault();
                if(adjacent!=null && Player.GetStatValue("Hitpoints")<=20 && Packed("HealingTonic")>0)
                {
                    var tonic=Player.GetPart<InventoryPart>().Objects.First(e=>e.BlueprintName=="HealingTonic");
                    yield return Paid(ItemAction(tonic,"ApplyTonic"),"local","yard-defensive-tonic");
                    continue;
                }
                if(path!=null && path.Count>0)
                {
                    yield return YardMove(Zone.GetCell(path[0].x,path[0].y));
                    continue;
                }
                if(adjacent!=null)
                {
                    var to=SpatialQuery.ClosestCell(Zone,adjacent,At.X,At.Y);
                    int before=adjacent.GetStatValue("Hitpoints");
                    yield return Paid(Tap(Direction(to.X-At.X,to.Y-At.Y)),"local","yard-defend-at-melee-range");
                    _observations.Add(new {phase="yard-adjacent-defense",reason="both the cautious and physically open paths were blocked",
                        target=adjacent.ID,adjacent.BlueprintName,before,after=adjacent.GetStatValue("Hitpoints"),tick=Tick});
                    continue;
                }
                RouteDiagnostic("yard physical route",goal);
                Require(false,"a real walkable path remains to the chosen yard position");
            }
            Require(false,"bounded movement and close defense on this yard route");
        }

        IEnumerator YardMove(Cell target)
        {
            var zone=Zone;
            Require(SpatialQuery.DistanceToCell(zone,Player,target.X,target.Y)==1 && Safe(zone,target,0) && zone.CanPlaceFootprint(Player,target.X,target.Y),
                "yard step fits the real body, avoids unrelated traps, liquids and occupied tiles");
            yield return Paid(Tap(Direction(target.X-At.X,target.Y-At.Y)),"local","yard-native-ground-step");
            Require(Zone==zone && At==target,"the player actually took the requested yard step");
        }

        IEnumerator YardApproachSide(int side) => YardWalk(c=>c==TrapYardCell(side*4,0),YardOutside);

        IEnumerator YardService(string label)
        {
            yield return YardApproachSide(-1);
            var beam=TrapYardBeam;
            Require(Zone.GetEntityCell(beam)==TrapYardCell(-3,0),"original service beam still obstructs the alternative");
            yield return FieldworkAction(beam,HandlingPart.HaulCommand,"haul",label+"-grip");
            yield return CloseNormal();
            Require(DragSystem.GetDragged(Player)==beam,"the player has taken hold of the physical beam");
            var first=TrapYardCell(-5,0);var second=TrapYardCell(-5,-1);var gate=TrapYardCell(-3,0);
            yield return YardMove(first);yield return YardMove(second);
            yield return WorldAction(beam,HandlingPart.ReleaseCommand);yield return CloseNormal();
            Require(!DragSystem.IsDragging(Player) && Zone.GetEntityCell(beam)==first,"two ordinary service pulls leave the gate unblocked");
            yield return YardWalk(c=>c==gate,c=>YardOutside(c)||c==gate);
        }

        IEnumerator YardRecordDeath(Entity traveler,Cell origin,string action,string marker,int beforeEnergy,int beforeTick,int speed)
        {
            var rows=Window(marker);
            int endEnergy=_input.TurnManager.GetEnergy(traveler);
            bool clockVerified=DensityCampaignNativeEvidence.TryClock(rows,marker,traveler.ID,"local",beforeEnergy,endEnergy,Tick-beforeTick,speed,out var receipt);
            var harm=rows.Where(e=>e.Category=="damage" && e.Kind=="DamageDealt" && e.TargetId==traveler.ID).ToArray();
            var last=harm.LastOrDefault();
            _localInputs++;
            if(clockVerified) _completedTurns+=receipt.CompletedTurns;
            _windows.Add(new {label=action,kind="local",marker,beforeEnergy,afterEnergy=endEnergy,beforeTick,afterTick=Tick,clockVerified,receipt,rows});
            _observations.Add(new {phase="yard-traveler-fell",route=_yardActiveRoute,action,zone=Zone.ZoneID,traveler=traveler.ID,
                originX=origin?.X,originY=origin?.Y,startTick=_yardRouteTick,tick=Tick,elapsed=Tick-_yardRouteTick,
                hp=traveler.GetStatValue("Hitpoints"),checkpoint=_checkpointHash,trigger=_trapOwnerId,
                lethalSource=last.ActorId,lethalDamage=last.PayloadJson,damage=harm,clockVerified,cacheRecoveryPreviouslyVerified=_yardResults.ContainsKey(_yardActiveRoute)});
            Check(_yardActiveRoute+"_traveler_fell",false);
            yield return Capture("yard-"+_yardActiveRoute+"-traveler-fell");
            _yardTravelerFell=true;
        }

        IEnumerable<Diag.Entry> YardRows(int start)
        {
            return _windows.Skip(start).SelectMany(w=>(IEnumerable<Diag.Entry>)w.GetType().GetProperty("rows").GetValue(w));
        }

        IEnumerator YardTakeRoute(string state,bool service,bool informed)
        {
            string label=state+"_"+(service?"service":"front");
            _yardActiveRoute=label; _yardRouteTick=Tick;
            int startTick=Tick, startInputs=_localInputs, startHp=Player.GetStatValue("Hitpoints"), startWindow=_windows.Count;
            var cache=TrapYardCache;var goods=cache.GetPart<ContainerPart>().Contents.ToArray();
            var amounts=goods.GroupBy(i=>i.BlueprintName).ToDictionary(g=>g.Key,g=>g.Sum(Units));
            var forkPack=amounts.Keys.ToDictionary(bp=>bp,Packed);
            var owners=goods.Select(i=>new{i.ID,i.BlueprintName,units=Units(i)}).ToArray();
            bool armedAtStart=TrapOwner!=null;
            if(service) yield return YardService(label);
            else
            {
                yield return YardApproachSide(1);
                var plate=TrapYardCell(3,0);
                bool armedAtStep=TrapOwner!=null && Zone.GetEntityCell(TrapOwner)==plate;
                _observations.Add(new {phase="yard-wicket-before-step",label,armedAtStart,armedAtStep,tick=Tick,
                    hp=Player.GetStatValue("Hitpoints"),occupants=plate.Occupants.Select(e=>e.BlueprintName+"#"+e.ID).ToArray()});
                yield return Capture("yard-"+label+"-wicket");
                var old=_allowedMarker;
                try
                {
                    _allowedMarker=TrapOwner;
                    Require(Safe(Zone,plate,0),"wicket physically admits this body independently of all other hazards");
                    yield return YardWalk(c=>c==plate,c=>YardOutside(c)||c==plate);
                }
                finally {_allowedMarker=old;}
            }
            yield return YardWalk(c=>SpatialQuery.DistanceToCell(Zone,cache,c.X,c.Y)<=1);
            int walletBefore=TradeSystem.GetDrams(Player);
            var before=amounts.Keys.ToDictionary(bp=>bp,Packed);
            var packOwnersBefore=Player.GetPart<InventoryPart>().Objects.Where(i=>amounts.ContainsKey(i.BlueprintName))
                .Select(i=>new{i.ID,i.BlueprintName,units=Units(i)}).ToArray();
            Require(goods.All(i=>cache.GetPart<ContainerPart>().Contents.Contains(i) && i.GetPart<PhysicsPart>()?.InInventory==cache),
                "the exact source items remain contained and available immediately before collection");
            yield return Paid(DistrictTakeCache(cache,goods,"yard-"+label+"-original-contents"),"local","yard-"+label+"-take-original-cache");
            int elapsed=Tick-startTick,actions=_localInputs-startInputs, afterHp=Player.GetStatValue("Hitpoints");
            var damage=YardRows(startWindow).Where(e=>e.Category=="damage" && e.Kind=="DamageDealt")
                .Select(e=>{var payload=JObject.Parse(e.PayloadJson);return new {source=e.ActorId,target=e.TargetId,
                    amount=(payload["ActualDamage"]??payload["amount"])?.Value<int>()??0};}).ToArray();
            int hit=damage.Where(d=>d.source==_trapOwnerId && d.target==Player.ID).Sum(d=>d.amount);
            var after=amounts.Keys.ToDictionary(bp=>bp,Packed);
            var packOwnersAfter=Player.GetPart<InventoryPart>().Objects.Where(i=>amounts.ContainsKey(i.BlueprintName))
                .Select(i=>new{i.ID,i.BlueprintName,units=Units(i)}).ToArray();
            // TakeFromContainerCommand redeems each physical GoldCoin for five drams. Other
            // units either remain original pack owners or merge into positive existing stacks.
            int coins=amounts.TryGetValue("GoldCoin",out int gold)?gold:0;
            int walletAfter=TradeSystem.GetDrams(Player);
            var sourceAfter=goods.Select(i=>new {i.ID,i.BlueprintName,units=Units(i),carried=Owns(Player,i),
                graphCopies=CountGraphId(i.ID),holder=i.GetPart<PhysicsPart>()?.InInventory?.ID,
                zone=i.SpatialZone?.ZoneID,stackable=i.HasPart<StackerPart>()}).ToArray();
            bool custody=cache.GetPart<ContainerPart>().Contents.Count==0 && walletAfter==walletBefore+coins*5
                && amounts.All(q=>after[q.Key]==before[q.Key]+(q.Key=="GoldCoin"?0:q.Value))
                && sourceAfter.All(s=>s.carried?s.graphCopies==1 && s.holder==Player.ID && s.units>0:
                    s.graphCopies==0 && s.holder==null && s.zone==null && (s.units==0 || !s.stackable && s.BlueprintName=="GoldCoin"));
            _observations.Add(new {phase="yard-policy-result",label,informed,zone=Zone.ZoneID,armedAtStart,
                armedNow=TrapOwner!=null,tickStart=startTick,tickEnd=Tick,elapsed,actions,startHp,afterHp,
                spikeHarm=hit,damage,triggerId=_trapOwnerId,boardFired=YardBoard.GetPart<DispatchWicketIndicatorPart>().Fired,remainingTonics=Packed("HealingTonic"),stockTaken=owners,sourceAfter,walletBefore,walletAfter,coinUnits=coins,forkPack,packBefore=before,packAfter=after,packOwnersBefore,packOwnersAfter,custody});
            _yardResults[label]=new YardResult{Ticks=elapsed,SpikeHarm=hit};
            Check(label,custody && afterHp>0 && (state=="taut" && !service?hit>0:hit==0)
                && (service?Zone.GetEntityCell(TrapYardBeam)==TrapYardCell(-5,0):Zone.GetEntityCell(TrapYardBeam)==TrapYardCell(-3,0)));
            yield return Capture("yard-"+label+"-cache-recovered");
            if(hit>0 && afterHp<Player.GetStat("Hitpoints").Max && Packed("HealingTonic")>0)
            {
                var tonic=Player.GetPart<InventoryPart>().Objects.First(i=>i.BlueprintName=="HealingTonic");
                yield return Paid(ItemAction(tonic,"ApplyTonic"),"local","yard-treated-wicket-injury");
                _observations.Add(new {phase="yard-wrong-read-recovery",label,before=afterHp,after=Player.GetStatValue("Hitpoints"),
                    tonics=Packed("HealingTonic"),custody});
            }
            _yardActiveRoute=null;
        }
    }
}
