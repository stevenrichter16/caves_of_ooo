using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        sealed class CollectorMedicineAim
        {
            public Cell Cursor;
            public bool Ground;
            public ThrowPreview Preview;
            public int Incidental;
            public int Enemy;
            public int Offset;
        }

        bool CollectorMedicineTouches(ThrowPreview preview,Entity owner)
        {
            if(owner==null || WetHurlerDead(owner))return false;
            return preview.Trace.HitEntity==owner || preview.Splash.Any(c=>ThrowTrajectory.IsKnownOwner(c,owner));
        }

        CollectorMedicineAim CollectorMedicineShot(Entity bird,Entity guard,Entity tonic,bool focused)
        {
            var patient=Zone.GetEntityCell(bird);
            if(!ThrowTrajectory.IsKnownOwner(patient,bird))return null;
            int range=HandlingService.GetThrowRange(Player,tonic);
            var origin=At;
            CollectorMedicineAim best=null;
            for(int y=Math.Max(0,origin.Y-range);y<=Math.Min(Zone.Height-1,origin.Y+range);y++)
            for(int x=Math.Max(0,origin.X-range);x<=Math.Min(Zone.Width-1,origin.X+range);x++)
            {
                var cell=Zone.GetCell(x,y);
                if(!cell.IsVisible || !cell.Explored || cell==origin)continue;
                var ordinary=ThrowTrajectory.ResolveIntent(Zone,Player,x,y,knownOnly:true);
                foreach(bool ground in ordinary.Kind==ThrowAimKind.Entity ? new[]{false,true} : new[]{false})
                {
                    var intent=ground?ThrowIntent.Ground(x,y):ordinary;
                    var preview=ThrowPreview.Build(Zone,Player,tonic,intent,range,focused,false);
                    if(preview.Trace.Uncertain || preview.Trace.BurstCell==null || !CollectorMedicineTouches(preview,bird))continue;
                    var owners=preview.Splash.SelectMany(c=>c.Occupants.Where(e=>ThrowTrajectory.IsKnownOwner(c,e)))
                        .Concat(new[]{preview.Trace.HitEntity}).Where(e=>e!=null && e!=bird && e.HasTag("Creature") && !WetHurlerDead(e)).Distinct();
                    var shot=new CollectorMedicineAim{Cursor=cell,Ground=ground,Preview=preview,
                        Enemy=CollectorMedicineTouches(preview,guard)?1:0,Incidental=owners.Count(),
                        Offset=AIHelpers.ChebyshevDistance(x,y,patient.X,patient.Y)};
                    // The ordinary arm considers every visible in-range ground aim,
                    // including an offset whose splash reaches the patient past a blocker.
                    if(best==null || shot.Enemy<best.Enemy || shot.Enemy==best.Enemy && (shot.Incidental<best.Incidental ||
                        shot.Incidental==best.Incidental && shot.Offset<best.Offset))best=shot;
                    if(best.Enemy==0 && best.Incidental==0 && best.Offset==0)return best;
                }
            }
            return best;
        }

        IEnumerator CollectorMedicineTrial(Entity bird,Entity guard,Entity home,Entity tool,bool focused)
        {
            string arm=focused?"focused":"broad",label="collector-"+arm+"-medicine";
            string check="collector_"+arm+"_medicine_trial";
            var role=bird?.GetPart<SpreadCollectorPart>();
            Require(role!=null && home!=null && tool!=null && role.Home==home && role.Target==tool && guard!=null
                && At.X==0 && At.Y==14,"the paired collector trial begins at its western entry with the actual bird, guard, tool and home");
            var medicine=Player.GetPart<InventoryPart>().Objects.SingleOrDefault(i=>i.BlueprintName=="HealingTonic" && Owns(Player,i));
            Require(medicine!=null && Units(medicine)==1 && medicine.GetPart<TonicPart>()?.HasThrowablePayload()==true
                && ThrowingRules.CanFocus(Player,medicine)==focused,"the arm uses its one real paid healing tonic and actual learned capability");
            string itemId=medicine.ID,skills=WetHurlerSkills();
            int beforeUnits=Packed("HealingTonic"),startTick=Tick,local=_localInputs,window=_windows.Count;
            int patientStart=bird.GetStatValue("Hitpoints"),guardStart=guard.GetStatValue("Hitpoints"),playerStart=Player.GetStatValue("Hitpoints");
            int postDeposit=0,moves=0,waits=0,woundedTurns=0,legalTurns=0;
            bool thrown=false,applied=false,guardDosed=false;
            string reason="twenty-four paid decisions exhausted";
            var history=new List<object>();
            for(int turn=0;turn<=24;turn++)
            {
                if(WetHurlerDead(Player)){reason="traveler fell";break;}
                if(WetHurlerDead(bird)){reason="bird died";break;}
                if(role.Phase==SpreadCollectorPhase.Stopped){reason="collector stopped";break;}
                var b=Zone.GetEntityCell(bird);
                bool seen=b!=null && ThrowTrajectory.IsKnownOwner(b,bird);
                bool wounded=bird.GetStatValue("Hitpoints")<bird.GetStat("Hitpoints").Max;
                bool delivered=role.Phase==SpreadCollectorPhase.Deposited;
                history.Add(new{tick=Tick,player=Zone.GetEntityPosition(Player).ToString(),bird=Zone.GetEntityPosition(bird).ToString(),
                    patientHp=bird.GetStatValue("Hitpoints"),guardHp=guard.GetStatValue("Hitpoints"),seen,wounded,
                    phase=role.Phase.ToString(),role.Actions,holder=CollectorHolder(tool.ID,home.ID),postDeposit});
                if(turn==24)break;
                if(seen && wounded && !thrown)
                {
                    woundedTurns++;
                    var shot=CollectorMedicineShot(bird,guard,medicine,focused);
                    if(shot!=null)
                    {
                        legalTurns++;
                        yield return ItemAction(medicine,"throw");
                        Require(State=="ThrowTargeting","the ordinary healing tonic opens the native throw cursor");
                        var pending=Field(_input,"_pendingThrowTarget");
                        Require(ReferenceEquals(Field(pending,"Item"),medicine),"the native cursor retains the exact purchased bottle");
                        var cursor=(WorldCursorState)Field(_input,"_worldCursorState");
                        if(focused)yield return Tap(Key.F);
                        if(shot.Ground!=cursor.ThrowGroundAim)yield return Tap(Key.Tab);
                        for(int i=0;cursor.X!=shot.Cursor.X || cursor.Y!=shot.Cursor.Y;i++)
                        {
                            Require(i<=HandlingService.GetThrowRange(Player,medicine)+1,"finite paid-medicine aiming distance");
                            yield return Tap(Direction(shot.Cursor.X-cursor.X,shot.Cursor.Y-cursor.Y));
                        }
                        var visible=cursor.ThrowPreview;
                        Require(cursor.ThrowFocused==focused && visible!=null && !visible.Trace.Uncertain
                            && visible.Trace.BurstCell==shot.Preview.Trace.BurstCell && visible.Trace.HitEntity==shot.Preview.Trace.HitEntity
                            && visible.Splash.SequenceEqual(shot.Preview.Splash) && CollectorMedicineTouches(visible,bird)
                            && !WetHurlerDead(bird) && bird.GetStatValue("Hitpoints")<bird.GetStat("Hitpoints").Max,
                            "live UI preview matches the selected known impact and covers this still-injured original bird");
                        int hpBefore=bird.GetStatValue("Hitpoints"),enemyBefore=guard.GetStatValue("Hitpoints");
                        int serial=MessageLog.NextSerialValue,throwWindow=_windows.Count;
                        string phase=role.Phase.ToString();
                        _observations.Add(new{phase="collector-medicine-preview",arm,medicine=itemId,tick=Tick,sourceUnits=Units(medicine),
                            range=HandlingService.GetThrowRange(Player,medicine),x=cursor.X,y=cursor.Y,cursor.ThrowGroundAim,cursor.ThrowFocused,
                            visible.Description,target=bird.ID,enemy=guard.ID,hpBefore,enemyBefore,during=phase,afterDeposit=delivered,
                            firstContact=visible.Trace.HitEntity?.ID,burst=visible.Trace.BurstCell.ToString(),
                            splash=visible.Splash.Select(c=>new{c.X,c.Y}).ToArray(),shot.Offset,guardInKnownFootprint=shot.Enemy!=0,otherOwners=shot.Incidental});
                        yield return Capture(label+"-preview");
                        yield return Paid(Tap(Key.Enter),"local",label+"-throw");
                        thrown=true;
                        var doses=YardRows(throwWindow).Where(e=>e.Category=="event" && e.Kind=="TonicApplied" && e.ActorId==Player.ID
                            && Newtonsoft.Json.Linq.JObject.Parse(e.PayloadJson)["item"]?.ToString()==itemId).ToArray();
                        applied=doses.Any(e=>e.TargetId==bird.ID);guardDosed=doses.Any(e=>e.TargetId==guard.ID);
                        _observations.Add(new{phase="collector-native-medicine",arm,tick=Tick,itemId,beforeUnits,afterUnits=Packed("HealingTonic"),
                            hpBefore,birdAfter=bird.GetStatValue("Hitpoints"),enemyBefore,enemyAfter=guard.GetStatValue("Hitpoints"),applied,guardDosed,
                            healthMessages=MessageLog.GetRecentEntries(128).Where(e=>e.Serial>=serial && e.Text.Contains(" heals ")).Select(e=>e.Text).ToArray(),
                            doses,jobBefore=phase,jobAfter=role.Phase.ToString(),afterDeposit=delivered,holder=CollectorHolder(tool.ID,home.ID)});
                        continue;
                    }
                }
                if(delivered && postDeposit>=3){reason="three paid post-deposit observations completed";break;}
                int desired=Math.Max(2,Math.Min(7,HandlingService.GetThrowRange(Player,medicine)-2));
                bool NeedAngle=seen && wounded && !thrown;
                bool Near(Cell c)=>SpatialQuery.DistanceToCell(Zone,bird,c.X,c.Y)<=desired;
                bool NextPosition(Cell c)=>Near(c) && (!NeedAngle || c!=At && c.IsVisible && c.Explored &&
                    SpatialQuery.DistanceToCell(Zone,bird,c.X,c.Y)<SpatialQuery.Distance(Zone,Player,bird)
                    && AIHelpers.HasLineOfSight(Zone,c.X,c.Y,b.X,b.Y));
                var route=!thrown && seen && (!Near(At) || NeedAngle) ? PathTo(NextPosition,c=>c!=Zone.GetEntityCell(home) && c!=Zone.GetEntityCell(tool)) : null;
                if(route!=null && route.Count>0 && (!delivered || NeedAngle))
                {
                    var step=route[0];
                    yield return Paid(Tap(Direction(step.x-At.X,step.y-At.Y)),"local",label+"-approach");
                    Require(WetHurlerDead(Player) || At==Zone.GetCell(step.x,step.y),"the actual approach moved through an open square");
                    moves++;
                    if(delivered)postDeposit++;
                }
                else
                {
                    yield return Paid(Tap(Key.Period),"local",label+"-observe");
                    waits++;
                    if(delivered)postDeposit++;
                }
            }
            int finalUnits=Packed("HealingTonic");
            bool conserved=thrown ? finalUnits==beforeUnits-1 && !Owns(Player,medicine) && CountGraphId(itemId)==0
                : finalUnits==beforeUnits && Owns(Player,medicine) && CountGraphId(itemId)==1;
            _observations.Add(new{phase="collector-medicine-outcome",arm,reason,thrown,opportunity=legalTurns>0,woundedTurns,legalTurns,applied,guardDosed,
                boughtSource=itemId,beforeUnits,finalUnits,conserved,startTick,endTick=Tick,paid=_localInputs-local,moves,waits,postDeposit,
                playerStart,playerEnd=Player.GetStatValue("Hitpoints"),bird=bird.ID,patientStart,patientEnd=bird.GetStatValue("Hitpoints"),birdDead=WetHurlerDead(bird),
                guard=guard.ID,guardStart,guardEnd=guard.GetStatValue("Hitpoints"),guardDead=WetHurlerDead(guard),trip=role.Phase.ToString(),
                originalTool=tool.ID,originalHome=home.ID,holder=CollectorHolder(tool.ID,home.ID),copies=CountGraphId(tool.ID),history,
                events=YardRows(window).Where(e=>e.Kind=="CollectorProgress" || e.Kind=="DamageDealt" || e.Kind=="TonicApplied").ToArray()});
            Check(check,conserved && (!thrown || applied) && WetHurlerSkills()==skills && CountGraphId(tool.ID)==1);
            yield return Capture(label+"-outcome");
        }
    }
}
