using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Skills;
using CavesOfOoo.Rendering;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        bool _peatHaft;
        string _peatOakHaftId, _peatWalkStop, _peatLockerId;
        readonly HashSet<string> _peatLooseTimber = new HashSet<string>();
        const string PeatHaftIntent = "Take the same untrained Cinderhold Duelist to the Peat Works locker and timber frame, then visit Tine with the materials actually acquired.";
        const string PeatHaftLimits = "One archived seed-65 traveler, with known site addresses and full local pathfinding. The travelers keep both points. Stock, threats and any refused or incomplete repair are recorded.";
        static readonly string[] PeatHaftChecks = { "ordinary_start", "peat_flask_paid_control", "peat_flask_control_restored", "peat_haft_source", "peat_sill_hatchet", "peat_works_arrival", "peat_locker_result", "peat_source_saved",
            "tine_weir_quote", "tine_weir_field_result" };
        bool PeatHaftEvidence => new[] { "peat-haft-arrival", "peat-haft-stores", "peat-haft-restored", "tine-weir-hand-quote", "tine-weir-final-state" }.All(HasYardCapture);

        public void InitializePeatHaft(ScenarioContext context)
        {
            _peatHaft = true;
            _openingExpectedSeed = 65;
            Initialize(context,connectedBuild:"duelist");
        }

        bool PeatSound(Entity item) => item!=null && !item.HasEffect<BrokenEffect>()
            && (item.GetStat("Hitpoints")==null || item.GetStatValue("Hitpoints")>0);

        object[] PeatKeySupplies()
        {
            var pack = Player.GetPart<InventoryPart>();
            return pack.Objects.Concat(pack.EquippedItems.Values).Distinct().Where(i=>Owns(Player,i)
                && (i.BlueprintName=="Torch" || i.BlueprintName=="Hatchet" || i.BlueprintName=="SalvagedTimber"
                    || i.GetPart<WeaponComponentPart>()?.Slot=="Haft" || i.BlueprintName.IndexOf("Stake",StringComparison.OrdinalIgnoreCase)>=0))
                .OrderBy(i=>i.ID).Select(i=>(object)new { i.ID, i.BlueprintName, units=Units(i), sound=PeatSound(i),
                    equipped=i.GetPart<PhysicsPart>()?.Equipped?.ID, carried=i.GetPart<PhysicsPart>()?.InInventory?.ID }).ToArray();
        }

        string PeatStock(Entity locker,Entity except=null) => locker?.GetPart<ContainerPart>()==null ? null :
            string.Join("|",locker.GetPart<ContainerPart>().Contents.Where(i=>i!=except).OrderBy(i=>i.ID)
            .Select(i=>i.ID+":"+i.BlueprintName+":"+Units(i)+":"+PeatSound(i)+":"+i.GetPart<PhysicsPart>()?.InInventory?.ID));

        bool PeatNear(Entity target) => target!=null && Zone.GetEntityCell(target)!=null && SpatialQuery.Distance(Zone,Player,target)<=1;

        IEnumerator PeatApproach(Entity target,int budget)
        {
            _peatWalkStop="target unavailable";
            if(target==null || Zone.GetEntityCell(target)==null)yield break;
            int blockedWaits=0;
            for(int step=0;step<budget;step++)
            {
                if(PeatNear(target)){_peatWalkStop="adjacent";yield break;}
                if(Threats(Zone).Any(e=>SpatialQuery.Distance(Zone,Player,e)<=1)){_peatWalkStop="adjacent hostile";yield break;}
                var path=PathTo(c=>SpatialQuery.DistanceToCell(Zone,target,c.X,c.Y)<=1);
                if(path==null || path.Count==0)
                {
                    if(++blockedWaits>3){_peatWalkStop="no safe approach after three waits";yield break;}
                    yield return Paid(Tap(Key.Period),"local","peat-route-clearance-wait");
                    continue;
                }
                var next=Zone.GetCell(path[0].x,path[0].y);
                var door=next.Occupants.FirstOrDefault(e=>e.GetPart<DoorPart>()?.IsClosed==true);
                if(door!=null)
                {
                    if(!door.GetPart<DoorPart>().CanOperate(Player,Zone)){_peatWalkStop="closed inoperable door";yield break;}
                    yield return Paid(WorldAction(door,DoorPart.OpenCommand),"local","peat-open-real-door");
                    continue;
                }
                yield return StepTo(next.X,next.Y);
            }
            _peatWalkStop=PeatNear(target)?"adjacent":"bounded approach exhausted";
        }

        IEnumerator PeatTakeOnly(Entity locker,Entity item,string capture)
        {
            int startTick=Tick,startEnergy=Energy;
            int carried=HurlerOwnedUnits(item.BlueprintName),quantity=Units(item);
            string siblings=PeatStock(locker,item);
            yield return WorldAction(locker,"OpenContainer");
            Require(State=="PickupOpen" && ReferenceEquals(Field(_input.PickupUI,"_sourceContainer"),locker),
                "native pickup is showing the selected original container");
            var items=(List<Entity>)Field(_input.PickupUI,"_items");
            int index=items.IndexOf(item);
            Require(index>=0 && !(bool)Field(_input.PickupUI,"_depositing"),"the original item is among the withdrawable rows");
            int displayed=index;
            if(Field(_input.PickupUI,"_openedStorage")!=null)
            {
                var rows=(List<(string Heading,int ItemIndex,int ShortcutIndex)>)Field(_input.PickupUI,"_storageRows");
                displayed=rows.Single(r=>r.ItemIndex==index).ShortcutIndex;
            }
            yield return Capture(capture);
            var key=MenuShortcutMap.Key(MenuShortcutMap.Positional(displayed,closesWithG:true));
            yield return Tap(Shortcut(key.ToString()));
            bool merged=item.HasPart<StackerPart>() && !Owns(Player,item);
            Require((Owns(Player,item) || merged) && !locker.GetPart<ContainerPart>().Contents.Contains(item)
                && HurlerOwnedUnits(item.BlueprintName)==carried+quantity && PeatStock(locker)==siblings,
                "selected take conserves the one original row and every untouched container sibling");
            _observations.Add(new { phase="peat-single-container-take",capture,container=locker.ID,item=item.ID,item.BlueprintName,
                quantity,merged,carriedBefore=carried,carriedAfter=HurlerOwnedUnits(item.BlueprintName) });
            // Selecting a row may leave the pickup ledger open. Closing it is
            // the paid action. Taking the last row may already have closed it.
            if(State=="PickupOpen")
            {
                Require(_input.PickupUI.PickedUpAny && Tick==startTick && Energy==startEnergy,
                    "the selected row was transferred and its single payment is pending");
                yield return Tap(Key.Escape);
            }
            // The caller's Paid window accounts for either native close path.
        }

        Entity PeatFixture(string blueprint,int x,int y)
        {
            if(Zone.ZoneID!=SoddenDistrictPlan.WorksZoneID)return null;
            return Zone.GetCell(x,y)?.Objects.SingleOrDefault(i=>i.BlueprintName==blueprint);
        }

        IEnumerator PeatSillHatchet()
        {
            int start=Tick,local=_localInputs,map=_mapSteps,hp=Player.GetStatValue("Hitpoints");
            yield return TravelSurface(WorldMap.StartingZoneID);
            var barrel=Zone.GetCell(23,14)?.Objects.SingleOrDefault(e=>e.ID=="10173");
            var box=barrel?.GetPart<ContainerPart>();
            var hatchet=box?.Contents.SingleOrDefault(e=>e.ID=="10179" && e.BlueprintName=="Hatchet" && PeatSound(e)
                && e.GetPart<PhysicsPart>()?.InInventory==barrel);
            string stock=PeatStock(barrel),untouched=PeatStock(barrel,hatchet);
            yield return PeatApproach(barrel,100);
            string result=_peatWalkStop;
            bool taken=false;
            if(PeatNear(barrel))
            {
                if(hatchet==null)result="original sound hatchet unavailable";
                else if(box.IsLocked)result="barrel locked";
                else
                {
                    var check=new TakeFromContainerCommand(barrel,hatchet).Validate(new InventoryContext(Player,Zone));
                    if(check.IsValid)
                    {
                        yield return Paid(PeatTakeOnly(barrel,hatchet,"peat-sill-hatchet-row"),"local","peat-sill-take-one-hatchet");
                        taken=Owns(Player,hatchet);
                        result="withdrew original sound hatchet";
                    }
                    else result=check.ErrorMessage;
                }
            }
            bool accounted=taken ? CountGraphId(hatchet.ID)==1 && !box.Contents.Contains(hatchet) && PeatStock(barrel)==untouched
                : PeatStock(barrel)==stock && (hatchet==null || box.Contents.Contains(hatchet));
            _observations.Add(new { phase="peat-sill-hatchet",result,taken,accounted,barrel=barrel?.ID,hatchet=hatchet?.ID,
                stockBefore=stock,stockAfter=PeatStock(barrel),start,end=Tick,hpBefore=hp,hpAfter=Player.GetStatValue("Hitpoints"),
                localInputs=_localInputs-local,mapSteps=_mapSteps-map,cash=TradeSystem.GetDrams(Player),supplies=PeatKeySupplies() });
            Check("peat_sill_hatchet",accounted);
        }

        IEnumerator PeatSalvageVisit(string captureLabel)
        {
            var source=PeatFixture("SoddenWorksSalvage",27,16);
            int timber=Packed("SalvagedTimber"),start=Tick;
            Entity[] LooseTimber() => Zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="SalvagedTimber"
                && Zone.GetEntityCell(e)!=null && e.GetPart<PhysicsPart>()?.InInventory==null).OrderBy(e=>e.ID).ToArray();
            var looseBefore=LooseTimber();
            int floorBefore=looseBefore.Sum(Units);
            var pack=Player.GetPart<InventoryPart>();
            var hatchets=pack.Objects.Concat(pack.EquippedItems.Values).Distinct()
                .Where(i=>i.BlueprintName=="Hatchet" && Owns(Player,i) && PeatSound(i)).Select(i=>i.ID).ToArray();
            yield return PeatApproach(source,100);
            string result=_peatWalkStop,quote=null,disabled=null;
            if(PeatNear(source))
            {
                yield return OpenWorldOwnerMenu(source);
                var actions=(List<InventoryAction>)Field(_input.WorldActionMenuUI,"_actions");
                var harvest=actions.SingleOrDefault(a=>a.Command=="Harvest");
                quote=harvest?.Display;disabled=harvest?.DisabledReason;
                yield return Capture(captureLabel+"-salvage-quote");
                if(harvest!=null && !harvest.IsDisabled && hatchets.Length>0)
                {
                    yield return Paid(MenuAction("Harvest"),"local","peat-cut-original-timber");
                    var loose=LooseTimber();
                    int newlyPacked=Packed("SalvagedTimber")-timber, newlyDropped=loose.Sum(Units)-floorBefore;
                    result=newlyPacked==4?"cut and carried four lengths":"cut, with loose timber on the ground";
                    Require(newlyPacked+newlyDropped==4,"four physical timber units accounted for on the floor or in the pack");
                    foreach(var item in loose.Except(looseBefore))_peatLooseTimber.Add(item.ID);
                }
                else
                {
                    result=harvest==null?"no Harvest row":harvest.IsDisabled?"Harvest refused":"lacks a sound hatchet";
                    yield return CloseNormal();
                }
            }
            foreach(var item in LooseTimber().Where(i=>_peatLooseTimber.Contains(i.ID)))
            {
                var cell=Zone.GetEntityCell(item);
                int units=Units(item),weight=pack.GetCarriedWeight(),itemWeight=InventoryPart.GetItemWeight(item);
                string recovery=null;
                if(pack.MaxWeight>=0 && (long)weight+itemWeight>pack.MaxWeight)recovery="physical pack capacity exceeded";
                else
                {
                    yield return PeatApproach(item,65);
                    if(At!=cell && PeatNear(item) && Safe(Zone,cell,ThreatClearance))yield return StepTo(cell.X,cell.Y);
                    if(At!=cell)recovery="no safe stance on original loose timber: "+_peatWalkStop;
                    else
                    {
                        var take=new PickupCommand(item).Validate(new InventoryContext(Player,Zone));
                        if(!take.IsValid)recovery=take.ErrorMessage;
                        else
                        {
                            int carriedBefore=Packed("SalvagedTimber");
                            yield return Paid(PenPickup(item),"local","peat-pick-up-original-loose-timber");
                            Require(Packed("SalvagedTimber")==carriedBefore+units && Zone.GetEntityCell(item)==null,"one original overflow length was picked up");
                            _peatLooseTimber.Remove(item.ID);
                            recovery="picked up";
                        }
                    }
                }
                _observations.Add(new { phase=captureLabel+"-overflow-timber",item=item.ID,units,x=cell.X,y=cell.Y,recovery,
                    weight,itemWeight,capacity=pack.MaxWeight,tick=Tick });
            }
            _observations.Add(new { phase=captureLabel+"-salvage", result, quote, disabled, source=source?.ID, hatchets,
                timberBefore=timber,timberAfter=Packed("SalvagedTimber"),start,end=Tick,stillAtSource=source!=null && Zone.GetEntityCell(source)!=null,
                looseBefore=looseBefore.Select(e=>e.ID).ToArray(),looseAfter=LooseTimber().Select(e=>new { e.ID,units=Units(e),at=Zone.GetEntityPosition(e).ToString() }).ToArray(),
                hp=Player.GetStatValue("Hitpoints"),supplies=PeatKeySupplies() });
        }

        IEnumerator PeatCheckpoint(string label)
        {
            yield return CutbankSave();
            string binary=CopyEarnedCheckpoint("peat-"+label),metadata=HydroMetadataPath(binary);
            File.Copy(HydroMetadataPath(SaveFile()),metadata,false);
            Require(HashFile(binary)==_checkpointHash && HashFile(metadata)==HashFile(HydroMetadataPath(SaveFile())),
                "real Peat field save and companion retained");
            _observations.Add(new { phase="peat-haft-checkpoint",label,binary=Path.GetFileName(binary),binaryHash=_checkpointHash,
                metadata=Path.GetFileName(metadata),metadataHash=HashFile(metadata),player=Player.ID,zone=Zone.ZoneID,tick=Tick,
                hp=Player.GetStatValue("Hitpoints"),supplies=PeatKeySupplies() });
        }

        IEnumerator PeatHaftJourney()
        {
            yield return LoadArchivedCampaignSave("Docs/DesignLab/evidence/2026-12-03-waterworks/source","Quick",HydroGame,HydroSourceHash,HydroMetaHash);
            var skills=Player.GetPart<SkillsPart>();
            bool original=HashFile(SaveFile())==HydroSourceHash && Manager.WorldSeed==65 && Zone.ZoneID==CinderholdCompositionPlan.ZoneID
                && Tick==7300 && Player.GetStatValue("Hitpoints")==42 && TradeSystem.GetDrams(Player)==5
                && Player.GetProperty(StartingBuildService.PropertyName)=="duelist" && Player.GetStatValue("SP")==2
                && !skills.HasSkill(HydroRoot) && !skills.HasSkill(HydroWater) && !skills.HasSkill(HydroDry);
            Check("peat_haft_source",original);
            Require(original,"the uninvested comparator starts from the original two-point Cinderhold save");
            yield return PeatCarriedFlaskControl();
            int tick=Tick,local=_localInputs,map=_mapSteps,hp=Player.GetStatValue("Hitpoints");
            _observations.Add(new { phase="peat-haft-departure",sourceSave=HydroSourceHash,zone=Zone.ZoneID,tick,hp,
                worksPreviouslyLoaded=Manager.CachedZones.ContainsKey(SoddenDistrictPlan.WorksZoneID),supplies=PeatKeySupplies() });
            yield return PeatSillHatchet();
            yield return TravelSurface(SoddenDistrictPlan.WorksZoneID);
            Check("peat_works_arrival",Zone.ZoneID==SoddenDistrictPlan.WorksZoneID && _mapSteps>map && Tick>tick && Player.GetStatValue("SP")==2);
            yield return PeatCheckpoint("arrival");
            yield return Capture("peat-haft-arrival");

            var candidate=PeatFixture("SoddenWorksLocker",61,6);
            var locker=candidate?.ID=="13286"?candidate:null;
            _peatLockerId=locker?.ID;
            var box=locker?.GetPart<ContainerPart>();
            var originalStock=PeatStock(locker);
            Entity haft=box?.Contents.FirstOrDefault(i=>i.ID=="15131" && i.BlueprintName=="OakHaftComponent" && PeatSound(i)
                && i.GetPart<WeaponComponentPart>()?.Slot=="Haft" && i.GetPart<PhysicsPart>()?.InInventory==locker);
            _peatOakHaftId=haft?.ID;
            string untouched=PeatStock(locker,haft);
            yield return PeatApproach(locker,100);
            string result=_peatWalkStop;
            bool taken=false;
            if(PeatNear(locker))
            {
                if(haft==null)result="original locker has no sound oak haft";
                else if(box.IsLocked)result="locker locked";
                else
                {
                    var validation=new TakeFromContainerCommand(locker,haft).Validate(new InventoryContext(Player,Zone));
                    if(!validation.IsValid)result="take refused: "+validation.ErrorMessage;
                    else
                    {
                        yield return Paid(PeatTakeOnly(locker,haft,"peat-haft-locker-before-take"),"local","peat-withdraw-one-oak-haft");
                        taken=Owns(Player,haft);
                        result="selected single oak haft";
                    }
                }
            }
            bool accounted=taken ? CountGraphId(haft.ID)==1 && !box.Contents.Contains(haft) && PeatStock(locker)==untouched
                : PeatStock(locker)==originalStock && (haft==null || box.Contents.Contains(haft));
            _observations.Add(new { phase="peat-haft-locker-result",result,taken,accounted,locker=_peatLockerId,haft=_peatOakHaftId,
                actualCellOwner=candidate?.ID,expectedLocker="13286",expectedHaft="15131",
                before=originalStock,after=PeatStock(locker),tick,hp,endTick=Tick,endHp=Player.GetStatValue("Hitpoints"),
                elapsed=Tick-tick,localInputs=_localInputs-local,mapSteps=_mapSteps-map,supplies=PeatKeySupplies() });
            Check("peat_locker_result",accounted);
            yield return Capture("peat-haft-stores");
            yield return PeatSalvageVisit("peat-haft");
            string holdings=HydroHoldings(),stats=Stats(Player),actualStock=PeatStock(locker),skillState=OpeningSkillState();
            string salvageId=PeatFixture("SoddenWorksSalvage",27,16)?.ID;
            var old=Player;
            yield return PeatCheckpoint("field");
            yield return Reload(old);
            var loadedCandidate=PeatFixture("SoddenWorksLocker",61,6);
            var loadedLocker=loadedCandidate?.ID=="13286"?loadedCandidate:null;
            bool persisted=!ReferenceEquals(old,Player) && holdings==HydroHoldings() && stats==Stats(Player) && OpeningSkillState()==skillState
                && Player.GetStatValue("SP")==2 && _peatLockerId==loadedLocker?.ID && PeatStock(loadedLocker)==actualStock
                && PeatFixture("SoddenWorksSalvage",27,16)?.ID==salvageId && HashFile(SaveFile())==_checkpointHash
                && (!taken || Owns(Player,OwnerOrCarried(_peatOakHaftId)));
            Check("peat_source_saved",persisted);
            Require(persisted,"same earned generalist field outcome and supplies survived the native load");
            _observations.Add(new { phase="peat-haft-field-outcome",result,taken,haft=_peatOakHaftId,locker=_peatLockerId,
                startTick=tick,endTick=Tick,elapsed=Tick-tick,localInputs=_localInputs-local,mapSteps=_mapSteps-map,
                startHealth=hp,endHealth=Player.GetStatValue("Hitpoints"),cash=TradeSystem.GetDrams(Player),supplies=PeatKeySupplies() });
            yield return Capture("peat-haft-restored");
            if(!WetHurlerDead(Player))yield return TineHaftFieldLeg();
        }
    }
}
