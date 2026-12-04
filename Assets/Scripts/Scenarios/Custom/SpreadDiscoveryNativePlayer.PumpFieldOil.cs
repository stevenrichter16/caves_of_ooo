using System;
using System.Collections;
using System.Linq;
using CavesOfOoo.Core;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        // The formal journey owns a different original game instant from the
        // matched tray experiment. Discover the genuine container and fitting again.
        string _fieldOilTray, _fieldOilHead, _fieldOilOutlet;

        void FieldOilRecord(string stage,string note=null)
        {
            var here=Manager.CachedZones.TryGetValue(PumpTown,out var town)?town:null;
            var tray=here?.GetReadOnlyEntities().SingleOrDefault(e=>e.ID==_fieldOilTray);
            var outlet=here?.GetReadOnlyEntities().SingleOrDefault(e=>e.ID==_fieldOilOutlet);
            var torch=PumpBag(PumpLamp);
            _observations.Add(new {phase="pump-field-workshop",stage,note,tick=Tick,player=Player.ID,alive=CartAlive,
                location=Zone.ZoneID,at=At?.X+","+At?.Y,hp=Player.GetStatValue("Hitpoints"),cash=TradeSystem.GetDrams(Player),
                tonics=Packed("HealingTonic"),food=Packed("DriedMeat"),head=_fieldOilHead,carriedHead=PumpBag(_fieldOilHead)?.ID,
                tray=_fieldOilTray,trayOil=tray?.GetPart<ContainedLiquidSourcePart>()?.Volume,
                buried=tray?.GetPart<ContainerPart>()?.Contents.Select(i=>i.ID+" "+i.BlueprintName).ToArray(),
                oilOutlet=_fieldOilOutlet,outletRemaining=outlet?.GetPart<LiquidPoolPart>()?.Volume ?? 0,
                pump=PumpBag(PumpHandle)?.ID,still=PumpBag(PumpStill)?.ID,torch=torch?.ID,torchFuel=torch?.GetPart<FuelPart>()?.FuelMass,
                flasks=new[]{PumpMire,PumpBrine}.Select(id=>new{id,liquid=PumpVessel(id)?.LiquidId,units=PumpVessel(id)?.Volume}).ToArray(),
                nearby=CartAlive?Threats(Zone).Where(e=>Zone.GetEntityCell(e)?.IsVisible==true).OrderBy(e=>SpatialQuery.Distance(Zone,Player,e)).Take(4)
                    .Select(e=>new{e.ID,e.BlueprintName,range=SpatialQuery.Distance(Zone,Player,e)}).ToArray():null,
                local=_localInputs,map=_mapSteps,recent=MessageLog.GetRecent(8).ToArray()});
            WriteReport();
        }

        IEnumerator FieldOilProvisions()
        {
            // Survey of the earned graph found a public workshop chest. Stock
            // and access must be real on this generation; shops need no subsidy.
            var chest=Zone.GetCell(29,4)?.Objects.FirstOrDefault(e=>e.BlueprintName=="Chest" && e.GetPart<ContainerPart>() is {IsLocked:false} && !e.HasTag("Owned")
                && e.GetPart<ContainerPart>().Contents.Any(i=>i.BlueprintName=="HealingTonic" && !i.HasTag("Owned")));
            if(chest==null){FieldOilRecord("no available workshop provision chest");yield break;}
            yield return WheelWalk(c=>SpatialQuery.DistanceToCell(Zone,chest,c.X,c.Y)<=1,"workshop-provisions");
            if(!CartAlive || _wheelStop!=null){FieldOilRecord("provision approach ended",_wheelStop);yield break;}
            var box=chest.GetPart<ContainerPart>();
            foreach(string bp in new[]{"HealingTonic","DriedMeat"})
            {
                var unit=box.Contents.FirstOrDefault(i=>i.BlueprintName==bp && !i.HasTag("Owned"));
                if(unit==null)continue;
                string id=unit.ID;
                yield return Paid(PeatTakeOnly(chest,unit,"field-provision-"+bp),"local","field-take-public-"+bp);
                FieldOilRecord("workshop supplies",chest.ID+" supplied "+id+" "+bp);
                if(!CartAlive)yield break;
            }
            if(Player.GetStatValue("Hitpoints")<Player.GetStat("Hitpoints").Max && Packed("HealingTonic")>0)
            {
                var dose=CartStock().First(i=>i.BlueprintName=="HealingTonic");
                yield return WheelMedicine("field-workshop-recovery",dose);
                FieldOilRecord("workshop provision used",dose.ID);
            }
        }

        bool FieldOilCargo()=>PumpBag(_fieldOilHead)?.BlueprintName=="CinderhookAxeHeadComponent" && PumpBag(PumpHandle)!=null
            && PumpBag(PumpLamp)!=null && PumpBag(PumpStill)!=null && PumpVessel(PumpMire) is {LiquidId:"oil",Volume:12}
            && PumpVessel(PumpBrine) is {LiquidId:"brine",Volume:12};

        IEnumerator PumpFieldOilJourney()
        {
            string bank=Zone.ZoneID;
            Require(bank=="Overworld.19.7.0" && PumpVessel(PumpMire) is {Volume:0} && PumpVessel(PumpBrine) is {LiquidId:"brine",Volume:12}
                && PumpBag(PumpHandle)!=null && PumpBag(PumpLamp)!=null,"original Causeway traveler and actual empty flask");
            FieldOilRecord("original westbound departure");
            // Leaving an exposed bank comes before eating. The first atlas
            // step may still give nearby wildlife its normal attack.
            yield return WetHurlerUntilDeath(TravelSurface(PumpTown),Player);
            if(!CartAlive){FieldOilRecord("fell westbound before workshop");yield break;}
            yield return FieldOilProvisions();
            if(!CartAlive)yield break;
            var tray=Zone.GetReadOnlyEntities().SingleOrDefault(e=>e.BlueprintName=="CinderholdOilRecoveryTray");
            _fieldOilTray=tray?.ID;
            var head=tray?.GetPart<ContainerPart>()?.Contents.SingleOrDefault(e=>e.BlueprintName=="CinderhookAxeHeadComponent");
            _fieldOilHead=head?.ID;
            if(tray==null || head==null){FieldOilRecord("workshop has no original salvage");yield break;}
            yield return WheelWalk(c=>PumpTraySide(tray,c),"field-workshop-tray");
            if(!CartAlive || _wheelStop!=null){FieldOilRecord("tray approach ended",_wheelStop);yield break;}
            yield return WorldAction(tray,"Examine");yield return CutbankReadAndClose("field-workshop-tray-reader");
            FieldOilRecord("read the actual maintenance tray",_readerText);
            string prefix="PumpLiquid|"+tray.ID+"|";
            yield return PumpLessonOpen(tray,prefix,WorldMenuLayout.PumpLiquid,"field-oil-tray");
            var stroke=SillMenu.FirstOrDefault(a=>!a.IsDisabled && a.Via?.ID==PumpHandle && a.Command.StartsWith(prefix,StringComparison.Ordinal)
                && a.Command.Split('|') is string[] f && f.Length>=4 && int.TryParse(f[2],out int x) && int.TryParse(f[3],out int y) && PumpPoolAt(x,y)==0);
            bool fresh=stroke!=null && tray.GetPart<ContainedLiquidSourcePart>() is {LiquidId:"oil",Volume:12} && PumpVessel(PumpMire).Volume==0;
            Check("field_oil_tray",fresh);
            if(!fresh){FieldOilRecord("no true untouched source and bare outlet");yield return CloseNormal();yield break;}
            var address=stroke.Command.Split('|');int ox=int.Parse(address[2]),oy=int.Parse(address[3]);
            yield return Paid(MenuAction(stroke.Command),"local","field-workshop-stroke");
            if(!CartAlive){FieldOilRecord("fell after workshop stroke");yield break;}
            var pool=Zone.GetCell(ox,oy).Objects.SingleOrDefault(e=>e.GetPart<LiquidPoolPart>() is {LiquidId:"oil",Volume:12});
            _fieldOilOutlet=pool?.ID;
            FieldOilRecord("physical outlet after stroke",ox+","+oy);
            if(pool==null || tray.GetPart<ContainedLiquidSourcePart>().Volume!=0 || !tray.GetPart<ContainerPart>().Contents.Contains(head))yield break;
            yield return Paid(PeatTakeOnly(tray,head,"field-oil-fitting"),"local","field-take-original-workshop-head");
            if(!CartAlive){FieldOilRecord("fell with workshop fitting");yield break;}
            string fill="FillLiquidVessel|"+pool.ID+"|oil";
            yield return PumpLessonOpen(pool,fill,ToolGroups.Fill,"field-oil-outlet");
            var transfer=SillMenu.SingleOrDefault(a=>!a.IsDisabled && a.Via?.ID==PumpMire && a.Command==fill);
            if(transfer==null){FieldOilRecord("withdrawal from outlet unavailable");yield return CloseNormal();yield break;}
            yield return Paid(MenuAction(transfer.Command),"local","field-fill-earned-flask-from-outlet");
            if(!CartAlive){FieldOilRecord("fell after filling the original flask");yield break;}
            FieldOilRecord("head and workshop oil secured");
            if(!FieldOilCargo() || PumpGround(_fieldOilOutlet)!=null || PumpPoolAt(ox,oy)!=0)yield break;
            yield return PumpLessonBank("pump-oil-carried");
            bool settled=FieldOilCargo() && PumpGround(_fieldOilOutlet)==null && PumpGround(_fieldOilTray)?.GetPart<ContainedLiquidSourcePart>()?.Volume==0;
            Check("field_oil_carried",settled);
            if(!settled){FieldOilRecord("disk cargo mismatch");yield break;}
            yield return WetHurlerUntilDeath(TravelSurface(bank),Player);
            bool returned=CartAlive && Zone.ZoneID==bank && FieldOilCargo();
            FieldOilRecord(returned?"returned to original Causeway with oil and brine":"return interrupted");
            Check("field_oil_return",returned);yield return Capture("field-oil-causeway");
        }
    }
}
