using System;
using System.Collections;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        const string PumpLessonIntent = "Use an earned pump to clear the mire crossing and recover its liquid. Carry the same tool and partly filled flasks on to the Cinderhold salvage tray.";
        const string PumpLessonLimits = "One archived seed-65 Duelist. The driver knows the works, outlet and workshop coordinates and reads the live menus. Walking, food, wildlife, fuel, site generation, stock and health remain live. The snapshots follow ordinary F5/F6 in this Editor.";
        const string PumpPeat = "Overworld.17.7.0", PumpTown = "Overworld.6.6.0";
        const string PumpActor = "2699", PumpHandle = "15189", PumpMire = "9873", PumpBrine = "10242", PumpStill = "15138";
        const string PumpLamp = "5af19e50c1904d1bae18f0978a67e61a";
        string[] PumpLessonChecks => _pumpTrayOnly ? new[] { "tray_original", "tray_reach", "tray_pump", "tray_flask", "tray_pump_return" } : new[] { "peat_original", "peat_outlet_limit", "peat_moved", "peat_caught", "peat_crossed", "peat_clay_saved", "peat_transfer",
            "tray_original", "tray_reach", "tray_pump", "tray_flask", "tray_pump_return" };
        bool PumpLessonEvidence => (_pumpTrayOnly || HasYardCapture("peat-outlet-choices") && HasYardCapture("peat-catch-choice") && HasYardCapture("peat-clay-choice")
            && HasYardCapture("pump-peat-worked") && HasYardCapture("pump-transfer")) && HasYardCapture("tray-wet-choice")
            && HasYardCapture("tray-pump-choice") && HasYardCapture("tray-clean-restored");
        bool _pumpLesson, _pumpTrayOnly;
        string _pumpLessonSave, _pumpLessonOutlet;
        public void InitializePumpLesson(ScenarioContext context, bool trayOnly = false)
        {
            _pumpLesson = true;_pumpTrayOnly=trayOnly;
            _openingExpectedSeed = 65;
            Initialize(context, connectedBuild: "duelist");
        }

        Entity PumpBag(string id) => CartStock().SingleOrDefault(e => e.ID == id);
        Entity PumpGround(string id) => id == null ? null : Zone.GetReadOnlyEntities().SingleOrDefault(e => e.ID == id);
        LiquidVesselPart PumpVessel(string id) => PumpBag(id)?.GetPart<LiquidVesselPart>();
        int PumpPoolAt(int x, int y) => Zone.GetCell(x,y)?.Objects.Sum(e => e.GetPart<LiquidPoolPart>()?.Volume ?? 0) ?? 0;
        string PumpHistory() => string.Join("|", Player.ID, Tick, At.X, At.Y, Zone.ZoneID, Player.GetStatValue("Hitpoints"), TradeSystem.GetDrams(Player),
            Gear(Player), Packed("FireClay"), PumpVessel(PumpMire)?.LiquidId,PumpVessel(PumpMire)?.Volume,PumpVessel(PumpBrine)?.LiquidId,PumpVessel(PumpBrine)?.Volume);
        void PumpLessonObserve(string stage)
        {
            _observations.Add(new {phase="pump-lesson-field",stage,tick=Tick,zone=Zone.ZoneID,position=At==null?null:At.X+","+At.Y,player=Player.ID,
                hp=Player.GetStatValue("Hitpoints"),drams=TradeSystem.GetDrams(Player),outlet=_pumpLessonOutlet,
                stock=CartStock().Select(e=>new{e.ID,e.BlueprintName,qty=Units(e),liquid=e.GetPart<LiquidVesselPart>()?.LiquidId,volume=e.GetPart<LiquidVesselPart>()?.Volume,fuel=e.GetPart<FuelPart>()?.FuelMass}).ToArray(),
                nearby=Zone.GetReadOnlyEntities().Where(e=>At!=null && Zone.GetEntityCell(e)?.IsVisible==true && SpatialQuery.Distance(Zone,Player,e)<=4
                    && (e.HasPart<LiquidPoolPart>() || e.HasPart<ContainedLiquidSourcePart>() || e.ID==PumpStill || e.ID==PumpLamp || e.HasPart<BrainPart>()))
                    .Select(e=>new{e.ID,e.BlueprintName,at=Zone.GetEntityPosition(e).ToString(),liquid=e.GetPart<LiquidPoolPart>()?.LiquidId,volume=e.GetPart<LiquidPoolPart>()?.Volume,
                    fuel=e.GetPart<FuelPart>()?.FuelMass,contents=e.GetPart<ContainerPart>()?.Contents.Select(g=>g.ID+" "+g.BlueprintName).ToArray()}).ToArray(),
                recent=MessageLog.GetRecent(8).ToArray()});
            WriteReport();
        }
        IEnumerator PumpLessonBank(string label)
        {
            string before=PumpHistory();
            yield return CutbankSave();
            string copy=CopyEarnedCheckpoint(label),meta=HydroMetadataPath(copy);
            File.Copy(HydroMetadataPath(SaveFile()),meta,false);
            string sha=HashFile(copy),metasha=HashFile(meta);
            var pre=Player;yield return Reload(pre);
            Require(!ReferenceEquals(pre,Player) && HashFile(SaveFile())==sha && HashFile(HydroMetadataPath(SaveFile()))==metasha && PumpHistory()==before,
                "F5/F6 preserves the original traveler, clock, pack, purse and both flask volumes");
            _pumpLessonSave=copy;
            _observations.Add(new{phase="pump-lesson-save-pair",label,tick=Tick,hp=Player.GetStatValue("Hitpoints"),save=Path.GetFileName(copy),sha,metadata=Path.GetFileName(meta),metasha});
            PumpLessonObserve(label);yield return Capture(label);
        }

        bool PumpTraySide(Entity tray, Cell cell)
        {
            var position=Zone.GetEntityCell(tray);
            return position!=null && Math.Abs(position.X-cell.X)+Math.Abs(position.Y-cell.Y)==1;
        }

        IEnumerator PumpLessonWalk(Func<Cell,bool> reached,string stage)
        {
            yield return WheelWalk(reached,"pump-"+stage);
            if(!CartAlive || _wheelStop!=null){PumpLessonObserve("interrupted "+stage);yield return Capture("pump-interrupted-"+stage);}
            Require(CartAlive && _wheelStop==null && reached(At),"ordinary reach of "+stage);
        }

        IEnumerator PumpLessonOpen(Entity target,string prefix,string group,string capture)
        {
            yield return OpenWorldOwnerMenu(target);
            foreach(var heading in new[]{group,WorldMenuLayout.Carried,group})
            {
                if(SillMenu.Any(a=>a.Command?.StartsWith(prefix,StringComparison.Ordinal)==true))break;
                if(heading!=null && SillMenu.Any(a=>a.Command==WorldInteractionSystem.ToolGroupPrefix+heading))
                    yield return MenuAction(WorldInteractionSystem.ToolGroupPrefix+heading);
            }
            _observations.Add(new{phase="pump-native-choices",capture,tick=Tick,target=target.ID,at=Zone.GetEntityPosition(target).ToString(),
                rows=SillMenu.Select(a=>new{a.Display,a.Command,a.Hint,a.DisabledReason,via=a.Via?.ID}).ToArray()});
            WriteReport();yield return Capture(capture);
        }

        IEnumerator PumpLessonJourney(BootMenuController boot)
        {
            string quick=Path.Combine(_ownedRoot,CartGame,"Quick.sav.gz");
            Require(boot?.IsActive==true && SaveGameService.SaveRootOverride==_ownedRoot && SaveGameService.FlushPendingSaves()
                && File.Exists(Path.Combine(UnityEngine.Application.dataPath,"..",".design-lab-verification"))
                && HashFile(quick)==(_pumpTrayOnly?"b6a6d8a2e04586fdca4acfc858db9f94309ab1fd45839f58a05ccdb9126436ac":"b0ed24d08c390b4c79dbc5c6fc26e1d3761431eefca28db887659978de91d5f9")
                && HashFile(HydroMetadataPath(quick))==(_pumpTrayOnly?"a2fc247570e5e2888d7151ec3f07e5611cf4ba32d14646f726666312f341c675":"553a9e6aacb3ac1baa29a7d486f25c21b6bd4c2d9d35bd19da7f54fd860dab98"),
                "title Continue from exact native PumpAtPeat binary and sidecar");
            yield return Tap(Key.C);if(State=="AwaitingTalkDirection")yield return Tap(Key.Escape);yield return CloseNormal();
            _started=true;_connectedOriginalDaggerId="2703";
            if (_pumpTrayOnly)
            {
                Require(Zone.ZoneID==PumpTown && Tick==5650 && Player.ID==PumpActor && !DevMode.Enabled,
                    "isolated Continue at the earned Cinderhold tray checkpoint");
                yield return PumpLessonBank("tray-resumed-arrival");
                yield return PumpTrayComparison();
                yield break;
            }
            bool start=Tick==4920 && Zone.ZoneID==PumpPeat && At.X==40 && At.Y==12 && Player.ID==PumpActor && Manager.WorldSeed==65
                && Player.GetStatValue("Hitpoints")==22 && TradeSystem.GetDrams(Player)==17 && PumpBag(PumpHandle)?.BlueprintName=="HandPump"
                && PumpBag(PumpStill)!=null && PumpBag(PumpLamp)!=null && PumpVessel(PumpMire)?.Volume==0
                && PumpVessel(PumpBrine) is {LiquidId:"brine",Volume:12} && !Manager.CachedZones.ContainsKey(PumpTown) && !DevMode.Enabled;
            Check("peat_original",start);Require(start,"earned pump, both flasks and previously unvisited Cinderhold");PumpLessonObserve("title Continue");
            yield return PumpLessonWalk(c=>c.X==53 && c.Y==2,"north-bank");
            var source=PumpGround("15136");var other=PumpGround("15135");
            Require(source!=null && other!=null && Zone.GetEntityPosition(source)==(53,3) && PumpPoolAt(52,3)==12 && PumpPoolAt(53,3)==12 && PumpPoolAt(54,2)==0,
                "two untouched twelve-unit mire stocks");
            int before=Tick;string group="PumpLiquid|"+source.ID+"|";
            yield return PumpLessonOpen(source,group,WorldMenuLayout.PumpLiquid,"peat-outlet-choices");
            var offered=SillMenu.Where(a=>!a.IsDisabled && a.Command.StartsWith(group,StringComparison.Ordinal)).ToArray();
            var east=offered.SingleOrDefault(a=>a.Command.StartsWith(group+"54|2|",StringComparison.Ordinal));
            bool limited=east!=null && offered.All(a=>!a.Command.StartsWith(group+"52|3|",StringComparison.Ordinal)) && Tick==before && PumpPoolAt(52,3)==12;
            Check("peat_outlet_limit",limited);Require(limited,"the nearby diagonal pool is outside the hose's cardinal reach; choosing the east outlet remains possible");
            yield return Paid(MenuAction(east.Command),"local","move-mire-to-east-outlet");yield return CloseNormal();
            var receiver=Zone.GetCell(54,2).Objects.SingleOrDefault(e=>e.GetPart<LiquidPoolPart>() is {LiquidId:"bog-mire",Volume:12});
            _pumpLessonOutlet=receiver?.ID;
            bool moved=receiver!=null && Tick>before && PumpGround("15136")==null && PumpPoolAt(53,3)==0 && PumpPoolAt(52,3)==12 && PumpVessel(PumpMire).Volume==0;
            Check("peat_moved",moved);Require(moved,"the pump moved twelve physical mire into the chosen outlet");PumpLessonObserve("east outlet after stroke");
            string fill="FillLiquidVessel|"+receiver.ID+"|bog-mire";
            yield return PumpLessonOpen(receiver,fill,ToolGroups.Fill,"peat-catch-choice");
            var catchRow=SillMenu.SingleOrDefault(a=>!a.IsDisabled && a.Command==fill && a.Via?.ID==PumpMire);
            Require(catchRow!=null,"ordinary east-outlet Fill into original empty flask");
            yield return Paid(MenuAction(catchRow.Command),"local","catch-mire");yield return CloseNormal();
            bool caught=PumpVessel(PumpMire) is {Volume:12,LiquidId:"bog-mire"} && PumpGround(_pumpLessonOutlet)==null && PumpPoolAt(52,3)==12;
            Check("peat_caught",caught);Require(caught,"all twelve units in the actual flask");PumpLessonObserve("outlet collected");
            yield return Paid(Tap(Direction(0,1)),"local","step-into-cleared-inlet");
            bool crossed=CartAlive && At.X==53 && At.Y==3 && PumpPoolAt(53,3)==0;
            Check("peat_crossed",crossed);Require(crossed,"ordinary step into the former mire source");
            yield return PumpLessonWalk(c=>c.X==53 && c.Y==4,"camp-stance");
            var still=PumpBag(PumpStill);var lamp=PumpBag(PumpLamp);
            var setdown=InventorySystem.GetActions(Player,still).SingleOrDefault(a=>!a.IsDisabled && a.Name=="SetDownFixture" && a.ActsOnCell(54,5));
            Require(setdown!=null,"original still has a normal set-down action on the dry southeast square");
            yield return Paid(ItemAction(still,setdown.Command),"local","set-down-original-still");yield return CloseNormal();
            Require(Zone.GetEntityCell(still)==Zone.GetCell(54,5),"exact still stands at the camp");
            int beforeDrop=Tick;
            yield return ItemAction(lamp,"drop");yield return CloseNormal();
            _observations.Add(new{phase="pump-torch-drop",tickBefore=beforeDrop,tickAfter=Tick,owner=lamp.ID,at=Zone.GetEntityPosition(lamp).ToString()});
            Require(Zone.GetEntityCell(lamp)==At,"the exact dropped torch is beside the still");
            int clay=Packed("FireClay");
            yield return PumpLessonOpen(still,"BakeClay|",WorldMenuLayout.Process,"peat-clay-choice");
            var bake=SillMenu.SingleOrDefault(a=>!a.IsDisabled && a.Command=="BakeClay|"+PumpMire+"|12");
            Require(bake!=null,"ordinary still offers one clay from the collected mire");
            yield return Paid(MenuAction(bake.Command),"local","bake-mire");yield return CloseNormal();
            Require(Packed("FireClay")==clay+1 && PumpVessel(PumpMire) is {Volume:4,LiquidId:"bog-mire"} && PumpVessel(PumpBrine) is {Volume:12,LiquidId:"brine"},
                "one original clay, four mire and twelve undisturbed brine");
            yield return Paid(PenPickup(lamp),"local","take-back-torch");yield return CloseNormal();
            string takeUp="TakeUp|"+PumpPeat+"|"+PumpStill;
            yield return PumpLessonOpen(still,takeUp,WorldMenuLayout.ManageStill,"peat-still-take-up");
            yield return Paid(MenuAction(takeUp),"local","pack-earned-still");yield return CloseNormal();
            yield return PumpLessonBank("pump-peat-worked");
            bool worked=PumpBag(PumpHandle)!=null && PumpBag(PumpStill)!=null && PumpBag(PumpLamp)!=null && Packed("FireClay")==clay+1
                && PumpVessel(PumpMire) is {Volume:4,LiquidId:"bog-mire"} && PumpVessel(PumpBrine) is {Volume:12,LiquidId:"brine"} && PumpPoolAt(52,3)==12;
            Check("peat_clay_saved",worked);Require(worked,"worked site and earned supplies survived F5/F6");
            yield return TravelSurface(PumpTown);
            var tray=Zone.GetReadOnlyEntities().SingleOrDefault(e=>e.BlueprintName=="CinderholdOilRecoveryTray");
            Require(tray!=null,"fresh workshop has its ordinary released oil tray");
            yield return PumpLessonWalk(c=>PumpTraySide(tray,c),"workshop-tray");
            yield return WorldAction(tray,"Examine");yield return CutbankReadAndClose("peat-destination-reader");
            _observations.Add(new{phase="pump-first-visit-tray-reader",text=_readerText,tick=Tick,tray=tray.ID});
            yield return PumpLessonBank("pump-transfer");
            var savedTray=Zone.GetReadOnlyEntities().SingleOrDefault(e=>e.ID==tray.ID && e.BlueprintName=="CinderholdOilRecoveryTray");
            bool transfer=Zone.ZoneID==PumpTown && savedTray!=null && SpatialQuery.Distance(Zone,Player,savedTray)==1 && savedTray.GetPart<ContainerPart>().Contents.Any()
                && PumpBag(PumpHandle)!=null && PumpVessel(PumpMire) is {Volume:4,LiquidId:"bog-mire"} && PumpVessel(PumpBrine) is {Volume:12,LiquidId:"brine"};
            Check("peat_transfer",transfer);Require(transfer,"unchanged earned pump and two incompatible flasks at the original workshop tray");
            yield return PumpTrayComparison();
        }
    }
}
