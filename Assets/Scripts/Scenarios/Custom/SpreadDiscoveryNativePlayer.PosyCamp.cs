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
        const string PosyTownZone = "Overworld.5.9.0", PosyPatchZone = "Overworld.8.12.0";
        const string PosyIntent = "Compare a town pose and one resin harvest with supplying the original cast and raising an additional resin crop for the same worn cloak.";
        const string PosyLimits = "Guided keyboard comparison on one retained town save. The driver knows the route. Wildlife and town occupants take normal turns. This does not measure first-time recognition.";
        readonly string[] PosyChecks = { "posy_arrival", "posy_cloak_and_town", "posy_disk_return" };
        bool _posyCamp, _posyDirect, _posySingleVisit, _posyLeftTown;
        bool PosyEvidence => HasYardCapture("posy-arrival") && HasYardCapture("posy-bench-before") && HasYardCapture("posy-resolved");
        Entity PosyCloak => CartStock().SingleOrDefault(e => e.ID == "2705");
        bool PosyArt(string suffix) => SettlementManager.Current.HasCondition(PosyTownZone, "Posy." + suffix);

        public void InitializePosyCamp(ScenarioContext context, bool direct, bool singleVisit)
        {
            _posyCamp = true;
            _posyDirect = direct;
            _posySingleVisit = singleVisit;
            _openingExpectedSeed = 65;
            Initialize(context, connectedBuild: "duelist");
        }

        void PosyRecord(string stage)
        {
            _observations.Add(new { phase="posy-outing", stage, tick=Tick, zone=Zone.ZoneID, at=At?.X+","+At?.Y,
                hp=Player.GetStatValue("Hitpoints"), money=TradeSystem.GetDrams(Player), regard=PlayerReputation.Get("BowerFolk"),
                sealedCast=PosyArt("CompositionSealed"), posed=PosyArt("YouWereHeld"), localInputs=_localInputs, mapSteps=_mapSteps,
                armor=PosyCloak?.GetPart<ArmorPart>()?.AV, lacquered=PosyCloak?.Parts.OfType<EnhancementLacquered>().Any(),
                stock=CartStock().Select(e=>new{e.ID, e.BlueprintName, units=Units(e)}).ToArray(),
                plants=Zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="PitchpodCrop").Select(e=>new{e.ID,
                    at=Zone.GetEntityPosition(e).ToString(),stage=e.GetPart<CropPart>().GrowthStage,moisture=e.GetPart<CropPart>().MoistureTicks}).ToArray() });
            WriteReport();
        }

        IEnumerator PosyRoute(Func<Cell,bool> goal, string label)
        {
            if (Zone.ZoneID != PosyPatchZone)
            {
                yield return WheelWalk(goal, label);
                yield break;
            }

            for (int step = 0; step < 60 && CartAlive && !goal(At); step++)
            {
                yield return WheelMedicine(label);
                if (!CartAlive) yield break;
                var direct = PathTo(goal, clearance: 0, requireOpenShoulder: false);
                if (direct == null || direct.Count == 0) yield break;
                var wider = PathTo(goal, clearance: 2, requireOpenShoulder: false);
                var path = wider != null && wider.Count <= direct.Count + 2 ? wider : direct;
                var next = path[0];
                _observations.Add(new { phase="posy-field-step", label, tick=Tick, from=At.X+","+At.Y,
                    to=next.x+","+next.y, shortest=direct.Count, wider=wider?.Count });
                yield return Paid(Tap(Direction(next.x-At.X,next.y-At.Y)), "local", "posy-walk-"+label);
                if (!CartAlive || At.X != next.x || At.Y != next.y) yield break;
            }
        }

        IEnumerator PosyWalkTo(Entity target, string label)
        {
            Require(target != null && Zone.GetEntityCell(target) != null, "a placed target for " + label);
            bool Reached(Cell c) => SpatialQuery.DistanceToCell(Zone,target,c.X,c.Y)<=1;
            for(int attempt=0;attempt<5 && CartAlive && !Reached(At);attempt++)
            {
                yield return PosyRoute(Reached,label);
                if(!CartAlive || Reached(At)) break;
                PosyRecord("approach interrupted " + label);
                var door=Zone.GetReadOnlyEntities().Where(e=>e.GetPart<DoorPart>() is {IsClosed:true} part && part.CanOperate(Player,Zone)
                    && SpatialQuery.Distance(Zone,e,target)<=8)
                    .OrderBy(e=>SpatialQuery.Distance(Zone,e,target)).ThenBy(e=>SpatialQuery.Distance(Zone,e,Player)).FirstOrDefault();
                if(door!=null)
                {
                    yield return WheelWalk(c=>SpatialQuery.DistanceToCell(Zone,door,c.X,c.Y)<=1,label+"-door");
                    if(CartAlive && SpatialQuery.Distance(Zone,Player,door)<=1 && door.GetPart<DoorPart>().IsClosed)
                    {
                        yield return Paid(WorldAction(door,DoorPart.OpenCommand),"local","posy-open-"+label);
                        continue;
                    }
                }
                if(CartAlive)yield return Paid(Tap(Key.Period),"local","posy-wait-at-"+label);
            }
            Require(CartAlive && Reached(At), "reachable " + label);
        }

        IEnumerator PosyVisit(string destination)
        {
            if (!_posyLeftTown && Zone.ZoneID == PosyTownZone)
            {
                _posyLeftTown = true;
                yield return PosyBank("posy-town-departure");
            }
            PosyRecord("before departure to " + destination);
            yield return TravelSurface(destination);
            Require(CartAlive && Zone.ZoneID == destination, "ordinary arrival at " + destination);
            PosyRecord("arrived at " + destination);
        }

        IEnumerator PosyGather(Entity crop, string label, bool keepRoot=false)
        {
            yield return PosyWalkTo(crop,label);
            string command=keepRoot ? "PickRipeProduce" : "GatherCrop";
            int before=Packed("PitchpodResin");
            var cell=Zone.GetEntityCell(crop);
            var former=cell.Objects.Where(e=>e.BlueprintName=="PitchpodResin").ToDictionary(e=>e.ID,Units);
            yield return PumpLessonOpen(crop,command,null,"posy-harvest-"+label);
            var offer=SillMenu.SingleOrDefault(a=>a.Command==command && !a.IsDisabled);
            Require(offer!=null,"ripe pitchpod offers " + command);
            yield return Paid(MenuAction(command),"local","posy-gather-"+label);
            if (CartAlive && keepRoot && Packed("PitchpodResin")==before)
            {
                var resin=cell.Objects.SingleOrDefault(e=>e.BlueprintName=="PitchpodResin"
                    && (!former.TryGetValue(e.ID,out int oldUnits) || Units(e)>oldUnits));
                Require(resin!=null && Zone.GetEntityCell(crop)==cell,"picked resin on the ground beside its retained roots");
                yield return PosyRoute(c=>c==cell,"collect resin beside its roots");
                Require(At==cell,"reach the actual picked resin");
                yield return Paid(PenPickup(resin),"local","collect-"+label);
            }
            Require(CartAlive && Packed("PitchpodResin")>before,"the harvested resin entered the pack");
            PosyRecord("gathered " + label);
        }

        IEnumerator PosyHarvest(string label)
        {
            var crop=Zone.GetReadOnlyEntities().FirstOrDefault(e=>e.BlueprintName=="PitchpodCrop" && e.GetPart<CropPart>().GrowthStage==2);
            Require(crop!=null,"a real ripe pitchpod in this patch");
            var cell=Zone.GetEntityCell(crop);
            yield return PosyGather(crop,label);
            var seed=cell.Objects.FirstOrDefault(e=>e.BlueprintName=="PitchpodSeed");
            var pack=Player.GetPart<InventoryPart>();
            if(seed!=null && Packed("PitchpodSeed")==0 && (pack.MaxWeight<0 || (long)pack.GetCarriedWeight()+InventoryPart.GetItemWeight(seed)<=pack.MaxWeight))
            {
                yield return PosyRoute(c=>c==cell,"retrieve original pitchpod seed");
                if (At==cell) yield return Paid(PenPickup(seed),"local","posy-seed-pickup");
            }
            PosyRecord("seed custody after " + label);
        }

        string PosySignature() => string.Join("|",Player.ID,Tick,Zone.ZoneID,At.X,At.Y,Player.GetStatValue("Hitpoints"),
            TradeSystem.GetDrams(Player),PlayerReputation.Get("BowerFolk"),Gear(Player),PosyCloak?.GetPart<ArmorPart>()?.AV,
            PosyArt("CompositionSealed"),PosyArt("YouWereHeld"));

        IEnumerator PosyBank(string label)
        {
            string before=PosySignature();
            yield return CutbankSave();
            string copy=CopyEarnedCheckpoint(label), metadata=HydroMetadataPath(copy);
            File.Copy(HydroMetadataPath(SaveFile()),metadata,false);
            string sha=HashFile(copy),metasha=HashFile(metadata);
            var old=Player;
            yield return Reload(old);
            Require(!ReferenceEquals(old,Player) && PosySignature()==before && HashFile(SaveFile())==sha &&
                HashFile(HydroMetadataPath(SaveFile()))==metasha,"Posy state and both save files survive a disk reload");
            _observations.Add(new{phase="posy-save",label,tick=Tick,hp=Player.GetStatValue("Hitpoints"),
                save=Path.GetFileName(copy),sha,metadata=Path.GetFileName(metadata),metasha});
            PosyRecord(label);
            yield return Capture(label);
        }

        IEnumerator PosyJourney(BootMenuController boot)
        {
            string quick=Path.Combine(_ownedRoot,CartGame,"Quick.sav.gz");
            Require(boot?.IsActive==true && SaveGameService.SaveRootOverride==_ownedRoot && SaveGameService.FlushPendingSaves()
                && File.Exists(Path.Combine(UnityEngine.Application.dataPath,"..",".design-lab-verification"))
                && HashFile(quick)=="2cf94b6d60347bbf6915bc3140899ab11299183a03ecd65134bdb02d9c9f757f"
                && HashFile(HydroMetadataPath(quick))=="47022b247a95fdcf9323ab1493ba6d15e89449f8b2fb3976226bb612189e65b9",
                "Continue from the archived town arrival in an isolated verification project");
            yield return Tap(Key.C);
            if(State=="AwaitingTalkDirection")yield return Tap(Key.Escape);
            yield return CloseNormal();
            _started=true;
            _connectedOriginalDaggerId="2703";
            bool start=!DevMode.Enabled && Manager.WorldSeed==65 && Tick==16590 && Zone.ZoneID==PosyTownZone &&
                TradeSystem.GetDrams(Player)==66 && Player.GetStatValue("Hitpoints")==40 && PlayerReputation.Get("BowerFolk")==0 &&
                Packed("PitchpodResin")==0 && PosyCloak?.GetPart<ArmorPart>()?.AV==1;
            Check("posy_arrival",start);Require(start,"registered Posy pack, standing, town and original cloak");
            PosyRecord("title Continue");
            yield return Capture("posy-arrival");
            if (_posyDirect) yield return PosyTownDirect();
            else if (_posySingleVisit) yield return PosySingleVisitOuting();
            else yield return PosyFieldOuting();
            bool Result() => CartAlive && Zone.ZoneID==PosyTownZone && PosyPitchpodNote!=null && PosyCloak?.Parts.OfType<EnhancementLacquered>().Any()==true &&
                PosyCloak.GetPart<ArmorPart>().AV==2 && PosyArt(_posyDirect?"YouWereHeld":"CompositionSealed") &&
                !PosyArt(_posyDirect?"CompositionSealed":"YouWereHeld");
            Check("posy_cloak_and_town",Result());Require(Result(),"original treated cloak and chosen town outcome");
            yield return PosyBank("posy-resolved");
            Check("posy_disk_return",Result());
        }
    }
}
