using System;
using System.Collections;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        bool _hydroCrossing;
        const string HydroRoot = "HydromancySkill", HydroWater = "Hydromancy_ConjureWater", HydroDry = "Hydromancy_DryingBreeze";
        const string HydroGame = "c6079358f8fc4e4d83fd8416612932e3";
        const string HydroSourceHash = "e811dc32ec8c2309a5c769d3d5e0febde97778cab75dc92d5de0b3147e0ceec3";
        const string HydroMetaHash = "ce21f7c193ce0fb2085031ab12df85f944553314ce76fe5fdd32254cfdafc2ae";
        const string HydroCrossingIntent = "Continue the seed-65 Cinderhold Duelist with two banked points. Learn Hydromancy in the Field Manual and compare Conjure Water and Drying Breeze from the same remaining-point save.";
        const string HydroCrossingLimits = "The archived traveler supplies the earned points. This run measures native purchases, item custody, hotbar assignments and in-session save loading. A crossing and spell effects require separate play.";
        static readonly string[] HydroCrossingChecks = { "ordinary_start", "hydro_original_source", "hydro_common_discipline", "hydro_common_reloaded",
            "hydro_water_bought", "hydro_water_reloaded", "hydro_common_return", "hydro_dry_bought", "hydro_dry_reloaded" };
        bool HydroCrossingEvidence => new[] { "hydro-source", "hydro-review-"+HydroRoot, "hydro-common-point",
            "hydro-review-"+HydroWater, "hydro-water-restored", "hydro-review-"+HydroDry, "hydro-dry-restored" }.All(HasYardCapture);

        public void InitializeHydroCrossing(ScenarioContext context)
        {
            _hydroCrossing = true;
            _openingExpectedSeed = 65;
            Initialize(context, connectedBuild:"duelist");
        }

        string HydroHoldings() => string.Join("|", Player.ID, Zone.ZoneID, At.X, At.Y, Tick, WorldClock.CurrentTick, Energy,
            Player.GetStatValue("Level"), Player.GetStatValue("Experience"), Player.GetStatValue("Hitpoints"),
            Player.GetStat("Hitpoints").Max, TradeSystem.GetDrams(Player), Gear(Player));

        static string HydroMetadataPath(string binary) => Path.ChangeExtension(Path.ChangeExtension(binary, null), ".json");

        IEnumerator HydroBank(string label)
        {
            yield return CutbankSave();
            string binary = CopyEarnedCheckpoint("hydro-"+label);
            string metadata = HydroMetadataPath(binary);
            File.Copy(HydroMetadataPath(SaveFile()), metadata, false);
            Require(HashFile(binary)==_checkpointHash && SaveGameService.GetSaveInfo("Quick").GameID==HydroGame,
                "the archived decision has the active original campaign and its exact F5 bytes");
            _cutbankComparisonSave = binary;
            _observations.Add(new { phase="hydro-saved", label, binary=Path.GetFileName(binary), metadata=Path.GetFileName(metadata),
                binaryHash=_checkpointHash, metadataHash=HashFile(metadata), game=HydroGame, sp=Player.GetStatValue("SP"),
                player=Player.ID, tick=Tick, energy=Energy, holdings=HydroHoldings(), skills=OpeningSkillState() });
            WriteReport();
        }

        IEnumerator HydroCrossingJourney()
        {
            yield return LoadArchivedCampaignSave("Docs/DesignLab/evidence/2026-12-03-waterworks/source", "Quick", HydroGame, HydroSourceHash, HydroMetaHash);
            var skills = Player.GetPart<SkillsPart>();
            var rootOffer = SkillPurchaseEligibility.Evaluate(Player, HydroRoot);
            var waterOffer = SkillPurchaseEligibility.Evaluate(Player, HydroWater);
            var dryOffer = SkillPurchaseEligibility.Evaluate(Player, HydroDry);
            bool isSource = Manager.WorldSeed==65 && Zone.ZoneID==CinderholdCompositionPlan.ZoneID && Tick==7300
                && Player.GetProperty(StartingBuildService.PropertyName)=="duelist" && Player.GetStatValue("Level")==3
                && Player.GetStatValue("SP")==2 && Player.GetStatValue("Hitpoints")==42 && TradeSystem.GetDrams(Player)==5
                && !skills.HasSkill(HydroRoot) && !skills.HasSkill(HydroWater) && !skills.HasSkill(HydroDry)
                && rootOffer.Succeeded && rootOffer.Cost==1 && HashFile(SaveFile())==HydroSourceHash;
            _observations.Add(new { phase="hydro-source", game=SaveGameService.GetSaveInfo("Quick").GameID,
                isSource, holdings=HydroHoldings(), skills=OpeningSkillState(), rootOffer, waterOffer, dryOffer,
                sourceSave=HydroSourceHash, sourceMetadata=HydroMetaHash });
            Check("hydro_original_source", isSource);
            Require(isSource, "authenticated Cinderhold Duelist has the two unspent points and one-point Hydromancy training offer");
            yield return Capture("hydro-source");
            string holdings = HydroHoldings();
            var initialSlots = Player.GetPart<ActivatedAbilitiesPart>().SlotAssignments.ToArray();
            yield return OpeningInspectSkill(HydroRoot, false, true);
            waterOffer = SkillPurchaseEligibility.Evaluate(Player, HydroWater);
            dryOffer = SkillPurchaseEligibility.Evaluate(Player, HydroDry);
            bool forkReady = skills.GetLearnedRank(HydroRoot)==1 && Player.GetStatValue("SP")==1
                && waterOffer.Succeeded && waterOffer.Cost==1 && dryOffer.Succeeded && dryOffer.Cost==1
                && !skills.HasSkill(HydroWater) && !skills.HasSkill(HydroDry) && HydroHoldings()==holdings
                && Player.GetPart<ActivatedAbilitiesPart>().SlotAssignments.SequenceEqual(initialSlots);
            Check("hydro_common_discipline", forkReady);
            Require(forkReady, "one-point common discipline offers both water powers from the same equipment and clock");
            yield return HydroBank("common");
            string commonFile = _cutbankComparisonSave, commonHash = _checkpointHash, commonSkills = OpeningSkillState(), commonStats = Stats(Player);
            string commonMetaHash = HashFile(HydroMetadataPath(commonFile));
            bool OriginalFork() => HydroHoldings()==holdings && Stats(Player)==commonStats && OpeningSkillState()==commonSkills
                && HashFile(SaveFile())==commonHash && HashFile(HydroMetadataPath(SaveFile()))==commonMetaHash;
            var prior = Player;
            yield return Reload(prior);
            Check("hydro_common_reloaded", !ReferenceEquals(prior,Player) && OriginalFork());
            Require(OriginalFork(), "literal one-point decision restored before the first purchase");
            yield return Capture("hydro-common-point");
            yield return HydroChild(HydroWater, HydroDry, "water", holdings, commonHash);
            _cutbankComparisonSave = commonFile;
            _checkpointHash = commonHash;
            Require(SaveGameService.FlushPendingSaves() && HashFile(HydroMetadataPath(commonFile))==commonMetaHash,
                "the retained common decision metadata is intact before fork restoration");
            File.Copy(HydroMetadataPath(commonFile), HydroMetadataPath(SaveFile()), true);
            prior = Player;
            yield return CutbankReloadComparison();
            Check("hydro_common_return", !ReferenceEquals(prior,Player) && OriginalFork());
            Require(OriginalFork(), "identical common save, actor, hotbar, item custody and clock before the second purchase");
            yield return HydroChild(HydroDry, HydroWater, "dry", holdings, commonHash);
        }

        IEnumerator HydroChild(string wanted, string alternative, string label, string holdings, string commonHash)
        {
            var before = Player.GetPart<ActivatedAbilitiesPart>().SlotAssignments.ToArray();
            yield return OpeningInspectSkill(wanted, false, true);
            var skills = Player.GetPart<SkillsPart>();
            var abilities = Player.GetPart<ActivatedAbilitiesPart>();
            var power = skills.GetSkill(wanted);
            var active = abilities.AbilityList.SingleOrDefault(a=>a.ID==power?.ActivatedAbilityID);
            var expected = before.ToArray();
            int empty = Array.IndexOf(expected,Guid.Empty);
            if(empty>=0 && active!=null)expected[empty]=active.ID;
            bool learned = skills.GetLearnedRank(wanted)==1 && !skills.HasSkill(alternative) && skills.GetLearnedRank(HydroRoot)==1
                && active!=null && active.Command==(wanted==HydroWater?"CommandConjureWater":"CommandDryingBreeze")
                && active.CooldownRemaining==0 && Player.GetStatValue("SP")==0 && HydroHoldings()==holdings
                && abilities.SlotAssignments.SequenceEqual(expected);
            _observations.Add(new { phase="hydro-child-purchase", label, wanted, alternative, learned, commonHash,
                slotsBefore=before, slotsAfter=abilities.SlotAssignments.ToArray(), equippedAndCarried=Gear(Player),
                player=Player.ID, command=active?.Command, abilityId=active?.ID, tick=Tick, energy=Energy, points=Player.GetStatValue("SP") });
            Check("hydro_"+label+"_bought", learned);
            Require(learned, "the chosen one-point power has its ordinary activated ability and hotbar assignment");
            string decision = OpeningSkillState(), stats = Stats(Player);
            var previous = Player;
            yield return HydroBank(label);
            string pairMetaHash = HashFile(HydroMetadataPath(_cutbankComparisonSave));
            yield return Reload(previous);
            Check("hydro_"+label+"_reloaded", !ReferenceEquals(previous,Player) && HydroHoldings()==holdings && Stats(Player)==stats
                && OpeningSkillState()==decision && Player.GetPart<ActivatedAbilitiesPart>().SlotAssignments.SequenceEqual(expected)
                && HashFile(SaveFile())==_checkpointHash && HashFile(HydroMetadataPath(SaveFile()))==pairMetaHash);
            yield return Capture("hydro-"+label+"-restored");
        }
    }
}
