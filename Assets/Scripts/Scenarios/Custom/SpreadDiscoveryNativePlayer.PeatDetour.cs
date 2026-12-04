using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        public const string PeatDetourSource = "ddd52228d0f5a67c599547d39c87ea93889053966bf90c9128cbd54ce361568b";
        public const string PeatDetourMeta = "2d53bbac3c2e7f7926d64fbafcba02829ec0dcdb7e4a99af9e4e99d0d99a73c0";
        public const string PeatFrameSource = "0e02dba3757d14e21d35f7956d4a4667f3ecea943a22040950f48f868921a1a5";
        public const string PeatFrameMeta = "cd91a6d061d9adf0eb8665f69ea0e0266d8d85159f7bcc296ca7788e63344419";
        const string PeatDetourIntent = "Repair Tine's fouled weir with four original boards. Observe the timber frame on that trip and compare going home with turning aside to the shed.";
        const string PeatDetourLimits = "Guided route from the original seed-65 traveler. The driver knows Tine, the public hatchet barrel and the timber frame. The two later routes share the earned field fork. Native observation does not measure unprompted human discovery.";
        string _peatTimberMode;
        bool PeatDetourBaseline => _peatTimberMode == "peat-timber-baseline";
        bool PeatOldFrame => PeatDetourBaseline || _peatTimberMode=="peat-timber-baseline-return";
        bool PeatFollows => _peatTimberMode == "peat-timber-detour";
        string[] PeatDetourChecks => (PeatDetourBaseline ? new[]{"peat_sill_hatchet"} : Array.Empty<string>())
            .Concat(new[]{"peat_timber_fork", "peat_four_boards", "tine_weir_quote", "tine_weir_field_result", "peat_original_job"})
            .Concat(PeatFollows ? new[]{"peat_case_reward","peat_steam_operation"} : Array.Empty<string>()).ToArray();
        bool PeatDetourEvidence => new[]{"peat-original-frame","peat-frame-reader-page-0","peat-frame-salvage-quote",
            "tine-weir-hand-quote","tine-weir-final-state"}.All(HasYardCapture)
            && HasYardCapture("peat-four-boards-on-the-frame") && (!PeatFollows || HasYardCapture("peat-earned-oil"));

        public void InitializePeatTimber(ScenarioContext context,string mode)
        {
            _peatTimberMode = mode;
            _peatHaft = true; // This journey uses the same ordinary Sill river crossing as the original hatchet haul.
            InitializeCartSetback(context);
        }

        void PeatTripLog(string phase)
        {
            var pack = Player.GetPart<InventoryPart>();
            _observations.Add(new {phase="peat-detour",stage=phase, tick=Tick,zone=Zone.ZoneID,at=At?.X+","+At?.Y,
                hp=Player.GetStatValue("Hitpoints"),money=TradeSystem.GetDrams(Player),local=_localInputs,map=_mapSteps,
                weight=pack.GetCarriedWeight(),capacity=pack.MaxWeight,goods=CartStock().Select(e=>new{e.ID,e.BlueprintName,units=Units(e),
                    fluid=e.GetPart<LiquidVesselPart>()?.LiquidId,volume=e.GetPart<LiquidVesselPart>()?.Volume}).ToArray(),
                recent=MessageLog.GetRecent(6).ToArray()});
            WriteReport();
        }

        IEnumerator PeatTripApproach(Entity target,string label)
        {
            Require(target!=null && Zone.GetEntityCell(target)!=null,"physical target for "+label);
            if (!PeatNear(target))
                yield return WheelWalk(c=>SpatialQuery.DistanceToCell(Zone,target,c.X,c.Y)<=1,label);
            Require(CartAlive && PeatNear(target),"reachable "+label+" ("+_wheelStop+")");
        }

        IEnumerator PeatTimberJourney(BootMenuController boot)
        {
            string quick=Path.Combine(_ownedRoot,CartGame,"Quick.sav.gz");
            Require(boot?.IsActive==true && SaveGameService.SaveRootOverride==_ownedRoot && SaveGameService.FlushPendingSaves()
                && File.Exists(Path.Combine(UnityEngine.Application.dataPath,"..",".design-lab-verification"))
                && HashFile(quick)==(PeatDetourBaseline?PeatDetourSource:PeatFrameSource)
                && HashFile(HydroMetadataPath(quick))==(PeatDetourBaseline?PeatDetourMeta:PeatFrameMeta),
                "both earned starting files in the isolated save root");
            yield return Tap(Key.C);
            if(State=="AwaitingTalkDirection") yield return Tap(Key.Escape);
            yield return CloseNormal();
            _started=true; _connectedOriginalDaggerId="2703";
            Require(!DevMode.Enabled && Manager.WorldSeed==65 && Packed("CampStill")==0 && Packed(TineTimber)==0
                && PumpVessel("9873") is {Volume:0} && PumpVessel("10242") is {LiquidId:"brine",Volume:12},
                "two original flasks and no timber or still");
            PeatTripLog("title Continue");
            if(PeatDetourBaseline)
            {
                Require(Zone.ZoneID=="Overworld.15.8.0" && Tick==2570 && !Manager.CachedZones.ContainsKey(SoddenDistrictPlan.WorksZoneID),
                    "original traveler before the first entry to Peat Works");
                yield return TravelSurface(TineCompositionPlan.ZoneID);
                yield return PeatTripApproach(TineWeir,"inspect Tine's existing repair");
                yield return TineReadWeir("peat-tine-original-need");
                yield return TineQuote("peat-tine-first-quote");
                yield return PeatSillHatchet();
                Require(TineHatchet?.ID=="10179","the traveler actually withdrew the original Sill hatchet");
                yield return TravelSurface(SoddenDistrictPlan.WorksZoneID);
                yield return Capture("peat-first-arrival");
            }
            var frame=PeatFixture("SoddenWorksSalvage",27,16);
            Require(frame!=null && !frame.GetPart<HarvestablePart>().Harvested && TineHatchet?.ID=="10179",
                "unspent original frame and an earned sound hatchet");
            if(PeatDetourBaseline)
            {
                yield return PeatTripApproach(frame,"approach the salvage frame");
                string id=frame.ID,gear=Gear(Player);int before=Tick,x=At.X,y=At.Y;
                yield return PeatCheckpoint("before-frame");
                var prior=Player;
                yield return Reload(prior);
                frame=PeatFixture("SoddenWorksSalvage",27,16);
                Require(!ReferenceEquals(prior,Player) && frame?.ID==id && Gear(Player)==gear && Tick==before && At.X==x && At.Y==y,
                    "the actual traveler, untouched frame, full pack and location survived F5/F6");
            }
            bool fork=PeatNear(frame) && Zone.GetEntityCell(frame).IsVisible && !frame.GetPart<HarvestablePart>().Harvested;
            Check("peat_timber_fork",fork);Require(fork,"ordinary arrival beside visible original frame");
            var shedCase=PeatFixture("PeatWorksStillCase",63,6);
            var shedCell=shedCase==null?null:Zone.GetEntityCell(shedCase);
            _observations.Add(new{phase="peat-frame-perspective",tick=Tick,frame=frame.ID,frameAt=Zone.GetEntityPosition(frame).ToString(),
                at=At.X+","+At.Y,caseVisible=shedCell?.IsVisible,caseExplored=shedCell?.Explored,
                caseDistance=shedCase==null?(int?)null:SpatialQuery.Distance(Zone,Player,shedCase)});
            PeatTripLog("before any frame interaction");yield return Capture("peat-original-frame");
            yield return WorldAction(frame,"Examine");yield return CutbankReadAndClose("peat-frame-reader");
            _observations.Add(new{phase="peat-timber-frame-reader",owner=frame.ID,tick=Tick,text=_readerText});
            string clue=NormalizeText(_readerText);
            bool mark=clue.Contains("pot with a coiled tube") && clue.Contains("North Shed");
            Require(mark!=PeatOldFrame,"the ordinary frame reader matches the selected baseline or revised source");
            var resultLog=new List<string>();
            MessageLog.OnMessage+=resultLog.Add;
            try { yield return PeatSalvageVisit("peat-frame"); }
            finally { MessageLog.OnMessage-=resultLog.Add; }
            string after=string.Join(" ",resultLog);
            bool harvestMark=after.Contains("pot with a coiled tube") && after.Contains("North Shed");
            // The accepted harvest deposits all four here. Capture before any further input or menu.
            _observations.Add(new{phase="peat-after-frame-action",tick=Tick,carriedTimber=Packed(TineTimber),harvestMark,messages=resultLog});
            yield return Capture("peat-four-boards-on-the-frame");
            Require(harvestMark!=PeatOldFrame,"the paid timber action displays the expected result for this version");
            bool boards=Packed(TineTimber)==4 && TineStakes==0 && TineHatchet?.ID=="10179";
            Check("peat_four_boards",boards);Require(boards,"all four original lengths reached the pack, with no prefabricated stake");
            PeatTripLog("four boards in hand");
            if(PeatFollows) yield return PeatOptionalStill();
            yield return TineHaftFieldLeg();
            bool job=TineState?.Stage==RepairStage.StableRepair && TineState.ResolvedByMethod==RepairMethodId.ManualRepair
                && Packed(TineTimber)==0 && TineStakes==0 && TineHatchet?.ID=="10179";
            Check("peat_original_job",job);Require(job,"a lasting repair using the four boards and returning the hatchet");
            PeatTripLog("original weir job after disk reload");
        }

        IEnumerator PeatOptionalStill()
        {
            int depart=Tick, inputs=_localInputs, map=_mapSteps;
            var ironCase=PeatFixture("PeatWorksStillCase",63,6);
            var locker=PeatFixture("SoddenWorksLocker",61,6);
            yield return PeatTripApproach(ironCase,"investigate the north shed");
            yield return WorldAction(ironCase,"Examine"); yield return CutbankReadAndClose("peat-field-case-reader");
            _observations.Add(new{phase="peat-field-case-reader",owner=ironCase.ID,tick=Tick,text=_readerText});
            yield return OpenWorldOwnerMenu(ironCase);
            var initial=SillMenu.ToArray();
            Require(initial.Any(a=>a.IsDisabled && a.Command=="Disabled:container-needs-repair") &&
                initial.Any(a=>a.Command=="RepairObject"),"the field case has a jammed catch and offers ordinary repair");
            yield return Capture("peat-bent-catch");yield return CloseNormal();
            yield return PeatTripApproach(locker,"inspect the adjacent cutters' locker");
            var cord=locker.GetPart<ContainerPart>().Contents.Single(e=>e.BlueprintName=="KnotflaxCord");
            int earlier=Packed("KnotflaxCord"),issued=Units(cord);
            yield return Paid(PeatTakeOnly(locker,cord,"peat-original-shed-cord"),"local","withdraw original locker cord");
            yield return PeatTripApproach(ironCase,"return with the original cord");
            yield return Paid(WorldAction(ironCase,"RepairObject"),"local","free the field case catch with original cord");
            var storage=ironCase.GetPart<ContainerPart>();
            Require(!storage.NeedsRepair && Packed("KnotflaxCord")==earlier+issued-1,"one real recovered cord opened the catch");
            var still=storage.Contents.Single(e=>e.BlueprintName=="CampStill");
            string kit=still.ID;
            yield return Paid(PeatTakeOnly(ironCase,still,"peat-original-field-still"),"local","take the offered portable still");
            bool recovered=Owns(Player,still) && !storage.Contents.Contains(still) && Packed(TineTimber)==4;
            Check("peat_case_reward",recovered);Require(recovered,"actual still added while all four original lengths remained carried");
            PeatTripLog("left the shed carrying the still and all four boards");

            var pool=Zone.GetReadOnlyEntities().Where(e=>e.GetPart<LiquidPoolPart>() is {LiquidId:"bog-mire",Volume:>=12})
                .OrderBy(e=>Zone.GetEntityCell(e)?.X==34 && Zone.GetEntityCell(e)?.Y==8?0:1)
                .ThenBy(e=>SpatialQuery.Distance(Zone,Player,e)).FirstOrDefault();
            Require(pool!=null,"an actual finite mire pool at Peat Works");
            yield return PeatTripApproach(pool,"draw mire for the field still");
            var flask=PumpBag("9873");var liquid=pool.GetPart<LiquidPoolPart>();
            string fill="FillLiquidVessel|"+pool.ID+"|bog-mire";
            int poolBefore=liquid.Volume;
            Require(InventorySystem.GetActions(Player,flask).Any(a=>a.Command==fill && !a.IsDisabled),"the original empty flask offers this mire pool");
            yield return Paid(ItemAction(flask,fill),"local","draw twelve mire into the empty flask");
            Require(PumpVessel("9873") is {LiquidId:"bog-mire",Volume:12} && liquid.Volume==poolBefore-12
                && PumpVessel("10242") is {LiquidId:"brine",Volume:12},"the finite original pool supplied the appropriate flask");
            _observations.Add(new{phase="peat-finite-mire",pool=pool.ID,before=poolBefore,after=liquid.Volume,vessel=flask.ID,tick=Tick});

            yield return TravelSurface("Overworld.16.8.0");
            // This route was learned on an earlier outing. Only a disclosed actual heat source can pay the process.
            bool Heat(Entity e)=>NaturalHeat.IsSource(e) || e.GetPart<FuelPart>() is {FuelMass:>0}
                && (e.GetPart<ThermalPart>()?.IsAflame==true || e.GetPart<CampfirePart>() is {FiniteCooking:true} camp && CampfireWorkActions.Hot(camp));
            Entity[] VisibleHeat()=>Zone.GetReadOnlyEntities().Where(e=>Zone.GetEntityCell(e)?.IsVisible==true && Heat(e))
                .OrderByDescending(NaturalHeat.IsSource).ThenBy(e=>SpatialQuery.Distance(Zone,Player,e)).ToArray();
            if(VisibleHeat().Length==0) yield return WheelWalk(c=>c.X==56 && c.Y==11,"look for heat on the earlier vent approach");
            if(VisibleHeat().Length==0) yield return WheelWalk(c=>c.X==59 && c.Y==18,"look for usable coals on the southern approach");
            string heatId=null,result="No usable visible heat on the vent approach.";
            foreach(var source in VisibleHeat().Take(3))
            {
                var sc=Zone.GetEntityCell(source);
                if(sc==null)continue;
                yield return WheelWalk(c=>Math.Max(Math.Abs(c.X-sc.X),Math.Abs(c.Y-sc.Y))<=2,"approach visible "+source.GetDisplayName());
                if(!CartAlive || !sc.IsVisible)continue;
                var choices=InventorySystem.GetActions(Player,still).Where(a=>a.Name=="SetDownFixture" && !a.IsDisabled && a.TargetCells!=null);
                var place=choices.SelectMany(a=>a.TargetCells).Select(q=>Zone.GetCell(q.x,q.y))
                    .Where(c=>c!=null && Math.Max(Math.Abs(c.X-sc.X),Math.Abs(c.Y-sc.Y))<=LiquidSettlingPart.FireReach)
                    .OrderBy(c=>Math.Abs(c.X-sc.X)+Math.Abs(c.Y-sc.Y)).FirstOrDefault();
                if(place==null){result="No stand beside the visible heat source offered an ordinary set-down.";continue;}
                yield return FieldSetDown(kit,place.X,place.Y,"peat-set-down-earned-still");
                string command="SettleLiquid|oil|9873|12";
                yield return PumpLessonOpen(still,command,WorldMenuLayout.Process,"peat-heat-offer");
                var row=SillMenu.SingleOrDefault(a=>a.Command==command && !a.IsDisabled);
                if(row!=null)
                {
                    _observations.Add(new{phase="peat-real-heat",tick=Tick,still=kit,source=source.ID,source.BlueprintName,
                        sourceAt=sc.X+","+sc.Y,stand=place.X+","+place.Y,row.Display,row.Hint,natural=NaturalHeat.IsSource(source),fuelBefore=source.GetPart<FuelPart>()?.FuelMass});
                    yield return Paid(MenuAction(command),"local","settle the twelve mire in the recovered still");
                    heatId=source.ID;result="Settled the original twelve mire into three oil.";
                    _observations.Add(new{phase="peat-heat-after-use",tick=Tick,source=source.ID,fuelAfter=source.GetPart<FuelPart>()?.FuelMass});
                    Require(PumpVessel("9873") is {LiquidId:"oil",Volume:3} && PumpVessel("10242") is {LiquidId:"brine",Volume:12},
                        "three actual oil in the original flask and untouched brine");
                    yield return Capture("peat-earned-oil");
                }
                else {result="The offered field installation had no eligible hot process.";yield return CloseNormal();}
                string take="TakeUp|"+Zone.ZoneID+"|"+kit;
                yield return PumpLessonOpen(still,take,WorldMenuLayout.ManageStill,"peat-pack-earned-still-"+source.ID);
                yield return Paid(MenuAction(take),"local","pack up the recovered still after inspection");
                Require(Owns(Player,still),"the same portable still is carried for the return to Tine");
                if(heatId!=null)break;
            }
            if(heatId!=null)
            {
                var torch=PumpBag("5af19e50c1904d1bae18f0978a67e61a");
                var fuel=torch?.GetPart<FuelPart>();
                var refill=InventorySystem.GetActions(Player,flask).FirstOrDefault(a=>!a.IsDisabled &&
                    a.Command.StartsWith("RefuelVesselTorch|",StringComparison.Ordinal) && a.Command.Split('|').Contains(torch?.ID));
                if(refill!=null && fuel!=null)
                {
                    float oldFuel=fuel.FuelMass;
                    yield return Paid(ItemAction(flask,refill.Command),"local","use the earned oil in the original torch");
                    _observations.Add(new{phase="peat-oil-used",tick=Tick,torch=torch.ID,oldFuel,newFuel=fuel.FuelMass,oilLeft=PumpVessel("9873")?.Volume});
                    Require(fuel.FuelMass>oldFuel && PumpVessel("9873").Volume<3,"the original torch gained fuel from settled oil");
                }
            }
            _observations.Add(new{phase="peat-shed-opportunity",depart,returned=Tick,paid=_localInputs-inputs,atlas=_mapSteps-map,
                bornInCase=kit,cord=cord.ID,heat=heatId,result,boards=Packed(TineTimber),stillInPack=Owns(Player,still)});
            Check("peat_steam_operation",heatId!=null);PeatTripLog("field operation before the return to Tine");
        }
    }
}
