using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        bool _cutbankReturn;
        const int CutbankLocalLimit=1000, CutbankOutwardWaitLimit=400, CutbankComparisonWaitLimit=800;
        const int CutbankWeatherWaitLimit=CutbankOutwardWaitLimit + 2*CutbankComparisonWaitLimit;
        int _cutbankWeatherWaits;
        bool CutbankWeatherWait(string label) => label=="cutbank-wait-at-shelter-for-fair-weather" || label=="cutbank-wait-for-weather";
        bool CutbankCanPayLocal(string label) => CutbankWeatherWait(label) ? _cutbankWeatherWaits<CutbankWeatherWaitLimit
            : _localInputs-_cutbankWeatherWaits<CutbankLocalLimit;
        bool CutbankWithinBudget => _cutbankWeatherWaits<=CutbankWeatherWaitLimit && _localInputs-_cutbankWeatherWaits<=CutbankLocalLimit;
        int _cutbankStepSurcharge, _cutbankWalked, _cutbankWetMoves, _cutbankEffort, _cutbankLowMoves;
        List<object> _cutbankMovementTrace;
        string _cutbankComparisonSave;
        string _cutbankHatchet, _cutbankTimber, _cutbankBench, _cutbankLocker, _cutbankSource, _cutbankShelterCrop, _cutbankSpurCrop;
        const string CutbankIntent = "Earn four timber at the peat works. Read the east fork, walk home in the current weather, then compare two complete crossings from an earned native save in each observed weather. Recover from choosing wet ground and use the cargo at the shelter.";
        const string CutbankLimits = "One scripted seed-2 Duelist and known surface destinations. The observer knows route coordinates and the future regional windows to select matched comparison starts. All local inputs include ordinary waits. The 1000-action travel budget counts movement, harvesting, repairs and obstruction waits. Deliberately waiting for regional conditions has separate caps of 400 at departure and 800 for each of two comparisons. For matched replays the observer retains the earned F5 bytes and restores that exact file to the isolated Quick slot if normal travel autosaves replace it. AI random streams can differ after F6. The first homeward crossing uses the weather on arrival.";
        static readonly string[] CutbankChecks = {
            "ordinary_start", "cutbank_water_drawn", "cutbank_hatchet_bought", "cutbank_shelter_need", "cutbank_spur_seen_outbound", "cutbank_spur_watered", "cutbank_real_load",
            "cutbank_east_forecast", "cutbank_first_return", "cutbank_first_repair", "cutbank_atlas_return", "cutbank_atlas_crop_return",
            "cutbank_fair_comparison", "cutbank_rain_comparison", "cutbank_left_soft_track",
            "cutbank_restored_service", "cutbank_saved_aftermath"
        };
        bool CutbankEvidenceComplete => new[] { "timber-hatchet-confirmation", "timber-works-load",
            "timber-east-fork-page-0", "timber-fair-fork-page-0", "timber-rain-fork-page-0",
            "timber-fair-low-ground-page-0", "timber-rain-low-ground-page-0",
            "timber-works-route-advice-page-0", "timber-atlas-crop-stop-page-0", "timber-outbound-spur-page-0", "timber-ordinary-arrival-ripe-at-return-page-0",
            "timber-escape-firm-bank", "timber-repaired-shelter" }.All(name =>
                _screenshots.Any(path => Path.GetFileNameWithoutExtension(path) == name));

        public void InitializeCutbankReturn(ScenarioContext context)
        {
            _cutbankReturn = true;
            Initialize(context, connectedBuild:"duelist", fieldwork:true);
        }

        RegionalWeather.Observation CutbankWeather(int tick)
            => RegionalWeather.Current(Zone, tick, RegionalWeather.PolicyVersion);

        IEnumerator CutbankPurchase()
        {
            // Tine's earlier seed-2 sale suggested this stop. Inspect only stock at a town the
            // player has actually entered. A merchant's own equipment is excluded.
            foreach (var address in new[] { "Overworld.13.7.0", SumpholdCompositionPlan.ZoneID, WorldMap.StartingZoneID })
            {
                yield return TravelSurface(address);
                var sellers = Zone.GetReadOnlyEntities().Where(e => e.HasPart<TraderPart>() && e.HasPart<ConversationPart>())
                    .OrderBy(e => SpatialQuery.Distance(Zone, Player, e)).ToArray();
                var offers = sellers.SelectMany(s => TradeSystem.GetTraderStock(s).Where(i => i.BlueprintName == "Hatchet")
                    .Select(i => new { seller=s, item=i, price=TradeSystem.GetBuyPrice(i, TradeSystem.GetTradePerformance(Player), s) })).ToArray();
                _observations.Add(new { phase="cutbank-hatchet-shops", address, tick=Tick,
                    shops=sellers.Select(s => new { s.ID, s.BlueprintName, stock=TradeSystem.GetTraderStock(s).Select(i=>i.BlueprintName).ToArray() }).ToArray() });
                foreach (var offer in offers.Where(o => o.price <= TradeSystem.GetDrams(Player)-2))
                {
                    var seller = offer.seller;
                    yield return DistrictApproach(seller,180);
                    yield return Chat(seller);
                    if (!ConversationManager.VisibleChoices.Any(c => c.Actions?.Any(a => a.Key=="StartTrade")==true))
                    { yield return CloseNormal(); continue; }
                    yield return Choice(c => c.Actions?.Any(a => a.Key=="StartTrade")==true);
                    Require(State=="TradeOpen", "visible merchant stock");
                    var rows=(IList)Field(_input.TradeUI,"_leftRows");
                    int index=Enumerable.Range(0,rows.Count).FirstOrDefault(i => ReferenceEquals(Field(rows[i],"Item"),offer.item));
                    Require(index<rows.Count && ReferenceEquals(Field(rows[index],"Item"),offer.item), "offered physical hatchet in trade menu");
                    for(int moves=0;(int)Field(_input.TradeUI,"_leftCursor")!=index;moves++)
                    {
                        Require(moves<80,"bounded hatchet selection");
                        yield return Tap((int)Field(_input.TradeUI,"_leftCursor")<index ? Key.DownArrow : Key.UpArrow);
                    }
                    int purse=TradeSystem.GetDrams(Player);
                    yield return Tap(Key.Enter);
                    Require((bool)Field(_input.TradeUI,"_confirmActive"),"ordinary purchase confirmation");
                    yield return Capture("timber-hatchet-confirmation");
                    yield return Tap(Key.Enter);
                    yield return CloseNormal();
                    _cutbankHatchet=offer.item.ID;
                    Check("cutbank_hatchet_bought", Owns(Player,offer.item) && TradeSystem.GetDrams(Player)==purse-offer.price
                        && !TradeSystem.GetTraderStock(seller).Contains(offer.item));
                    _observations.Add(new {phase="cutbank-paid-hatchet", address, seller=seller.ID, hatchet=offer.item.ID, offer.price, purse, after=TradeSystem.GetDrams(Player)});
                    yield break;
                }
            }
            Require(false,"An ordinary town offers a sound affordable hatchet. Inspected shops and actual stock recorded.");
        }

        IEnumerator CutbankReadAndClose(string label)
        {
            int tick=WorldClock.CurrentTick,energy=Energy;
            yield return ReadPages(label);
            yield return Tap(Key.Escape);
            yield return CloseNormal();
            Require(WorldClock.CurrentTick==tick && Energy==energy,"reading every available page and dismissing it stays free");
        }

        Entity CutbankNotice => Zone.GetReadOnlyEntities().Single(e => e.GetProperty("SoddenDistrict.Role")=="east-notice");
        IEnumerator CutbankRead(string label)
        {
            var notice=CutbankNotice;
            Require(At.X==60 && At.Y==12 && Zone.GetEntityCell(notice).IsVisible && SpatialQuery.Distance(Zone,Player,notice)<=1,
                "actual visible east fork notice beside the loaded traveler");
            int tick=WorldClock.CurrentTick;
            yield return WorldAction(notice,"Examine");
            yield return CutbankReadAndClose(label);
            string words=NormalizeText(_readerText).ToLowerInvariant();
            var weather=CutbankWeather(tick);
            _observations.Add(new {phase="cutbank-live-reader",label,notice=notice.ID,text=_readerText,weather.Raining,tick,weather.UntilTick,visible=Zone.GetEntityCell(notice).IsVisible});
            Require(weather.Valid && words.Contains("south") && words.Contains("peat") && (weather.Raining ? words.Contains("rain") : words.Contains("fair weather")), "east fork explains the ground and the southern alternative");
            yield return CloseNormal();
        }

        IEnumerator CutbankJourney()
        {
            var vine=DistrictOwner(Zone,ReferenceGladeBuilder.FieldworkRoleKey,"garden");
            yield return DistrictWalk(Zone.GetEntityCell(vine),140);
            yield return Paid(WorldAction(vine,"PickRipeProduce"),"local","cutbank-pick-glade-water-carrier");
            yield return Paid(ConnectedGroundPickup(),"local","cutbank-pick-up-shell");
            var shell=Player.GetPart<InventoryPart>().Objects.Single(e=>e.BlueprintName=="DrawgourdShell");
            _fieldworkShellId=shell.ID;
            var basin=Zone.GetReadOnlyEntities().Single(e=>e.BlueprintName=="SpreadDrawPoint");
            yield return DistrictApproach(basin,120);
            int stock=basin.GetPart<LiquidPoolPart>().Volume;
            yield return Paid(ItemAction(shell,"FillWaterskin"),"local","cutbank-fill-real-shell");
            Check("cutbank_water_drawn",shell.GetPart<WaterskinPart>().Charges==3 && basin.GetPart<LiquidPoolPart>().Volume==stock-3
                && vine.GetPart<CropPart>().GrowthStage==1);
            yield return CutbankPurchase();
            yield return TravelSurface(SoddenDistrictPlan.StopZoneID);
            var bench=SoddenOwner("SoddenDressingBench");_cutbankBench=bench.ID;
            yield return DistrictApproach(bench,180); yield return WorldAction(bench,"Examine");
            yield return CutbankReadAndClose("timber-shelter-need");
            var crop=Zone.GetReadOnlyEntities().Single(e=>e.BlueprintName=="SumpsieveCrop" && e.GetPart<CropPart>().GrowthStage==2);
            _cutbankShelterCrop=crop.ID;
            Check("cutbank_shelter_need",!bench.GetPart<RepairablePart>().Repaired && Packed("SalvagedTimber")==0 && Packed("SumpsievePad")==0);
            yield return DistrictWalk(Zone.GetCell(79,12),180);
            // A dry outbound interval makes the voluntary dose observable.
            // Wait on the shelter side before first entry using ordinary keys.
            int beforeDry=WorldClock.CurrentTick,waitsForDry=0;
            while(!SameCutbankWeather(WorldClock.CurrentTick,500,false))
            {
                Require(++waitsForDry<=CutbankOutwardWaitLimit,"bounded wait on the shelter side for a dry outbound walk");
                yield return Paid(Tap(Key.Period),"local","cutbank-wait-at-shelter-for-fair-weather");
            }
            _observations.Add(new {phase="cutbank-outward-weather-wait",from=beforeDry,to=WorldClock.CurrentTick,waits=waitsForDry});
            yield return SoddenEdge(true,SoddenDistrictPlan.CrossingZoneID);
            yield return DistrictWalk(Zone.GetCell(20,12),180);
            foreach(var point in FirmBank().AsEnumerable().Reverse().Skip(1))
            {
                yield return CutbankStep(point.x,point.y);
                if(point!=(40,20))continue;
                var cropAtSpur=Zone.GetCell(40,19).Objects.Single(e=>e.GetProperty("SoddenDistrict.Role")=="spur-sumpsieve");
                _cutbankSpurCrop=cropAtSpur.ID;
                yield return WorldAction(cropAtSpur,"Examine");
                yield return CutbankReadAndClose("timber-outbound-spur");
                var growing=cropAtSpur.GetPart<CropPart>();
                _observations.Add(new {phase="cutbank-outbound-crop",crop=cropAtSpur.ID,worldTick=WorldClock.CurrentTick,
                    growing.GrowthStage,growing.TicksInStage,growing.MoistureTicks,text=_readerText});
                Check("cutbank_spur_seen_outbound",Zone.GetEntityCell(cropAtSpur).IsVisible && growing.GrowthStage==1
                    && NormalizeText(_readerText).ToLowerInvariant().Contains("sprout") && Packed("SumpsievePad")==0);
                int prior=growing.MoistureTicks;
                yield return FieldworkWater(cropAtSpur,"cutbank-water-outbound-spur");
                Check("cutbank_spur_watered",prior==0 && growing.MoistureTicks>0 && FieldworkShell.GetPart<WaterskinPart>().Charges==2
                    && _fieldworkWaters==1);
            }
            yield return SoddenEdge(true,SoddenDistrictPlan.WorksZoneID);
            var worksNotice=SoddenOwner("SoddenRouteNotice");
            yield return DistrictApproach(worksNotice,100);
            yield return WorldAction(worksNotice,"Examine");
            yield return CutbankReadAndClose("timber-works-route-advice");
            Require(NormalizeText(_readerText).ToLowerInvariant().Contains("spur"),"the works notice gives a reason to stop on the return");
            var locker=SoddenOwner("SoddenWorksLocker");_cutbankLocker=locker.ID;
            yield return DistrictApproach(locker,180); yield return Paid(DistrictTakeCache(locker,locker.GetPart<ContainerPart>().Contents.ToArray()),"local","cutbank-finite-locker");
            var source=SoddenOwner("SoddenWorksSalvage");_cutbankSource=source.ID;
            yield return DistrictApproach(source,180);
            yield return Paid(WorldAction(source,"Harvest"),"local","cutbank-chop-four-timber");
            _cutbankTimber=CargoIds();
            Check("cutbank_real_load", Packed("SalvagedTimber")==4 && Packed("KnotflaxCord")==2 && Packed("SumpsievePad")==0
                && Owns(Player,OwnerOrCarried(_cutbankHatchet)) && CountGraphId(source.ID)==0 && locker.GetPart<ContainerPart>().Contents.Count==0);
            yield return Capture("timber-works-load");
            yield return CutbankSave("works");
            int worksTick=WorldClock.CurrentTick,worksX=At.X,worksY=At.Y;
            for(int choice=0;choice<2;choice++)
            {
                int local=_localInputs,map=_mapSteps;
                if(choice==1)
                {
                    yield return TravelSurface(SoddenDistrictPlan.CrossingZoneID);
                    Require(At.X==20 && At.Y==12,"atlas stop lands the loaded traveler on the west bank");
                    var weather=CutbankWeather(WorldClock.CurrentTick);
                    var points=weather.Raining
                        ? TraceCutbank((20,12),(20,19),(21,20),(39,20),(40,19))
                        : TraceCutbank((20,12),(21,13),(29,13),(30,14),(30,16),(31,17),(39,17),(40,18),(40,19));
                    foreach(var point in points.Skip(1))yield return CutbankStep(point.x,point.y);
                    yield return CutbankGather("timber-atlas-crop-stop","atlas-stop");
                    Require(CargoIds()==_cutbankTimber,"four original works timber still packed at the atlas stop");
                }
                yield return TravelSurface(SoddenDistrictPlan.StopZoneID);
                yield return CutbankService(choice==0?"cutbank_atlas_return":"cutbank_atlas_crop_return");
                RecordCutbankDelivery(choice==0?"direct-atlas":"atlas-with-crop-stop",worksTick,local,map);
                yield return CutbankReloadComparison();
                Require(Zone.ZoneID==SoddenDistrictPlan.WorksZoneID && At.X==worksX && At.Y==worksY
                    && WorldClock.CurrentTick==worksTick && CargoIds()==_cutbankTimber && Packed("SumpsievePad")==0
                    && CountGraphId(_cutbankSpurCrop)==1 && CountGraphId(_cutbankShelterCrop)==1
                    && HashFile(SaveFile())==_checkpointHash,"restored same loaded works departure before choosing the next return");
            }
            int firstInputs=_localInputs,firstMap=_mapSteps;
            yield return SoddenEdge(false,SoddenDistrictPlan.CrossingZoneID);yield return DistrictWalk(Zone.GetCell(60,12),140);
            yield return CutbankRead("timber-east-fork");
            Check("cutbank_east_forecast",CutbankWeather(WorldClock.CurrentTick).Valid && CargoIds()==_cutbankTimber);
            yield return CutbankSave("earned-fork");
            int earnedTick=WorldClock.CurrentTick;
            bool arrivalRain=CutbankWeather(earnedTick).Raining;
            var first=new CutbankLeg();
            yield return CutbankWalk(arrivalRain ? "bank" : "low","ordinary-arrival",first);
            Check("cutbank_first_return",At.X==20 && At.Y==12 && CargoIds()==_cutbankTimber && first.Steps>0);
            yield return CutbankService("cutbank_first_repair");
            RecordCutbankDelivery("ground-with-crop-stop",worksTick,firstInputs,firstMap);
            yield return CutbankRestore(earnedTick);

            // Choose the nearest usable window of either kind. Later starts are
            // reached entirely by ordinary paid waits, all outside the measured legs.
            bool firstRain=NextCutbankStart(true)<NextCutbankStart(false);
            for (int phase=0;phase<2;phase++)
            {
                bool rain=phase==0 ? firstRain : !firstRain;
                int desired=NextCutbankStart(rain),before=WorldClock.CurrentTick,waits=0;
                while(WorldClock.CurrentTick<desired)
                {
                    Require(++waits<=CutbankComparisonWaitLimit,"bounded ordinary weather wait");
                    yield return Paid(Tap(Key.Period),"local","cutbank-wait-for-weather");
                }
                string band=rain ? "rain" : "fair";
                _observations.Add(new {phase="cutbank-natural-waits",band,before,desired,after=WorldClock.CurrentTick,waits});
                yield return CutbankRead("timber-"+band+"-fork");
                yield return CutbankSave(band+"-fork");
                int forkTick=WorldClock.CurrentTick;
                var low=new CutbankLeg();var bank=new CutbankLeg();
                yield return CutbankWalk("low",band,low);
                yield return CutbankRestore(forkTick);
                yield return CutbankWalk("bank",band,bank);
                Check("cutbank_"+band+"_comparison", low.Steps>0 && bank.Steps>0 && (rain ? low.Ticks>bank.Ticks : low.Ticks<bank.Ticks)
                    && low.RainSteps==(rain ? low.Steps : 0) && bank.RainSteps==(rain ? bank.Steps : 0)
                    && low.LowEntries>0 && low.Surcharge==(rain ? low.LowEntries*500 : 0) && bank.Surcharge==0);
                if(rain)
                {
                    yield return CutbankRestore(forkTick);
                    var recovery=new CutbankLeg();
                    yield return CutbankWalk("escape",band,recovery);
                    Check("cutbank_left_soft_track",recovery.Surcharge>0 && recovery.FirmExit && At.X==20 && At.Y==12 && CargoIds()==_cutbankTimber);
                }
                if(phase==0)yield return CutbankRestore(forkTick);
            }
            yield return CutbankService("cutbank_restored_service");
            var player=Player;int savedTick=Tick;string savedGear=Gear(Player);
            yield return CutbankSave();
            var step=Steps.Select(d=>Zone.GetCell(At.X+d.x,At.Y+d.y)).First(c=>Safe(Zone,c,ThreatClearance));
            yield return StepTo(step.X,step.Y);yield return Reload(player);
            var works=Manager.GetZone(SoddenDistrictPlan.WorksZoneID);
            _observations.Add(new {phase="cutbank-actual-input-budget",totalLocal=_localInputs,weatherWaits=_cutbankWeatherWaits,
                otherPaidLocal=_localInputs-_cutbankWeatherWaits,otherLocalLimit=CutbankLocalLimit,weatherWaitLimit=CutbankWeatherWaitLimit,mapSteps=_mapSteps});
            Check("cutbank_saved_aftermath",Tick==savedTick && Gear(Player)==savedGear && Packed("SoddenFieldDressing")==1
                && Owner(_cutbankBench).GetPart<RepairablePart>().Repaired && CountGraphId(_cutbankSource)==0
                && CountGraphId(_cutbankSpurCrop)==0 && CountGraphId(_cutbankShelterCrop)==1
                && works.GetReadOnlyEntities().Single(e=>e.ID==_cutbankLocker).GetPart<ContainerPart>().Contents.Count==0);
        }

        string CargoIds() => string.Join("|",Player.GetPart<InventoryPart>().Objects
            .Where(e=>e.BlueprintName=="SalvagedTimber").OrderBy(e=>e.ID,StringComparer.Ordinal).Select(e=>e.ID+"="+Units(e)));

        IEnumerator CutbankSave(string comparison=null)
        {
            yield return Tap(Key.F5); yield return Settled();
            Require(MessageLog.GetLast()=="Game saved.","ordinary isolated save");
            _checkpointHash=HashFile(SaveFile());
            _cutbankComparisonSave=comparison==null?null:CopyEarnedCheckpoint("cutbank-"+comparison);
            if(_cutbankComparisonSave!=null)
                Require(HashFile(_cutbankComparisonSave)==_checkpointHash,"literal copy of the earned native F5 save");
        }

        IEnumerator CutbankReloadComparison()
        {
            Require(SaveGameService.FlushPendingSaves(),"complete pending native travel saves before selecting the comparison file");
            string quick=SaveFile();
            Require(quick.StartsWith(Path.GetFullPath(_ownedRoot).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.Ordinal)
                && _cutbankComparisonSave!=null && HashFile(_cutbankComparisonSave)==_checkpointHash,
                "the comparison uses the isolated active slot and the exact earned checkpoint");
            string before=HashFile(quick);
            if(before!=_checkpointHash)File.Copy(_cutbankComparisonSave,quick,true);
            Require(HashFile(quick)==_checkpointHash,"exact original compressed bytes restored before ordinary F6");
            _observations.Add(new {phase="cutbank-comparison-slot",snapshot=Path.GetFileName(_cutbankComparisonSave),
                before,expected=_checkpointHash,travelAutosaveReplaced=before!=_checkpointHash});
            yield return Reload(Player);
        }

        IEnumerator CutbankRestore(int tick)
        {
            var previous=Player;
            yield return CutbankReloadComparison();
            Require(!ReferenceEquals(previous,Player) && At.X==60 && At.Y==12 && WorldClock.CurrentTick==tick
                && Zone.ZoneID==SoddenDistrictPlan.CrossingZoneID && CargoIds()==_cutbankTimber
                && Packed("SalvagedTimber")==4 && Packed("KnotflaxCord")==2 && Packed("SumpsievePad")==0
                && HashFile(SaveFile())==_checkpointHash,"loaded earned east fork with identical stock and time");
        }

        bool SameCutbankWeather(int tick,int duration,bool rain)
        {
            for(int t=tick;t<tick+duration;)
            {
                var weather=CutbankWeather(t);
                if(!weather.Valid || weather.Raining!=rain)return false;
                t=(int)weather.UntilTick;
            }
            return true;
        }

        int NextCutbankStart(bool rain)
        {
            int now=WorldClock.CurrentTick;
            // Both full routes stop on the crop for a paid harvest and pickup.
            // The wet low route takes 46 steps with 42 half-turn surcharges.
            int duration=rain ? 690 : 560;
            for(int offset=0;offset<=RegionalWeather.CycleWindows;offset++)
            {
                int candidate=offset==0 ? now : (now/RegionalWeather.WindowTicks+offset)*RegionalWeather.WindowTicks;
                if(SameCutbankWeather(candidate,duration,rain))return candidate;
            }
            throw new InvalidOperationException("No uninterrupted comparison weather in a complete regional cycle.");
        }

        static List<(int x,int y)> TraceCutbank(params (int x,int y)[] corners)
        {
            var result=new List<(int x,int y)> {corners[0]};
            foreach (var target in corners.Skip(1))
            {
                var at=result[result.Count-1];
                while (at!=target)
                {
                    at=(at.x+Math.Sign(target.x-at.x),at.y+Math.Sign(target.y-at.y));
                    result.Add(at);
                }
            }
            return result;
        }
        static List<(int x,int y)> FirmBank() => TraceCutbank((60,12),(60,19),(59,20),(21,20),(20,19),(20,12));
        static List<(int x,int y)> LowTrack() => TraceCutbank((60,12),(59,13),(51,13),(50,14),(50,16),
            (49,17),(41,17),(40,18),(40,19),(40,18),(39,17),(31,17),(30,16),(30,14),(29,13),(21,13),(20,12));
        static List<(int x,int y)> EscapeTrack() => TraceCutbank((60,12),(59,13),(51,13),(50,14),(50,16),
            (49,17),(41,17),(40,18),(40,19),(39,20),(21,20),(20,19),(20,12));

        sealed class CutbankLeg { public int Steps,Ticks,RainSteps,Surcharge,LowEntries; public bool FirmExit; }
        bool CutbankPassable(Cell cell) => cell!=null && Zone.CanPlaceFootprint(Player,cell.X,cell.Y)
            && !cell.Occupants.Any(e=>e!=Player && e.HasTag("Creature") || e.HasPart<LiquidPoolPart>());

        // Real walking can cross coatings or come close to an animal. The generic
        // route observer rejects both. Record that disagreement before sending a key.
        void CutbankFootprint(Cell cell,string reason)
        {
            var tile=Zone.TileState.Get(cell.X,cell.Y);
            _observations.Add(new {phase="cutbank-step-inspection",reason,tick=WorldClock.CurrentTick,
                fromX=At.X,fromY=At.Y,toX=cell.X,toY=cell.Y,playerHp=Player.GetStatValue("Hitpoints"),
                placeable=Zone.CanPlaceFootprint(Player,cell.X,cell.Y),
                occupants=cell.Occupants.Select(e=>new {e.ID,e.BlueprintName,solid=e.GetPart<PhysicsPart>()?.Solid}).ToArray(),
                tile=tile==null?null:new {tile.Heat,tile.Cold,tile.Cloud,tile.Charge,coatings=tile.Coatings.Select(c=>c.Id).ToArray()},
                nearby=Zone.GetReadOnlyEntities().Where(e=>e!=Player && e.HasTag("Creature") && SpatialQuery.DistanceToCell(Zone,e,cell.X,cell.Y)<=3)
                    .Select(e=>new {e.ID,e.BlueprintName,x=Zone.GetEntityCell(e).X,y=Zone.GetEntityCell(e).Y,hp=e.GetStatValue("Hitpoints")}).ToArray()});
        }

        Cell CutbankNext(Cell target)
        {
            var pending=new Queue<Cell>();
            var first=new Dictionary<Cell,Cell>{{At,null}};
            pending.Enqueue(At);
            while(pending.Count>0)
            {
                var from=pending.Dequeue();
                foreach(var move in Steps.OrderBy(d=>Math.Max(Math.Abs(from.X+d.x-target.X),Math.Abs(from.Y+d.y-target.Y))))
                {
                    var candidate=Zone.GetCell(from.X+move.x,from.Y+move.y);
                    if(!CutbankPassable(candidate) || first.ContainsKey(candidate)
                        || Math.Max(Math.Abs(candidate.X-target.X),Math.Abs(candidate.Y-target.Y))>3)continue;
                    first[candidate]=from==At?candidate:first[from];
                    if(candidate==target)return first[candidate];
                    pending.Enqueue(candidate);
                }
            }
            return null;
        }

        IEnumerator CutbankStep(int x,int y)
        {
            var target=Zone.GetCell(x,y);
            bool required=(x,y)==(40,19) || (x,y)==(40,20) || (x,y)==(41,17) || y==12 && (x==20 || x==60);
            for(int attempt=0;At!=target;attempt++)
            {
                Require(attempt<10,"bounded local recovery at a blocked cutbank waypoint");
                if(!CutbankPassable(target))
                {
                    CutbankFootprint(target,"occupied or impassable planned cell");
                    if(!required)yield break;
                    yield return Paid(Tap(Key.Period),"local","cutbank-wait-for-occupied-waypoint");
                    continue;
                }
                var next=CutbankNext(target);
                if(next==null)
                {
                    CutbankFootprint(target,"no legal short dry detour");
                    Require(false,"dry local alternatives exhausted for this waypoint");
                }
                if(next!=target || !Safe(Zone,next,ThreatClearance))
                    CutbankFootprint(next,next==target?"passable with nearby threat or surface exposure":"legal local detour");
                var from=At;int tick=Tick,world=WorldClock.CurrentTick,energy=Energy,hp=Player.GetStatValue("Hitpoints");
                var weather=CutbankWeather(world);
                _cutbankStepSurcharge=WalkingFootingPart.EntrySurcharge(next);
                bool low=next.Occupants.Any(e=>e.GetProperty("SoddenDistrict.Role")=="low-track");
                yield return Paid(Tap(Direction(next.X-from.X,next.Y-from.Y)),"local","ground-step");
                if(At!=next)
                {
                    CutbankFootprint(next,"input spent without reaching selected cell");
                    continue;
                }
                _cutbankWalked++;_cutbankEffort+=_cutbankStepSurcharge;
                if(weather.Raining)_cutbankWetMoves++;
                if(low)_cutbankLowMoves++;
                _cutbankMovementTrace?.Add(new {fromX=from.X,fromY=from.Y,toX=At.X,toY=At.Y,world,
                    tickCost=WorldClock.CurrentTick-world,hpBefore=hp,hpAfter=Player.GetStatValue("Hitpoints"),energy,afterEnergy=Energy,
                    paid=(Tick-tick)*Player.GetStatValue("Speed")+energy-Energy, surcharge=_cutbankStepSurcharge,weather.Raining,weather.Window,low});
            }
        }

        IEnumerator CutbankWalk(string course,string band,CutbankLeg result)
        {
            var points=course=="bank"?TraceCutbank((60,12),(60,19),(59,20),(41,20),(40,19),(39,20),(21,20),(20,19),(20,12))
                :course=="low"?LowTrack():EscapeTrack();
            int begin=WorldClock.CurrentTick;
            var steps=new List<object>();
            _cutbankMovementTrace=steps;
            int walked=_cutbankWalked,effort=_cutbankEffort,wetMoves=_cutbankWetMoves,lowEntries=_cutbankLowMoves;
            string cargo=CargoIds();
            int localStart=_localInputs;
            string padId=null;
            foreach(var point in points.Skip(1))
            {
                var weather=CutbankWeather(WorldClock.CurrentTick);
                var cell=Zone.GetCell(point.x,point.y);
                Require(weather.Valid && cargo==CargoIds(), "same actual timber and known weather before paid step");
                yield return CutbankStep(point.x,point.y);
                if(point==(40,19))
                {
                    string label="timber-"+band+(course=="escape"?"-escape":course=="bank" && band!="ordinary-arrival"?"-bank":"")+"-ripe-at-return";
                    yield return CutbankGather(label,band+"-"+course);
                    padId=Player.GetPart<InventoryPart>().Objects.Single(e=>e.BlueprintName=="SumpsievePad").ID;
                }
                if(course=="escape" && point==(39,20))
                {
                    result.FirmExit=At==cell && WalkingFootingPart.EntrySurcharge(cell)==0;
                    yield return Capture("timber-escape-firm-bank");
                }
                if(course=="low" && point==(41,17) && band!="ordinary-arrival")
                {
                    var floor=Zone.GetCell(40,17).Objects.Single(e=>e.GetProperty("SoddenDistrict.Role")=="low-track");
                    int readingTick=WorldClock.CurrentTick;
                    yield return WorldAction(floor,"Examine");
                    yield return CutbankReadAndClose("timber-"+band+"-low-ground");
                    string words=NormalizeText(_readerText).ToLowerInvariant();
                    Require(WorldClock.CurrentTick==readingTick && words.Contains("spur")
                        && (weather.Raining ? words.Contains("half a stride") : words.Contains("usual pace")),
                        "native ground Examine discloses current footing and the halfway exit");
                    _observations.Add(new {phase="cutbank-live-ground-reader",band,owner=floor.ID,text=_readerText,readingTick});
                    yield return CloseNormal();
                }
            }
            _cutbankMovementTrace=null;
            result.Steps=_cutbankWalked-walked;result.Surcharge=_cutbankEffort-effort;
            result.RainSteps=_cutbankWetMoves-wetMoves;result.LowEntries=_cutbankLowMoves-lowEntries;
            result.Ticks=WorldClock.CurrentTick-begin;
            _observations.Add(new {phase="cutbank-keyboard-crossing",band,course,begin,end=WorldClock.CurrentTick,
                plannedMoves=points.Count-1,result.Steps,result.Ticks,result.Surcharge,result.LowEntries,result.RainSteps,result.FirmExit,startTimber=cargo,endTimber=CargoIds(),steps,padId,paidInputs=_localInputs-localStart,crop=_cutbankSpurCrop});
            Require(At.X==20 && At.Y==12 && cargo==CargoIds() && Packed("SalvagedTimber")==4,"actual western shore with all four works timber");
        }
        IEnumerator CutbankGather(string label,string route)
        {
            var cell=At;
            var crop=cell.Objects.Single(e=>e.ID==_cutbankSpurCrop);
            var growth=crop.GetPart<CropPart>();
            yield return WorldAction(crop,"Examine");
            yield return CutbankReadAndClose(label);
            _observations.Add(new {phase="cutbank-actual-spur-harvest",route,worldTick=WorldClock.CurrentTick,
                crop=crop.ID,crop.BlueprintName,growth.GrowthStage,growth.TicksInStage,growth.MoistureTicks,text=_readerText});
            Require(growth.GrowthStage==2 && NormalizeText(_readerText).ToLowerInvariant().Contains("ripe") && Packed("SumpsievePad")==0,
                "the originally watered spur bed can supply the first pads");
            yield return ConnectedHarvest(crop,"SumpsievePad");
            Require(At==cell && Packed("SumpsievePad")==2,"picked up two pads supplied by this crossing");
        }

        void RecordCutbankDelivery(string route,int tick,int local,int map)
        {
            var bench=Owner(_cutbankBench);
            _observations.Add(new {phase="cutbank-matched-works-to-bench", route, worksTick=tick, endTick=WorldClock.CurrentTick,
                elapsed=WorldClock.CurrentTick-tick, localInputs=_localInputs-local, mapInputs=_mapSteps-map,
                startTimber=_cutbankTimber, endTimber=CargoIds(), bench=bench.ID, benchRepaired=bench.GetPart<RepairablePart>().Repaired,
                cord=Packed("KnotflaxCord"), pads=Packed("SumpsievePad"), dressings=Packed("SoddenFieldDressing"),
                homeBed=CountGraphId(_cutbankShelterCrop),spurBed=CountGraphId(_cutbankSpurCrop),
                x=At.X,y=At.Y,zone=Zone.ZoneID,drams=TradeSystem.GetDrams(Player)});
        }
        IEnumerator CutbankService(string check)
        {
            if(Zone.ZoneID==SoddenDistrictPlan.CrossingZoneID)
                yield return SoddenEdge(false,SoddenDistrictPlan.StopZoneID);
            Require(Zone.ZoneID==SoddenDistrictPlan.StopZoneID,"returned to the same shelter");
            if(check=="cutbank_atlas_return")
            {
                var homeCrop=Owner(_cutbankShelterCrop);
                Require(Packed("SumpsievePad")==0 && CountGraphId(_cutbankSpurCrop)==1,"the atlas bypass left the spur bed standing");
                yield return ConnectedHarvest(homeCrop,"SumpsievePad");
            }
            else Require(CountGraphId(_cutbankSpurCrop)==0 && CountGraphId(_cutbankShelterCrop)==1,
                "the walking route preserves the home bed and spends the spur harvest");
            var bench=Owner(_cutbankBench);yield return DistrictApproach(bench,180);
            int before=TradeSystem.GetDrams(Player);
            yield return Paid(WorldAction(bench,RepairablePart.RepairCommand),"local","cutbank-repair-bench");
            yield return Paid(WorldAction(bench,SoddenPreparationPart.PrepareCommand),"local","cutbank-make-dressing");
            Check(check,bench.GetPart<RepairablePart>().Repaired && Packed("SalvagedTimber")==2
                && Packed("SoddenFieldDressing")==1 && Packed("KnotflaxCord")==1 && Packed("SumpsievePad")==1
                && TradeSystem.GetDrams(Player)==before-2 && Owns(Player,OwnerOrCarried(_cutbankHatchet)));
            if(check=="cutbank_restored_service") yield return Capture("timber-repaired-shelter");
        }
    }
}
