using System;
using System.Collections;
using System.Linq;
using CavesOfOoo.Core;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        string _trayFixture, _trayOriginalHead;

        Entity TrayOwner => PumpGround(_trayFixture);
        Entity TrayBuried => TrayOwner?.GetPart<ContainerPart>()?.Contents.SingleOrDefault(e => e.ID == _trayOriginalHead);
        int TrayOil => TrayOwner?.GetPart<ContainedLiquidSourcePart>()?.Volume ?? -1;
        bool TrayHeadInPack => PumpBag(_trayOriginalHead) is Entity e && Owns(Player,e);
        int TrayOilOnBody => Player.GetPart<StatusEffectsPart>()?.GetAllEffects().OfType<LiquidCoveredEffect>()
            .Where(e=>e.LiquidId=="oil").Sum(e=>e.Amount) ?? 0;

        void TrayObserve(string stage, string detail = null)
        {
            var lamp=PumpBag(PumpLamp);
            _observations.Add(new {phase="cinderhold-tray-arm",stage,detail,tick=Tick,localInputs=_localInputs,zone=Zone.ZoneID,
                at=At?.X+","+At?.Y,hp=Player.GetStatValue("Hitpoints"),cash=TradeSystem.GetDrams(Player),actor=Player.ID,
                pump=PumpBag(PumpHandle)?.ID,tray=_trayFixture,oilInTray=TrayOil,head=_trayOriginalHead,buried=TrayBuried!=null,headCarried=TrayHeadInPack,
                bodyOil=TrayOilOnBody,coats=Player.GetPart<StatusEffectsPart>()?.GetAllEffects().OfType<LiquidCoveredEffect>().Select(e=>new{e.LiquidId,e.Amount}).ToArray(),
                flasks=new[]{PumpMire,PumpBrine}.Select(id=>new{id,liquid=PumpVessel(id)?.LiquidId,units=PumpVessel(id)?.Volume}).ToArray(),
                torch=lamp?.ID,fuel=lamp?.GetPart<FuelPart>()?.FuelMass,maximum=lamp?.GetPart<FuelPart>()?.MaxFuel,
                lit=lamp?.GetPart<LightSourcePart>()?.Enabled,
                nearbyLiquids=Zone.GetReadOnlyEntities().Where(e=>e.HasPart<LiquidPoolPart>() && SpatialQuery.Distance(Zone,Player,e)<=3)
                    .Select(e=>new{e.ID,at=Zone.GetEntityPosition(e).ToString(),liquid=e.GetPart<LiquidPoolPart>().LiquidId,units=e.GetPart<LiquidPoolPart>().Volume}).ToArray(),
                recent=MessageLog.GetRecent(8).ToArray()});
            WriteReport();
        }

        bool TrayOriginal() => Zone.ZoneID==PumpTown && TrayOwner!=null && PumpTraySide(TrayOwner,At) && Zone.GetEntityPosition(TrayOwner)==(58,5)
            && TrayOil==12 && TrayBuried?.BlueprintName=="CinderhookAxeHeadComponent" && !TrayHeadInPack && PumpBag(PumpHandle)!=null
            && PumpVessel(PumpMire) is {LiquidId:"bog-mire",Volume:4} && PumpVessel(PumpBrine) is {LiquidId:"brine",Volume:12};

        IEnumerator TrayRewind(string path,string hash,string meta,string signature)
        {
            _wetHurlerLoadingDeath=!CartAlive;
            yield return RestoreAcidFork(path,hash,meta);
            _wetHurlerLoadingDeath=false;
            Require(TrayOriginal() && signature==PumpHistory(),"identical paid arrival, original fitting, two occupied flasks and untouched tray");
        }

        IEnumerator TrayReachArm()
        {
            int start=Tick;
            yield return PumpLessonOpen(TrayOwner,"RecoverThroughLiquid|",null,"tray-wet-choice");
            var reach=SillMenu.SingleOrDefault(r=>!r.IsDisabled && r.Command.StartsWith("RecoverThroughLiquid|"+_trayOriginalHead+"|"+_trayFixture+"|",StringComparison.Ordinal));
            Require(reach!=null,"the tray offers a real reach through all twelve oil for its original fitting");
            yield return Paid(MenuAction(reach.Command),"local","tray-reach-through-oil");
            TrayObserve("reach after one paid input",reach.Display);
            if(!CartAlive)yield break;
            bool secured=TrayHeadInPack && TrayBuried==null && TrayOil==12 && Tick>start;
            yield return Paid(Tap(Key.Period),"local","tray-reach-paid-wait");
            TrayObserve("reach after a second paid input","one ordinary wait for comparison to pumping and taking");
            if(!CartAlive)yield break;
            bool unchanged=PumpVessel(PumpMire) is {LiquidId:"bog-mire",Volume:4} && PumpVessel(PumpBrine) is {LiquidId:"brine",Volume:12};
            Check("tray_reach",secured && unchanged && TrayHeadInPack && TrayOil==12);
            Require(secured && unchanged,"the one-action recovered head, remaining oil and undisturbed flasks survive the wait");
            if(TrayOilOnBody>0)
            {
                yield return Paid(Tap(Key.Period),"local","tray-reach-observe-dry-down");
                TrayObserve("reach after a third paid input","second wait to measure surviving oil");
                if(!CartAlive)yield break;
            }
            yield return PumpLessonBank("tray-wet");
        }

        IEnumerator TrayFlaskArm()
        {
            var flask=PumpBag(PumpMire);
            var pour=InventorySystem.GetActions(Player,flask).FirstOrDefault(r=>r.Name=="PourLiquid" && !r.IsDisabled && r.TargetCells?.Count==1
                && Zone.GetCell(r.TargetCells[0].x,r.TargetCells[0].y) is Cell c && c!=At && c.Occupants.All(e=>e.HasTag("Terrain") && !e.HasPart<LiquidPoolPart>())
                && !Zone.TileState.Has(c.X,c.Y));
            Require(pour!=null,"an actual clear floor destination for four earned mire");
            var destination=pour.TargetCells[0];
            yield return Paid(ItemAction(flask,pour.Command),"local","tray-empty-four-mire");
            if(!CartAlive)yield break;
            var discarded=Zone.GetCell(destination.x,destination.y).Objects.SingleOrDefault(e=>e.GetPart<LiquidPoolPart>() is {LiquidId:"bog-mire",Volume:4});
            TrayObserve("flask after one paid input","four mire poured at "+destination+"; pool "+discarded?.ID);
            Require(discarded!=null && PumpVessel(PumpMire).Volume==0 && TrayOil==12,"four original mire moved onto real ground");
            string fill="FillLiquidVessel|"+_trayFixture+"|oil";
            yield return PumpLessonOpen(TrayOwner,fill,ToolGroups.Fill,"tray-flask-choice");
            var row=SillMenu.SingleOrDefault(a=>a.Command==fill && !a.IsDisabled && a.Via?.ID==PumpMire);
            Require(row!=null,"the emptied flask can draw the actual tray oil");
            yield return Paid(MenuAction(row.Command),"local","tray-fill-original-mire-flask");
            if(!CartAlive)yield break;
            TrayObserve("flask after two paid inputs");
            Require(TrayOil==0 && PumpVessel(PumpMire) is {LiquidId:"oil",Volume:12} && TrayBuried!=null,"the original fitting is exposed and twelve oil are in the flask");
            yield return Paid(PeatTakeOnly(TrayOwner,TrayBuried,"tray-flask-fitting"),"local","tray-flask-take-original-fitting");
            if(!CartAlive)yield break;
            TrayObserve("flask after three paid inputs");
            bool recovered=TrayHeadInPack && TrayOil==0 && PumpVessel(PumpBrine) is {LiquidId:"brine",Volume:12}
                && PumpVessel(PumpMire) is {LiquidId:"oil",Volume:12} && Zone.GetEntityCell(discarded)!=null;
            Check("tray_flask",recovered);Require(recovered,"clean original fitting and actual flask exchange");
            yield return TrayRefuel();
            if(CartAlive)yield return PumpLessonBank("tray-flask");
        }

        IEnumerator TrayRefuel(bool fieldOil=false)
        {
            void Record(string status,string detail=null)
            {
                if(fieldOil) _observations.Add(new{phase="peat-torch-offer",status,detail,tick=Tick});
                else TrayObserve(status,detail);
            }
            var lamp=PumpBag(PumpLamp);var flask=PumpBag(PumpMire);
            var fuel=lamp?.GetPart<FuelPart>();
            if(fuel==null || fuel.FuelMass>=fuel.MaxFuel){Record("torch has no fuel headroom");yield break;}
            if(lamp.GetPart<LightSourcePart>()?.Enabled==true)
            {
                var carriedControl=InventorySystem.GetActions(Player,lamp).FirstOrDefault(a=>!a.IsDisabled && a.Command==TorchLightPart.ExtinguishCommand);
                if(carriedControl!=null)
                {
                    yield return ItemAction(lamp,carriedControl.Command);
                    if(fieldOil) yield return CloseNormal();
                }
                else
                {
                    // The inventory screen adds its ordinary drop row directly.
                    if(!Owns(Player,lamp) || At==null){Record("torch cannot be set down for refueling");yield break;}
                    int beforeDrop=Tick;
                    yield return ItemAction(lamp,"drop");
                    yield return CloseNormal();
                    _observations.Add(new{phase="tray-torch-drop",id=lamp.ID,tickBefore=beforeDrop,tickAfter=Tick});
                    if(!CartAlive)yield break;
                    if(Zone.GetEntityCell(lamp)!=At){Record("original torch has no accessible ground position");yield break;}
                    yield return PumpLessonOpen(lamp,TorchLightPart.ExtinguishCommand,null,fieldOil?"peat-ground-torch":"tray-ground-torch");
                    var control=SillMenu.FirstOrDefault(a=>!a.IsDisabled && a.Command==TorchLightPart.ExtinguishCommand);
                    if(control!=null)
                        {
                        int beforeExtinguish=Tick;
                        yield return MenuAction(control.Command);
                        yield return CloseNormal();
                        _observations.Add(new{phase="tray-torch-extinguished",id=lamp.ID,tickBefore=beforeExtinguish,tickAfter=Tick,lit=lamp.GetPart<LightSourcePart>()?.Enabled});
                    }
                    else
                    {
                        Record("no native ground extinguish row");
                        yield return CloseNormal();
                    }
                    if(!CartAlive)yield break;
                    yield return Paid(fieldOil?PosyCollectDrops(new[]{lamp}):PenPickup(lamp),"local",fieldOil?"peat-retrieve-original-torch":"tray-retrieve-original-torch");
                }
                if(!CartAlive)yield break;
                if(lamp.GetPart<LightSourcePart>()?.Enabled==true){Record("torch still lit after actual available choices");yield break;}
            }
            float start=fuel.FuelMass;
            int original=flask.GetPart<LiquidVesselPart>().Volume;
            var refuel=InventorySystem.GetActions(Player,flask).FirstOrDefault(a=>!a.IsDisabled &&
                a.Command.StartsWith("RefuelVesselTorch|"+flask.ID+"|"+lamp.ID+"|",StringComparison.Ordinal));
            if(refuel==null){Record("no native refueling row",string.Join(" / ",InventorySystem.GetActions(Player,flask).Select(a=>a.Display)));yield break;}
            yield return Paid(ItemAction(flask,refuel.Command),"local",fieldOil?"peat-use-earned-field-oil":"tray-fuel-earned-torch-from-workshop-oil");
            if(!CartAlive)yield break;
            Require(fuel.FuelMass>start && flask.GetPart<LiquidVesselPart>().Volume==original-1,"one real oil measure adds fuel to the original torch");
            Record(fieldOil?"field oil used in original torch":"workshop oil used in original torch",refuel.Display+"; fuel before "+start);
        }

        IEnumerator TrayPumpArm()
        {
            string prefix="PumpLiquid|"+_trayFixture+"|";
            yield return PumpLessonOpen(TrayOwner,prefix,WorldMenuLayout.PumpLiquid,"tray-pump-choice");
            var row=SillMenu.Where(a=>!a.IsDisabled && a.Command.StartsWith(prefix,StringComparison.Ordinal) && a.Via?.ID==PumpHandle)
                .FirstOrDefault(a=>a.TargetCells!=null && a.Command.Split('|') is string[] f && f.Length>=4 &&
                    int.TryParse(f[2],out int x) && int.TryParse(f[3],out int y) && PumpPoolAt(x,y)==0);
            Require(row!=null,"an original pump row can send the workshop oil to clear floor");
            var fields=row.Command.Split('|');int x=int.Parse(fields[2]),y=int.Parse(fields[3]);
            yield return Paid(MenuAction(row.Command),"local","tray-pump-to-bare-floor");
            if(!CartAlive)yield break;
            var outlet=Zone.GetCell(x,y).Objects.SingleOrDefault(e=>e.GetPart<LiquidPoolPart>() is {LiquidId:"oil",Volume:12});
            TrayObserve("pump after one paid input",row.Display+"; outlet "+outlet?.ID+" at "+x+","+y);
            Require(outlet!=null && TrayOil==0 && TrayBuried!=null,"finite physical outlet, drained tray and original exposed fitting");
            yield return Paid(PeatTakeOnly(TrayOwner,TrayBuried,"tray-pumped-fitting"),"local","tray-pump-take-original-fitting");
            if(!CartAlive)yield break;
            TrayObserve("pump after two paid inputs");
            bool PumpResult()=>TrayOil==0 && TrayHeadInPack && PumpGround(outlet.ID)?.GetPart<LiquidPoolPart>() is {LiquidId:"oil",Volume:12}
                && PumpVessel(PumpMire) is {LiquidId:"bog-mire",Volume:4} && PumpVessel(PumpBrine) is {LiquidId:"brine",Volume:12} && PumpBag(PumpHandle)!=null;
            bool recovered=PumpResult();Check("tray_pump",recovered);Require(recovered,"original fitting secured with both liquids still in the pack");
            yield return PumpLessonBank("tray-clean");
            bool restored=PumpResult() && TrayBuried==null;Check("tray_pump_return",restored);Require(restored,"same clean recovery, original ground outlet, preserved cargo and head after disk reload");
            TrayObserve("pump result after F6");yield return Capture("tray-clean-restored");
        }

        IEnumerator PumpTrayComparison()
        {
            var tray=Zone.GetReadOnlyEntities().Single(e=>e.BlueprintName=="CinderholdOilRecoveryTray");
            _trayFixture=tray.ID;
            _trayOriginalHead=tray.GetPart<ContainerPart>().Contents.Single(e=>e.BlueprintName=="CinderhookAxeHeadComponent").ID;
            string path=_pumpLessonSave,hash=HashFile(path),meta=HashFile(HydroMetadataPath(path)),signature=PumpHistory();
            bool original=TrayOriginal();
            TrayObserve("common original",hash+" / "+meta);
            Check("tray_original",original);Require(original,"matched cardinal stance at the untouched original tray with both occupied flasks");
            yield return TrayReachArm();
            yield return TrayRewind(path,hash,meta,signature);
            yield return TrayFlaskArm();
            yield return TrayRewind(path,hash,meta,signature);
            yield return TrayPumpArm();
        }
    }
}
