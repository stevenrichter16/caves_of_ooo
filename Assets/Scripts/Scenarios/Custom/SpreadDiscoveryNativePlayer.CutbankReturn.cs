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
        int _cutbankStepSurcharge;
        string _cutbankHatchet, _cutbankTimber, _cutbankBench, _cutbankLocker, _cutbankSource;
        const string CutbankIntent = "Earn four timber at the peat works. Read the east fork, walk home in the current weather, then compare two complete crossings from an earned native save in each observed weather. Recover from choosing wet ground and use the cargo at the shelter.";
        const string CutbankLimits = "One scripted seed-2 Duelist and known surface destinations. The observer knows route coordinates and the future regional windows to select matched comparison starts. Ordinary waits advance time. Each pair shares a saved stock, clock and position. AI random streams can differ after F6. The first homeward crossing uses the weather on arrival.";
        static readonly string[] CutbankChecks = {
            "ordinary_start", "cutbank_hatchet_bought", "cutbank_shelter_need", "cutbank_real_load",
            "cutbank_east_forecast", "cutbank_first_return", "cutbank_first_repair",
            "cutbank_fair_comparison", "cutbank_rain_comparison", "cutbank_left_soft_track",
            "cutbank_restored_service", "cutbank_saved_aftermath"
        };
        bool CutbankEvidenceComplete => new[] { "timber-hatchet-confirmation", "timber-works-load",
            "timber-east-fork-page-0", "timber-fair-fork-page-0", "timber-rain-fork-page-0",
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

        Entity CutbankNotice => Zone.GetReadOnlyEntities().Single(e => e.GetProperty("SoddenDistrict.Role")=="east-notice");
        IEnumerator CutbankRead(string label)
        {
            var notice=CutbankNotice;
            Require(At.X==60 && At.Y==12 && Zone.GetEntityCell(notice).IsVisible && SpatialQuery.Distance(Zone,Player,notice)<=1,
                "actual visible east fork notice beside the loaded traveler");
            int tick=WorldClock.CurrentTick;
            yield return WorldAction(notice,"Examine");
            yield return ReadPages(label);
            string words=NormalizeText(_readerText).ToLowerInvariant();
            var weather=CutbankWeather(tick);
            _observations.Add(new {phase="cutbank-live-reader",label,notice=notice.ID,text=_readerText,weather.Raining,tick,weather.UntilTick,visible=Zone.GetEntityCell(notice).IsVisible});
            Require(weather.Valid && words.Contains("south") && words.Contains("peat") && (weather.Raining ? words.Contains("rain") : words.Contains("fair weather")), "east fork explains the ground and the southern alternative");
            yield return CloseNormal();
        }

        IEnumerator CutbankJourney()
        {
            yield return CutbankPurchase();
            yield return TravelSurface(SoddenDistrictPlan.StopZoneID);
            var bench=SoddenOwner("SoddenDressingBench");_cutbankBench=bench.ID;
            yield return DistrictApproach(bench,180); yield return WorldAction(bench,"Examine");
            yield return ReadPages("timber-shelter-need"); yield return CloseNormal();
            var crop=Zone.GetReadOnlyEntities().Single(e=>e.BlueprintName=="SumpsieveCrop" && e.GetPart<CropPart>().GrowthStage==2);
            yield return ConnectedHarvest(crop,"SumpsievePad");
            Check("cutbank_shelter_need",!bench.GetPart<RepairablePart>().Repaired && Packed("SalvagedTimber")==0 && Packed("SumpsievePad")==2);
            yield return SoddenEdge(true,SoddenDistrictPlan.CrossingZoneID);
            yield return DistrictWalk(Zone.GetCell(20,12),180);
            foreach(var point in FirmBank().AsEnumerable().Reverse().Skip(1))
                yield return StepTo(point.x,point.y);
            yield return SoddenEdge(true,SoddenDistrictPlan.WorksZoneID);
            var locker=SoddenOwner("SoddenWorksLocker");_cutbankLocker=locker.ID;
            yield return DistrictApproach(locker,180); yield return Paid(DistrictTakeCache(locker,locker.GetPart<ContainerPart>().Contents.ToArray()),"local","cutbank-finite-locker");
            var source=SoddenOwner("SoddenWorksSalvage");_cutbankSource=source.ID;
            yield return DistrictApproach(source,180);
            yield return Paid(WorldAction(source,"Harvest"),"local","cutbank-chop-four-timber");
            _cutbankTimber=CargoIds();
            Check("cutbank_real_load", Packed("SalvagedTimber")==4 && Packed("KnotflaxCord")==2 && Packed("SumpsievePad")==2
                && Owns(Player,OwnerOrCarried(_cutbankHatchet)) && CountGraphId(source.ID)==0 && locker.GetPart<ContainerPart>().Contents.Count==0);
            yield return Capture("timber-works-load");
            yield return SoddenEdge(false,SoddenDistrictPlan.CrossingZoneID);yield return DistrictWalk(Zone.GetCell(60,12),140);
            yield return CutbankRead("timber-east-fork");
            Check("cutbank_east_forecast",CutbankWeather(WorldClock.CurrentTick).Valid && CargoIds()==_cutbankTimber);
            yield return CutbankSave();
            int earnedTick=WorldClock.CurrentTick;
            bool arrivalRain=CutbankWeather(earnedTick).Raining;
            var first=new CutbankLeg();
            yield return CutbankWalk(arrivalRain ? "bank" : "low","ordinary-arrival",first);
            Check("cutbank_first_return",At.X==20 && At.Y==12 && CargoIds()==_cutbankTimber && first.Steps>0);
            yield return CutbankService("cutbank_first_repair");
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
                    Require(++waits<=800,"bounded ordinary weather wait");
                    yield return Paid(Tap(Key.Period),"local","cutbank-wait-for-weather");
                }
                string band=rain ? "rain" : "fair";
                _observations.Add(new {phase="cutbank-natural-waits",band,before,desired,after=WorldClock.CurrentTick,waits});
                yield return CutbankRead("timber-"+band+"-fork");
                yield return CutbankSave();
                int forkTick=WorldClock.CurrentTick;
                var low=new CutbankLeg();var bank=new CutbankLeg();
                yield return CutbankWalk("low",band,low);
                yield return CutbankRestore(forkTick);
                yield return CutbankWalk("bank",band,bank);
                Check("cutbank_"+band+"_comparison", low.Steps==44 && bank.Steps==54 && (rain ? low.Ticks>bank.Ticks : low.Ticks<bank.Ticks)
                    && low.RainSteps==(rain ? low.Steps : 0) && bank.RainSteps==(rain ? bank.Steps : 0)
                    && low.Surcharge==(rain ? 43*500 : 0) && bank.Surcharge==0);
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
            Check("cutbank_saved_aftermath",Tick==savedTick && Gear(Player)==savedGear && Packed("SoddenFieldDressing")==1
                && Owner(_cutbankBench).GetPart<RepairablePart>().Repaired && CountGraphId(_cutbankSource)==0
                && works.GetReadOnlyEntities().Single(e=>e.ID==_cutbankLocker).GetPart<ContainerPart>().Contents.Count==0);
        }

        string CargoIds() => string.Join("|",Player.GetPart<InventoryPart>().Objects
            .Where(e=>e.BlueprintName=="SalvagedTimber").OrderBy(e=>e.ID,StringComparer.Ordinal).Select(e=>e.ID+"="+Units(e)));

        IEnumerator CutbankSave()
        {
            yield return Tap(Key.F5); yield return Settled();
            Require(MessageLog.GetLast()=="Game saved.","ordinary isolated save");
            _checkpointHash=HashFile(SaveFile());
        }

        IEnumerator CutbankRestore(int tick)
        {
            var previous=Player;
            yield return Reload(previous);
            Require(!ReferenceEquals(previous,Player) && At.X==60 && At.Y==12 && WorldClock.CurrentTick==tick
                && Zone.ZoneID==SoddenDistrictPlan.CrossingZoneID && CargoIds()==_cutbankTimber
                && Packed("SalvagedTimber")==4 && Packed("KnotflaxCord")==2 && Packed("SumpsievePad")==2
                && HashFile(SaveFile())==_checkpointHash,"loaded earned east fork with identical stock and time");
        }

        int NextCutbankStart(bool rain)
        {
            int now=WorldClock.CurrentTick;
            // 44 low steps with 43 half-turn surcharges take at most 655
            // ticks for this uninjured speed-100 Duelist. The bank takes 540.
            int duration=rain ? 655 : 540;
            for(int offset=0;offset<=RegionalWeather.CycleWindows;offset++)
            {
                int candidate=offset==0 ? now : (now/RegionalWeather.WindowTicks+offset)*RegionalWeather.WindowTicks;
                bool eligible=true;
                for(int t=candidate;t<candidate+duration;)
                {
                    var weather=CutbankWeather(t);
                    if(!weather.Valid || weather.Raining!=rain){eligible=false;break;}
                    t=(int)weather.UntilTick;
                }
                if(eligible)return candidate;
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
            (49,17),(31,17),(30,16),(30,14),(29,13),(21,13),(20,12));
        static List<(int x,int y)> EscapeTrack() => TraceCutbank((60,12),(59,13),(51,13),(50,14),(50,16),
            (49,17),(40,17),(40,20),(21,20),(20,19),(20,12));

        sealed class CutbankLeg { public int Steps,Ticks,RainSteps,Surcharge; public bool FirmExit; }
        IEnumerator CutbankWalk(string course,string band,CutbankLeg result)
        {
            var points=course=="bank"?FirmBank():course=="low"?LowTrack():EscapeTrack();
            int begin=WorldClock.CurrentTick;
            var steps=new List<object>();
            string cargo=CargoIds();
            foreach(var point in points.Skip(1))
            {
                int tick=WorldClock.CurrentTick,scheduler=Tick,energy=Energy,x=At.X,y=At.Y;
                var weather=CutbankWeather(tick);
                var cell=Zone.GetCell(point.x,point.y);
                int footing=WalkingFootingPart.EntrySurcharge(cell);
                Require(weather.Valid && cargo==CargoIds(), "same actual timber and known weather before paid step");
                yield return StepTo(point.x,point.y);
                int elapsed=WorldClock.CurrentTick-tick;
                steps.Add(new {fromX=x,fromY=y,toX=At.X,toY=At.Y,tick,elapsed,energy,afterEnergy=Energy,footing,weather.Raining,weather.Window,
                    paid=(Tick-scheduler)*Player.GetStatValue("Speed")+energy-Energy});
                result.Steps++;result.Surcharge+=footing;if(weather.Raining)result.RainSteps++;
                if(course=="escape" && point==(40,20))
                {
                    result.FirmExit=footing==0;
                    yield return Capture("timber-escape-firm-bank");
                }
                if(course=="low" && point==(40,17) && band!="ordinary-arrival")
                    yield return Capture("timber-"+band+"-low-ground");
            }
            result.Ticks=WorldClock.CurrentTick-begin;
            _observations.Add(new {phase="cutbank-keyboard-crossing",band,course,begin,end=WorldClock.CurrentTick,
                result.Steps,result.Ticks,result.Surcharge,result.RainSteps,result.FirmExit,startTimber=cargo,endTimber=CargoIds(),steps});
            Require(At.X==20 && At.Y==12 && cargo==CargoIds() && Packed("SalvagedTimber")==4,"actual western shore with all four works timber");
        }
        IEnumerator CutbankService(string check)
        {
            yield return SoddenEdge(false,SoddenDistrictPlan.StopZoneID);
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
