using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using CavesOfOoo.Skills;
using Newtonsoft.Json.Linq;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        IEnumerator CollectorDrivingSource(Entity cudgel)
        {
            yield return Tap(Key.M);
            Require(State=="AbilityManagerOpen","Driving Throw opened from the native ability manager");
            var ability=Player.GetPart<SkillsPart>().GetSkill(ThrowingRules.Driving).ActivatedAbilityID;
            int row=AbilityManagerStateBuilder.Build(Player).Rows.ToList().FindIndex(r=>r.AbilityID==ability);
            Require(row>=0,"purchased Driving Throw has a current ability row");
            for(int n=0;_input.AbilityManagerUI.CursorIndex!=row;n++)
            {
                Require(n<100,"bounded Driving ability selection");
                yield return Tap(_input.AbilityManagerUI.CursorIndex<row?Key.DownArrow:Key.UpArrow);
            }
            yield return Tap(Key.Enter);
            Require(State=="ThrowPopupOpen","Driving Throw requests a real heavy source");
            var picker=Field(_input,"_throwPopup");
            var options=((IList)Field(picker,"Options")).Cast<object>().ToArray();
            int choice=Array.FindIndex(options,r=>ReferenceEquals(Field(r,"Item"),cudgel));
            Require(choice>=0,"actual equipped cudgel is offered by Driving Throw");
            for(int n=0;(int)Field(picker,"CursorIndex")!=choice;n++)
            {
                Require(n<100,"bounded equipped cudgel selection");
                yield return Tap((int)Field(picker,"CursorIndex")<choice?Key.DownArrow:Key.UpArrow);
            }
            yield return Tap(Key.Enter);
        }

        IEnumerator CollectorCudgelAim(Entity cudgel,Entity guard,bool driving)
        {
            if(driving)yield return CollectorDrivingSource(cudgel);
            else yield return ItemAction(cudgel,"throw");
            Require(State=="ThrowTargeting","the selected cudgel opens the physical targeting cursor");
            var pending=Field(_input,"_pendingThrowTarget");
            var mode=driving?ThrowMode.Driving:ThrowMode.Ordinary;
            Require(ReferenceEquals(Field(pending,"Item"),cudgel) && (ThrowMode)Field(pending,"Mode")==mode
                && !(bool)Field(pending,"GroundAim"),"the earned cudgel has its requested throw mode and body aim");
            var cursor=(WorldCursorState)Field(_input,"_worldCursorState");
            var target=Zone.GetEntityCell(guard);
            for(int n=0;cursor.X!=target.X || cursor.Y!=target.Y;n++)
            {
                Require(n<110,"bounded Driving Throw cursor travel");
                yield return Tap(cursor.X<target.X?Key.RightArrow:cursor.X>target.X?Key.LeftArrow:cursor.Y<target.Y?Key.DownArrow:Key.UpArrow);
            }
            Require(cursor.ThrowPreview?.Trace?.HitEntity==guard && CollectorKnownThrow(cudgel,guard),"native visible physical preview reaches the original marlback");
        }

        IEnumerator CollectorDrivingTrial(Entity bird,Entity guard,Entity home,Entity tool,bool driving=true)
        {
            var player=Player;var zone=Zone;var role=bird?.GetPart<SpreadCollectorPart>();
            var cudgel=HurlerHeavyPack().SingleOrDefault(i=>i.BlueprintName=="Cudgel" && i.GetPart<PhysicsPart>()?.Equipped==player);
            Require(role!=null && role.Home==home && role.Target==tool && guard?.BlueprintName=="MarlbackScrabbler"
                && (!driving || player.GetPart<SkillsPart>().HasSkill(ThrowingRules.Driving)) && cudgel!=null && HandlingService.GetWeight(cudgel)==8
                && Owns(player,cudgel),"original bird, salvage, home, guard and equipped weight-eight cudgel for the selected throw mode");
            string prefix=driving?"collector-driving-":"collector-cudgel-";
            int startingCooldown=ThrowingRules.CooldownRemaining(player,ThrowingRules.Driving),cooldownAfterShot=-1;
            bool ownsDriving=player.GetPart<SkillsPart>().HasSkill(ThrowingRules.Driving);
            int startTick=Tick,startActions=_localInputs,startWindow=_windows.Count,startTonics=Packed("HealingTonic");
            string startingStats=Stats(player),startGear=Gear(player);
            int originalBirdHp=bird.GetStatValue("Hitpoints"),originalGuardHp=guard.GetStatValue("Hitpoints");
            int initialSerial=player.GetPart<ThrowingStatePart>()?.ThrowSerial??0;
            int approaches=0,waits=0,shotTick=-1,strikeDamage=0;
            int postDeposit=0;
            int? depositTick=null,depositBirdHp=null,depositGuardHp=null;
            int shotBirdDistance=-1,pushedBirdDistance=-1;
            bool attempted=false,committed=false,pushed=false,killedByTraveler=false,impactVerified=false,guardForcedDuringHit=false;
            string stop="bounded approach",shotResult="no paid throw",followup="not begun";
            var actions=new List<object>();var movements=new List<object>();
            var origin=At;var impact=zone.GetEntityCell(guard);
            void ObserveDeposit(int fromWindow,int birdHp,int guardHp)
            {
                if(depositTick.HasValue || role.Phase!=SpreadCollectorPhase.Deposited)return;
                // A guard may attack after the bird's deposit but before the
                // next player turn. Replay this one input's ordered HP receipts.
                foreach(var row in YardRows(fromWindow))
                {
                    if(row.Kind=="DamageDealt" && (row.TargetId==bird.ID || row.TargetId==guard.ID))
                    {
                        int hp=JObject.Parse(row.PayloadJson).Value<int>("hpAfter");
                        if(row.TargetId==bird.ID)birdHp=hp;else guardHp=hp;
                    }
                    if(row.Kind!="CollectorProgress" || row.ActorId!=bird.ID || row.TargetId!=tool.ID
                        || JObject.Parse(row.PayloadJson).Value<string>("reason")!="deposited")continue;
                    depositTick=row.Turn;depositBirdHp=birdHp;depositGuardHp=guardHp;
                    _observations.Add(new{phase=prefix+"deposit",tick=row.Turn,traceId=row.TraceId,birdId=bird.ID,
                        birdHp,birdAlive=birdHp>0,guardId=guard.ID,guardHp,playerBoundaryTick=Tick,
                        boundaryBirdHp=bird.GetStatValue("Hitpoints"),boundaryGuardHp=guard.GetStatValue("Hitpoints"),
                        homeId=home.ID,toolId=tool.ID,holder=CollectorHolder(tool.ID,home.ID)});
                    break;
                }
            }
            for(int n=0;n<24;n++)
            {
                if(WetHurlerDead(player)){stop="traveler died";break;}
                if(WetHurlerDead(guard)){stop="guard already dead";break;}
                if(CollectorTripEnded(bird,role)){stop="bird trip ended before a shot";break;}
                if(CollectorKnownThrow(cudgel,guard))
                {
                    stop="first clear disclosed shot";
                    int beforeInputs=_localInputs,beforeEnergy=Energy,birdBefore=bird.GetStatValue("Hitpoints"),guardBefore=guard.GetStatValue("Hitpoints");
                    int shotWindow=_windows.Count,messageSerial=MessageLog.NextSerialValue;
                    var cursorBefore=At;origin=At;impact=zone.GetEntityCell(guard);shotTick=Tick;
                    yield return CollectorCudgelAim(cudgel,guard,driving);
                    Require(Tick==shotTick && Energy==beforeEnergy && _localInputs==beforeInputs && At==cursorBefore,"native aiming was free");
                    var preview=((WorldCursorState)Field(_input,"_worldCursorState")).ThrowPreview;
                    var expected=zone.GetCell(impact.X+Math.Sign(impact.X-origin.X),impact.Y+Math.Sign(impact.Y-origin.Y));
                    shotBirdDistance=SpatialQuery.Distance(zone,bird,guard);
                    // Forced movement is observed inside the native hit, before
                    // the guard can take its own scheduled step back.
                    void Moved(Entity who,Zone where,int ox,int oy,int nx,int ny,bool forced)
                    {
                        if(where!=zone || (who!=guard && who!=bird))return;
                        bool duringHit=where.GetEntityCell(cudgel)==null && player.GetPart<ThrowingStatePart>()?.ThrowSerial==initialSerial+1;
                        if(who==guard && forced && duringHit)guardForcedDuringHit=true;
                        bool originalPush=who==guard && forced && duringHit && strikeDamage>0 && !WetHurlerDead(guard)
                            && ox==impact.X && oy==impact.Y && nx==expected?.X && ny==expected?.Y;
                        if(originalPush){pushed=true;pushedBirdDistance=SpatialQuery.Distance(zone,bird,guard);}
                        movements.Add(new{tick=Tick,id=who.ID,ox,oy,nx,ny,forced,duringHit,originalPush,guardHp=guard.GetStatValue("Hitpoints"),
                            birdHp=bird.GetStatValue("Hitpoints"),birdAt=zone.GetEntityPosition(bird).ToString()});
                    }
                    void Damage(Entity target,Entity from,Zone where,int amount,bool lethal)
                    {
                        if(where==zone && target==guard && from==player)strikeDamage+=amount;
                    }
                    void Death(Entity target,Entity killer,Zone where,int x,int y)
                    {
                        if(where==zone && target==guard && killer==player)killedByTraveler=true;
                    }
                    yield return Capture(driving?"collector-driving-cudgel-aim":"collector-cudgel-ordinary-aim");
                    attempted=true;
                    EntityVisualHooks.MovedCallback+=Moved;EntityVisualHooks.DamageCallback+=Damage;EntityVisualHooks.DeathCallback+=Death;
                    try{yield return Paid(Tap(Key.Enter),"local",prefix+"cudgel");}
                    finally{EntityVisualHooks.MovedCallback-=Moved;EntityVisualHooks.DamageCallback-=Damage;EntityVisualHooks.DeathCallback-=Death;}
                    ObserveDeposit(shotWindow,birdBefore,guardBefore);
                    int serial=player.GetPart<ThrowingStatePart>()?.ThrowSerial??0;
                    committed=serial==initialSerial+1 && _localInputs==beforeInputs+1;
                    cooldownAfterShot=ThrowingRules.CooldownRemaining(player,ThrowingRules.Driving);
                    var shotDamage=YardRows(shotWindow).Where(e=>e.Category=="damage").ToArray();
                    impactVerified=shotDamage.Any(e=>e.Kind=="ThrowHitRoll" && e.ActorId==player.ID && e.TargetId==guard.ID);
                    var messages=MessageLog.GetRecentEntries(60).Where(e=>e.Serial>=messageSerial).Select(e=>e.Text).ToArray();
                    shotResult=!committed?"uncommitted":killedByTraveler?"guard killed":pushed?"nonlethal outward displacement":
                        strikeDamage>0?"damage without confirmed outward displacement":messages.Any(s=>s.IndexOf("misses",StringComparison.OrdinalIgnoreCase)>=0)?"miss":"no positive damage confirmed";
                    var mark=cudgel.GetPart<ThrownRecoveryPart>();
                    actions.Add(new{action=driving?"Driving Throw":"ordinary equipped cudgel throw",before=shotTick,after=Tick,beforeEnergy,afterEnergy=Energy,serial,committed,shotResult,
                        guardBefore,guardAfter=guard.GetStatValue("Hitpoints"),birdBefore,birdAfter=bird.GetStatValue("Hitpoints"),
                        fromX=origin.X,fromY=origin.Y,impactX=impact.X,impactY=impact.Y,
                        predictedRestX=preview.Trace.RestCell?.X,predictedRestY=preview.Trace.RestCell?.Y,
                        expectedPushX=expected?.X,expectedPushY=expected?.Y,forcedMoves=movements.ToArray(),strikeDamage,shotBirdDistance,pushedBirdDistance,
                        impactOwner=guard.ID,toolId=tool.ID,cudgelId=cudgel.ID,landing=zone.GetEntityPosition(cudgel).ToString(),markedBy=mark?.ThrowerId,
                        recoverySerial=mark?.Serial,startingCooldown,cooldown=cooldownAfterShot,impactVerified,guardForcedDuringHit,
                        guardTarget=guard.GetPart<BrainPart>()?.Target?.ID,messages,damage=shotDamage});
                    break;
                }
                if(Threats(zone).Any(e=>e!=guard && SpatialQuery.Distance(zone,player,e)<=1)){stop="another enemy at contact";break;}
                var target=zone.GetEntityCell(guard);var birdAt=zone.GetEntityCell(bird);var previous=At;
                bool seen=ThrowTrajectory.IsKnownOwner(target,guard);
                int range=HandlingService.GetThrowRange(player,cudgel);
                bool Goal(Cell c)
                {
                    if(c==previous || !c.Explored || !c.IsVisible)return false;
                    if(!seen)return birdAt!=null && ThrowTrajectory.IsKnownOwner(birdAt,bird) && SpatialQuery.DistanceToCell(zone,bird,c.X,c.Y)<=2;
                    if(AIHelpers.ChebyshevDistance(c.X,c.Y,target.X,target.Y)>range)return false;
                    var line=LineTargeting.TraceFirstImpactToTarget(zone,player,c.X,c.Y,target.X,target.Y,range);
                    return line.HitEntity==guard && !line.BlockedBySolid;
                }
                var path=PathTo(Goal,clearance:0);
                if(path==null || path.Count==0){stop=seen?"no reachable clear firing angle":"no disclosed target or approach";break;}
                var step=path[0];int before=Tick,movementWindow=_windows.Count,previousBird=bird.GetStatValue("Hitpoints"),previousGuard=guard.GetStatValue("Hitpoints");
                yield return Paid(Tap(Direction(step.x-previous.X,step.y-previous.Y)),"local",prefix+"approach");
                ObserveDeposit(movementWindow,previousBird,previousGuard);
                approaches++;
                actions.Add(new{action="approach",before,after=Tick,fromX=previous.X,fromY=previous.Y,x=At?.X,y=At?.Y,
                    birdHp=bird.GetStatValue("Hitpoints"),guardHp=guard.GetStatValue("Hitpoints"),visibleGuard=seen,range});
            }
            while(!WetHurlerDead(player) && !CollectorTripEnded(bird,role) && waits<60)
            {
                if(Threats(zone).Any(e=>SpatialQuery.Distance(zone,player,e)<=1)){followup="interrupted by adjacent hostile";break;}
                int before=Tick,birdBefore=bird.GetStatValue("Hitpoints"),guardBefore=guard.GetStatValue("Hitpoints"),waitWindow=_windows.Count;
                yield return Paid(Tap(Key.Period),"local",prefix+"follow-through");waits++;
                ObserveDeposit(waitWindow,birdBefore,guardBefore);
                actions.Add(new{action="wait",before,after=Tick,birdBefore,birdAfter=bird.GetStatValue("Hitpoints"),actors=CollectorActors(),
                    graph=CollectorSnapshot(bird.ID,tool.ID,home.ID)});
            }
            if(WetHurlerDead(player))followup="traveler died";
            else if(CollectorTripEnded(bird,role))followup=WetHurlerDead(bird)?"bird died":role.Phase.ToString();
            else if(waits==60)followup="bounded wait";
            bool delivered=home.GetPart<ContainerPart>()?.Contents.Contains(tool)==true && tool.GetPart<PhysicsPart>()?.InInventory==home;
            string postReason=delivered?"three paid post-deposit observations completed":"no deposit";
            while(delivered && postDeposit<3)
            {
                if(WetHurlerDead(player) || WetHurlerDead(bird) || WetHurlerDead(guard)){postReason="traveler, bird or guard died";break;}
                if(Threats(zone).Any(e=>SpatialQuery.Distance(zone,player,e)<=1)){postReason="adjacent hostile interrupted observation";break;}
                int before=Tick;
                yield return Paid(Tap(Key.Period),"local",prefix+"post-deposit");
                postDeposit++;
                actions.Add(new{action="post-deposit wait",postDeposit,before,after=Tick,birdHp=bird.GetStatValue("Hitpoints"),
                    birdAlive=!WetHurlerDead(bird),guardHp=guard.GetStatValue("Hitpoints"),guardAt=zone.GetEntityPosition(guard).ToString(),
                    guardTarget=guard.GetPart<BrainPart>()?.Target?.ID,playerHp=player.GetStatValue("Hitpoints")});
            }
            var all=YardRows(startWindow).ToArray();
            int finalCooldown=ThrowingRules.CooldownRemaining(player,ThrowingRules.Driving);
            _observations.Add(new{phase=prefix+"outcome",driving,ownsDriving,stop,shotResult,followup,attempted,committed,pushed,killedByTraveler,strikeDamage,
                impactVerified,startingCooldown,cooldownAfterShot,finalCooldown,guardForcedDuringHit,guardTarget=guard.GetPart<BrainPart>()?.Target?.ID,
                shotTick,shotBirdDistance,pushedBirdDistance,depositTick,depositBirdHp,depositGuardHp,postDeposit,postReason,
                startTick,endTick=Tick,paidInputs=_localInputs-startActions,approaches,waits,
                playerId=player.ID,startingStats,finalStats=Stats(player),startGear,finalGear=Gear(player),startTonics,finalTonics=Packed("HealingTonic"),
                birdId=bird.ID,originalBirdHp,birdHp=bird.GetStatValue("Hitpoints"),birdAlive=!WetHurlerDead(bird),guardId=guard.ID,originalGuardHp,
                guardHp=guard.GetStatValue("Hitpoints"),guardDead=WetHurlerDead(guard),homeId=home.ID,toolId=tool.ID,delivered,cudgelId=cudgel.ID,
                landing=zone.GetEntityPosition(cudgel).ToString(),cudgelCopies=CountGraphId(cudgel.ID),ownsCudgel=Owns(player,cudgel),actions,
                graph=CollectorSnapshot(bird.ID,tool.ID,home.ID),progress=all.Where(e=>e.Kind=="CollectorProgress").ToArray(),
                birdDamage=all.Where(e=>e.Category=="damage" && e.Kind=="DamageDealt" && e.TargetId==bird.ID).ToArray()});
            bool modeVerified=driving || startingCooldown==0 && finalCooldown==0 && !guardForcedDuringHit
                && (!attempted || impactVerified && cooldownAfterShot==0);
            Check(driving?"collector_driving_trial":"collector_cudgel_trial",(!attempted || committed) && modeVerified
                && CountGraphId(tool.ID)==1 && (!delivered || depositTick.HasValue)
                && (_localInputs-startActions)==approaches+waits+postDeposit+(committed?1:0));
        }
    }
}
