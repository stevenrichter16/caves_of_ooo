using System.Collections;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        const string BrineCamp = "Overworld.15.8.0";
        const string AcidRecoveryIntent = "Recover the original leather armor at Brine Camp with the unspent Duelist, then replay deliberate contact with one natural acid pool from the same arrival.";
        const string AcidRecoveryLimits = "Guided seed-65 travel from a retained save. Known stock and terrain guide a dry route. A separate deliberate exposure does not establish that recovery requires entering acid or receiving a shock.";
        static readonly string[] AcidRecoveryChecks = { "ordinary_start", "acid_earned_departure", "acid_camp_arrival", "acid_armor_accounted", "acid_return_persisted", "acid_exposure_recorded", "acid_final_restored" };
        bool _acidRecovery;
        string _acidLeg;
        bool AcidRecoveryEvidence => HasYardCapture("acid-camp-arrival") && HasYardCapture("acid-armor-outcome") && HasYardCapture("acid-probe-outcome");
        public void InitializeAcidRecovery(ScenarioContext context)
        {
            _acidRecovery = true;
            _openingExpectedSeed = 65;
            Initialize(context, connectedBuild:"duelist");
        }

        void ObserveAcidTravel(string action)
        {
            var coat = Player.GetEffect<LiquidCoveredEffect>();
            var water = Player.GetEffect<WetEffect>();
            var electric = Player.GetEffect<ElectrifiedEffect>();
            _observations.Add(new { phase="acid-travel-turn", leg=_acidLeg, action, tick=Tick, zone=Zone.ZoneID,
                x=At.X, y=At.Y, hp=Player.GetStatValue("Hitpoints"), coat=coat?.LiquidId, amount=coat?.Amount??0,
                moisture=water?.Moisture??0f, charge=electric?.Charge??0f,
                footing=Zone.GetEntityCell(Player).Occupants.Where(e=>e.HasPart<LiquidPoolPart>())
                    .Select(e=>new { e.ID,liquid=e.GetPart<LiquidPoolPart>().LiquidId }).ToArray() });
        }

        IEnumerator BankAcidFork(string label)
        {
            yield return CutbankSave("acid-"+label);
            string archived = _cutbankComparisonSave;
            File.Copy(HydroMetadataPath(SaveFile()), HydroMetadataPath(archived), false);
            _observations.Add(new { phase="acid-field-save",label,zone=Zone.ZoneID,tick=Tick,
                binary=Path.GetFileName(archived),sha256=_checkpointHash,metadata=Path.GetFileName(HydroMetadataPath(archived)),
                metaHash=HashFile(HydroMetadataPath(archived)) });
        }

        IEnumerator RestoreAcidFork(string archived,string hash,string metaHash)
        {
            Require(SaveGameService.FlushPendingSaves() && HashFile(archived)==hash && HashFile(HydroMetadataPath(archived))==metaHash,
                "intact paired field checkpoint before ordinary F6");
            File.Copy(HydroMetadataPath(archived), HydroMetadataPath(SaveFile()), true);
            _cutbankComparisonSave=archived; _checkpointHash=hash;
            yield return CutbankReloadComparison();
            Require(HashFile(SaveFile())==hash && HashFile(HydroMetadataPath(SaveFile()))==metaHash, "restored field binary and metadata match");
        }

        IEnumerator AcidRecoveryJourney()
        {
            yield return LoadArchivedCampaignSave("Docs/DesignLab/evidence/2026-12-03-waterworks/source","Quick",HydroGame,HydroSourceHash,HydroMetaHash);
            int start=Tick,initialHp=Player.GetStatValue("Hitpoints");
            bool ordinary=Manager.WorldSeed==65 && start==7300 && initialHp==42 && TradeSystem.GetDrams(Player)==5
                && Player.GetStatValue("SP")==2 && Zone.ZoneID==CinderholdCompositionPlan.ZoneID;
            Check("acid_earned_departure",ordinary); Require(ordinary,"the two unspent points belong to the original Cinderhold traveler");
            _acidLeg="normal-recovery";
            yield return TravelSurface(BrineCamp);
            var pools=Zone.GetReadOnlyEntities().Where(e=>e.GetPart<LiquidPoolPart>()?.LiquidId=="acid").ToArray();
            var crate=Zone.GetReadOnlyEntities().SingleOrDefault(e=>e.ID=="12566" && e.BlueprintName=="Crate");
            var box=crate?.GetPart<ContainerPart>();
            var armor=box?.Contents.SingleOrDefault(e=>e.ID=="12578" && e.BlueprintName=="LeatherArmor");
            _observations.Add(new { phase="acid-camp-census",zone=Zone.ZoneID,tick=Tick,crate=crate?.ID,armor=armor?.ID,
                pools=pools.Select(e=>new {e.ID,at=Zone.GetEntityPosition(e).ToString(),e.GetPart<LiquidPoolPart>().Volume}).ToArray(),
                chargedSources=Zone.GetReadOnlyEntities().Where(e=>e.GetPart<TileStateSourcePart>()?.Charge>0)
                    .Select(e=>new {e.ID,e.BlueprintName}).ToArray() });
            Check("acid_camp_arrival",Zone.ZoneID==BrineCamp && pools.Length>0 && armor!=null && !box.IsLocked);
            Require(armor!=null && !box.IsLocked && !crate.HasTag("Owned") && !armor.HasTag("Owned"),"original public crate holds the registered armor");
            yield return BankAcidFork("arrival");
            string arrival=_cutbankComparisonSave, arrivalHash=_checkpointHash, arrivalMeta=HashFile(HydroMetadataPath(arrival));
            yield return Capture("acid-camp-arrival");
            yield return PeatApproach(crate,170);
            string access=_peatWalkStop, otherStock=PeatStock(crate,armor);
            if(PeatNear(crate))
            {
                var validation=new TakeFromContainerCommand(crate,armor).Validate(new InventoryContext(Player,Zone));
                if(validation.IsValid) yield return Paid(PeatTakeOnly(crate,armor,"acid-original-armor-row"),"local","acid-withdraw-original-armor");
                else access=validation.ErrorMessage;
            }
            bool taken=Owns(Player,armor);
            bool accounted=PeatStock(crate,armor)==otherStock && (taken?!box.Contents.Contains(armor):box.Contents.Contains(armor));
            Check("acid_armor_accounted",accounted); Require(accounted,"the original armor and all untouched stock are accounted for");
            _observations.Add(new { phase="acid-armor-result",access,taken,crate=crate.ID,armor=armor.ID,tick=Tick,local=_localInputs,map=_mapSteps,hp=Player.GetStatValue("Hitpoints") });
            yield return Capture("acid-armor-outcome");
            yield return TravelSurface(CinderholdCompositionPlan.ZoneID);
            yield return BankAcidFork("home");
            string home=_cutbankComparisonSave,homeHash=_checkpointHash,homeMeta=HashFile(HydroMetadataPath(home)),homeState=HydroHoldings();
            int homeTick=Tick,homeHp=Player.GetStatValue("Hitpoints");
            var old=Player; yield return Reload(old);
            bool persists=HydroHoldings()==homeState && HashFile(SaveFile())==homeHash
                && Player.GetPart<InventoryPart>().Objects.Any(e=>e.ID==armor.ID)==taken;
            Check("acid_return_persisted",persists); Require(persists,"the return retains the real generalist outcome across F6");
            _observations.Add(new { phase="acid-ordinary-return",taken,armor=armor.ID,start,hpBefore=initialHp,hpAfter=homeHp,homeTick,
                local=_localInputs,map=_mapSteps,drams=TradeSystem.GetDrams(Player),points=Player.GetStatValue("SP") });
            _acidLeg="deliberate-exposure";
            yield return RestoreAcidFork(arrival,arrivalHash,arrivalMeta);
            yield return AcidPoolProbe();
            yield return RestoreAcidFork(home,homeHash,homeMeta);
            Check("acid_final_restored",HydroHoldings()==homeState && Tick==homeTick && Zone.ZoneID==CinderholdCompositionPlan.ZoneID);
        }

        IEnumerator AcidPoolProbe()
        {
            var pool=Zone.GetReadOnlyEntities().Where(e=>e.GetPart<LiquidPoolPart>()?.LiquidId=="acid")
                .OrderBy(e=>SpatialQuery.Distance(Zone,Player,e)).ThenBy(e=>e.ID).First();
            yield return PeatApproach(pool,140);
            var from=At; var cell=Zone.GetEntityCell(pool);
            bool entered=false,exited=false;
            if(PeatNear(pool) && from!=cell && Zone.CanPlaceFootprint(Player,cell.X,cell.Y))
            {
                yield return Paid(Tap(Direction(cell.X-from.X,cell.Y-from.Y)),"local","deliberate-step-into-acid");
                entered=At.X==cell.X && At.Y==cell.Y;
                var flasks=Player.GetPart<InventoryPart>().Objects.Where(e=>e.HasPart<LiquidVesselPart>())
                    .Select(e=>new {e.ID,e.GetPart<LiquidVesselPart>().LiquidId,e.GetPart<LiquidVesselPart>().Volume,
                        canRinse=InventorySystem.GetActions(Player,e).Any(a=>AcidRinseActions.IsCommand(a.Command)&&!a.IsDisabled)}).ToArray();
                _observations.Add(new {phase="acid-field-dose",entered,pool=pool.ID,tick=Tick,flasks});
                if(entered && Zone.CanPlaceFootprint(Player,from.X,from.Y))
                {
                    yield return Paid(Tap(Direction(from.X-cell.X,from.Y-cell.Y)),"local","deliberate-step-out-of-acid");
                    exited=At.X==from.X && At.Y==from.Y;
                }
            }
            _observations.Add(new {phase="acid-field-probe-result",entered,exited,pool=pool.ID,approach=_peatWalkStop,
                tick=Tick,hp=Player.GetStatValue("Hitpoints"),remaining=pool.GetPart<LiquidPoolPart>().Volume,
                x=At.X,y=At.Y});
            yield return Capture("acid-probe-outcome");
            Check("acid_exposure_recorded",Zone.ZoneID==BrineCamp && (!entered || exited || !Zone.CanPlaceFootprint(Player,from.X,from.Y)));
        }
    }
}
