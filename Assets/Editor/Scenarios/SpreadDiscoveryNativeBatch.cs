using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Scenarios;
using CavesOfOoo.Scenarios.Custom;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CavesOfOoo.Editor
{
    /// <summary>Finite isolated Spread discovery launcher. Owns its bootstrap seed and
    /// restores the preceding scene setup, input settings, save root and prefs.</summary>
    [InitializeOnLoad]
    public static class SpreadDiscoveryNativeBatch
    {
        private const string Prefix = "SpreadDiscovery.Native.";
        static SpreadDiscoveryNativeBatch()
        {
            if (SessionState.GetBool(Prefix + "active", false)) Subscribe();
            if (SessionState.GetBool(Prefix + "restoreScenes", false)) AwaitSceneRestore();
        }
        public static void Run() => LaunchCore(true);
        [MenuItem("Caves Of Ooo/Scenarios/World/Connected Spread Duelist Audit")]
        public static void LaunchConnectedDuelist() => LaunchCore(false,connectedBuild:"duelist");
        [MenuItem("Caves Of Ooo/Scenarios/World/Living Fieldwork Ordinary Audit")]
        public static void LaunchFieldwork() => LaunchCore(false,connectedBuild:"duelist",fieldwork:true);
        public static void LaunchGantryFilterSix() => LaunchSharedSite("gantry-filter-six");
        public static void LaunchGantryFilterFive() => LaunchSharedSite("gantry-filter-five");
        public static void LaunchGantryFilterDecline() => LaunchSharedSite("gantry-filter-decline");
        public static void LaunchGantryFilterBaseline() => LaunchSharedSite("gantry-filter-baseline");
        public static void LaunchPeatTimberBaseline() => LaunchSharedSite("peat-timber-baseline");
        public static void LaunchPeatTimberBaselineReturn() => LaunchSharedSite("peat-timber-baseline-return");
        public static void LaunchPeatTimberContinue() => LaunchSharedSite("peat-timber-continue");
        public static void LaunchPeatTimberDetour() => LaunchSharedSite("peat-timber-detour");
        public static void LaunchPosyHarvestBaseline() => LaunchSharedSite("posy-harvest-baseline");
        public static void LaunchPosyHarvestPick() => LaunchSharedSite("posy-harvest-pick");
        public static void LaunchPosyHarvestUproot() => LaunchSharedSite("posy-harvest-uproot");
        public static void LaunchPosyDirect() => LaunchSharedSite("posy-direct");
        public static void LaunchPosySingleVisit() => LaunchSharedSite("posy-single");
        public static void LaunchPosyField() => LaunchSharedSite("posy-field");
        public static void LaunchPumpFieldAtCamp() => LaunchSharedSite("pump-field-camp");
        public static void LaunchPumpFieldFromCargo() => LaunchSharedSite("pump-field-continued");
        public static void LaunchPumpField() => LaunchSharedSite("pump-field");
        public static void LaunchPumpTrayComparison() => LaunchSharedSite("pump-tray");
        public static void LaunchPumpLesson() => LaunchSharedSite("pump-lesson");
        public static void LaunchCartWheel() => LaunchSharedSite("cart-wheel");
        public static void LaunchCartControl() => LaunchSharedSite("cart-control");
        public static void LaunchCartSetback() => LaunchSharedSite("cart-setback");
        public static void LaunchCartFallback() => LaunchSharedSite("cart-fallback");
        public static void LaunchAllotmentRain() => LaunchSharedSite("allotment");
        public static void LaunchWestBridge() => LaunchSharedSite("west-bridge");
        public static void LaunchBridgeBay() => LaunchSharedSite("bridge-bay");
        public static void LaunchBridgeFreightSupply() => LaunchSharedSite("bridge-freight-supply");
        public static void LaunchBridgeFreight() => LaunchSharedSite("bridge-freight");
        public static void LaunchFreightLiveCost() => LaunchSharedSite("bridge-freight-live-cost");
        public static void LaunchBridgeFreightFromPacked() => LaunchSharedSite("bridge-freight-packed");

        static void LaunchSharedSite(string site)
        {
            if (!System.IO.File.Exists(System.IO.Path.Combine(Application.dataPath, "..", ".design-lab-verification")))
                throw new InvalidOperationException("Use a marked Design Lab verification project.");
            LaunchCore(false, seed:65, connectedBuild:"duelist", sharedSite:site);
        }
        public static void LaunchSaltCarrierScout() => LaunchSaltTrial("cord");
        public static void LaunchSaltCarrierPrepared() => LaunchSaltTrial("prepared");
        public static void LaunchSaltCarrierEscort() => LaunchSaltTrial("escort");
        public static void LaunchSaltCarrierNorthernEscort() => LaunchSaltTrial("escort-north");
        public static void LaunchSaltCarrierReentry() => LaunchSaltTrial("escort-reentry");
        public static void LaunchSaltCarriage() => LaunchSaltTrial("carriage");
        public static void LaunchSaltCargo() => LaunchSaltTrial("cargo");
        public static void LaunchSaltRendezvous() => LaunchSaltTrial("rendezvous");
        public static void LaunchSaltDelivery() => LaunchSaltTrial("delivery");
        public static void LaunchSaltCarrierOath() => LaunchSaltTrial("oath");
        static void LaunchSaltTrial(string trial)
        {
            if (!System.IO.File.Exists(System.IO.Path.Combine(Application.dataPath,"..",".design-lab-verification")))
                throw new InvalidOperationException("Use a marked Design Lab verification project.");
            LaunchCore(false,seed:65,connectedBuild:"duelist",saltTrial:trial);
        }

        public static void LaunchAcidRecoveryScout()
        {
            if (!System.IO.File.Exists(System.IO.Path.Combine(Application.dataPath,"..",".design-lab-verification")))
                throw new InvalidOperationException("Use a marked Design Lab verification project.");
            LaunchCore(false,seed:65,connectedBuild:"duelist",acidRecovery:true);
        }

        public static void LaunchPeatHaftField()
        {
            if (!System.IO.File.Exists(System.IO.Path.Combine(Application.dataPath,"..",".design-lab-verification")))
                throw new InvalidOperationException("Use a marked Design Lab verification project.");
            LaunchCore(false,seed:65,connectedBuild:"duelist",peatHaft:true);
        }

        public static void LaunchHydroCrossingPurchases()
        {
            if (!System.IO.File.Exists(System.IO.Path.Combine(Application.dataPath,"..",".design-lab-verification")))
                throw new InvalidOperationException("Use a marked Design Lab verification project.");
            LaunchCore(false,seed:65,connectedBuild:"duelist",hydroCrossing:true);
        }

        public static void LaunchCollectorHurlerScout() => LaunchCollectorHurler(null);
        public static void LaunchCollectorDriving() => LaunchCollectorHurler("driving");
        public static void LaunchCollectorFocused() => LaunchCollectorHurler("focused");
        public static void LaunchCollectorCudgel() => LaunchCollectorHurler("cudgel");
        public static void LaunchCollectorBroad() => LaunchCollectorHurler("broad");
        static void LaunchCollectorHurler(string fieldArm)
        {
            string root=System.IO.Path.GetDirectoryName(Application.dataPath);
            if (!System.IO.File.Exists(System.IO.Path.Combine(root,".design-lab-verification")))
                throw new InvalidOperationException("Use a marked Design Lab verification project.");
            LaunchCore(false,seed:29,connectedBuild:"hurler",collectorHurler:true,collectorFieldArm:fieldArm);
        }

        public static void LaunchWetCrossingHurlerEarnedPurchases() => LaunchWetHurlerVerification(true,true);
        public static void LaunchWetCrossingHurlerFirstPoint() => LaunchWetHurlerVerification(true);
        public static void LaunchWetCrossingHurlerBaseline() => LaunchWetHurlerVerification(false);
        static void LaunchWetHurlerVerification(bool firstPoint,bool earned=false)
        {
            string root=System.IO.Path.GetDirectoryName(Application.dataPath);
            if (!System.IO.File.Exists(System.IO.Path.Combine(root,".design-lab-verification")))
                throw new InvalidOperationException("Use a marked Design Lab verification project.");
            LaunchCore(false,seed:29,connectedBuild:"hurler",wetHurler:!firstPoint,wetHurlerFirstPoint:firstPoint,hurlerEarned:earned);
        }

        public static void LaunchDispatchReadingScout() => LaunchDispatchReading("scout");
        public static void LaunchDispatchReadingComparison() => LaunchDispatchReading("compare");
        public static void LaunchDispatchReadingEarnedForks() => LaunchDispatchReading("replay");
        static void LaunchDispatchReading(string mode)
        {
            string root=System.IO.Path.GetDirectoryName(Application.dataPath);
            if (!System.IO.File.Exists(System.IO.Path.Combine(root,".design-lab-verification")))
                throw new InvalidOperationException("Use a marked Design Lab verification project.");
            LaunchCore(false,seed:64,connectedBuild:"duelist",dispatchReading:mode);
        }

        public static void LaunchSillScribeScout() => LaunchSillScribe(true);
        public static void LaunchSillScribeComparison() => LaunchSillScribe(false);

        static void LaunchSillScribe(bool scout)
        {
            string root = System.IO.Path.GetDirectoryName(Application.dataPath);
            if (!System.IO.File.Exists(System.IO.Path.Combine(root, ".design-lab-verification")))
                throw new InvalidOperationException("Use a marked Design Lab verification project.");
            LaunchCore(false, seed:65, connectedBuild:"duelist", sillScribe:scout ? "scout" : "compare");
        }

        static void StageArchivedCheckpoint(string folder, string binaryHash, string metadataHash, string slot = "Quick")
        {
            const string game = "c6079358f8fc4e4d83fd8416612932e3";
            string source = System.IO.Path.Combine(Application.dataPath, "../Docs/DesignLab/evidence", folder);
            if (string.IsNullOrEmpty(SaveGameService.SaveRootOverride))
                throw new InvalidOperationException("An isolated native save root is required.");
            string destination = System.IO.Path.Combine(SaveGameService.SaveRootOverride, game);
            System.IO.Directory.CreateDirectory(destination);
            void Stage(string extension, string expected)
            {
                byte[] bytes = System.IO.File.ReadAllBytes(System.IO.Path.Combine(source, slot + extension));
                using var sha = System.Security.Cryptography.SHA256.Create();
                string actual = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
                if (actual != expected) throw new InvalidOperationException("Archived checkpoint hash differs for " + folder + "/" + slot + extension);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(destination, "Quick" + extension), bytes);
            }
            Stage(".sav.gz", binaryHash);
            Stage(".json", metadataHash);
            PlayerPrefs.SetString(SaveGameService.LastGameIDPrefsKey, game);
            PlayerPrefs.Save();
        }

        public static void LaunchCutbankReturn()
        {
            string root = System.IO.Path.GetDirectoryName(Application.dataPath);
            if (!System.IO.File.Exists(System.IO.Path.Combine(root, ".design-lab-verification")))
                throw new InvalidOperationException("Use a marked Design Lab verification project.");
            LaunchCore(false, seed:2, connectedBuild:"duelist", cutbankReturn:true);
        }
        public static void LaunchPenCompetition()
        {
            string root = System.IO.Path.GetDirectoryName(Application.dataPath);
            if (!System.IO.File.Exists(System.IO.Path.Combine(root, ".design-lab-verification")))
                throw new InvalidOperationException("Use a marked Design Lab verification project.");
            LaunchCore(false, connectedBuild:"duelist", penCompetition:true);
        }
        public static void LaunchVineHarvest()
        {
            string root = System.IO.Path.GetDirectoryName(Application.dataPath);
            if (!System.IO.File.Exists(System.IO.Path.Combine(root, ".design-lab-verification")))
                throw new InvalidOperationException("Use a marked Design Lab verification project.");
            LaunchCore(false, connectedBuild:"duelist", fieldwork:true, vineHarvest:true);
        }
        [MenuItem("Caves Of Ooo/Scenarios/World/Mendleaf Drying Yard Ordinary Audit")]
        public static void LaunchMendleafYard() => LaunchCore(false,connectedBuild:"duelist",mendleafYard:true);
        [MenuItem("Caves Of Ooo/Scenarios/World/Timber Trap Jamming Ordinary Audit")]
        public static void LaunchTrapJamming() => LaunchCore(false,connectedBuild:"duelist",trapJamming:true);
        [MenuItem("Caves Of Ooo/Scenarios/World/Predator Meat Diversion Ordinary Audit")]
        public static void LaunchPredatorDiversion() => LaunchCore(false,connectedBuild:"duelist",predatorDiversion:true);
        [MenuItem("Caves Of Ooo/Scenarios/World/Connected Spread Stormcaller Audit")]
        public static void LaunchConnectedStormcaller() => LaunchCore(false,connectedBuild:"stormcaller");
        [MenuItem("Caves Of Ooo/Scenarios/World/Connected Spread Breaker Targeted Audit")]
        public static void LaunchConnectedBreaker() => LaunchCore(false,seed:1729,connectedBuild:"breaker");
        [MenuItem("Caves Of Ooo/Scenarios/World/Connected Spread Bombardier Targeted Audit")]
        public static void LaunchConnectedBombardier() => LaunchCore(false,seed:29,connectedBuild:"bombardier");
        [MenuItem("Caves Of Ooo/Scenarios/World/Sodden Expedition Ordinary Audit")]
        public static void LaunchSoddenDistrict() => LaunchCore(false,connectedBuild:"duelist",soddenDistrict:true);
        [MenuItem("Caves Of Ooo/Scenarios/World/Finite Emergency Water Ordinary Audit")]
        public static void LaunchTacticalWater() => LaunchCore(false,connectedBuild:"stormcaller",tacticalWater:true);
        [MenuItem("Caves Of Ooo/Scenarios/World/Expedition Report Ordinary Audit")]
        public static void LaunchExpeditionReport() => LaunchCore(false,connectedBuild:"duelist",expeditionReport:true);
        [MenuItem("Caves Of Ooo/Scenarios/AI/Fair Retreat Controlled Native Audit")]
        public static void LaunchFairRetreat() => LaunchCore(false,connectedBuild:"duelist",fairRetreat:true);
        [MenuItem("Caves Of Ooo/Scenarios/World/Claimed Supplies Generated Source Audit")]
        public static void LaunchClaimedSupplies() => LaunchCore(false,seed:1,connectedBuild:"duelist",claimedSupplies:true);
        [MenuItem("Caves Of Ooo/Scenarios/AI/Danger Movement Controlled Native Audit")]
        public static void LaunchDangerMovement() => LaunchCore(false,connectedBuild:"duelist",dangerMovement:true);
        public static void LaunchCards() => LaunchCore(false,false,true);
        public static void LaunchOrdinary() => LaunchCore(false,true);
        [MenuItem("Caves Of Ooo/Scenarios/World/Gleaners District Ordinary Audit")]
        public static void LaunchDistrict() => LaunchCore(false,district:true);
        [MenuItem("Caves Of Ooo/Scenarios/World/Gleaners District Mirrored Audit")]
        public static void LaunchDistrictMirrored() => LaunchCore(false,district:true,seed:1729);
        [MenuItem("Caves Of Ooo/Scenarios/World/Gleaners District Confrontation Audit")]
        public static void LaunchDistrictCombat() => LaunchCore(false,district:true,districtCombat:true);
        [MenuItem("Caves Of Ooo/Scenarios/World/Gleaners District Preparation Audit")]
        public static void LaunchDistrictPrepared() => LaunchCore(false,district:true,districtPrepared:true);
        [MenuItem("Caves Of Ooo/Scenarios/World/Spread Discovery Native Audit")]
        public static void Launch() => LaunchCore(false);
        [MenuItem("Caves Of Ooo/Scenarios/World/Spread Discovery Native Audit", true)]
        private static bool CanLaunch() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Caves Of Ooo/Scenarios/World/Composable Warden Opening Audit")]
        public static void LaunchWardenOpening() => LaunchOpening("warden",64);

        [MenuItem("Caves Of Ooo/Scenarios/World/Composable Warden First Purchase Audit")]
        public static void LaunchWardenFirstPurchase() => LaunchOpening("warden",64,"progression");

        public static void LaunchOpening(string build, int seed,string approach="bypass") => LaunchCore(false,seed:seed,connectedBuild:build,opening:true,openingApproach:approach);

        private static void LaunchCore(bool exitEditor,bool ordinary=false,bool cards=false,bool district=false,int seed=64,bool districtCombat=false,bool districtPrepared=false,string connectedBuild=null,bool fieldwork=false,bool predatorDiversion=false,bool trapJamming=false,bool soddenDistrict=false,bool mendleafYard=false,bool tacticalWater=false,bool expeditionReport=false,bool fairRetreat=false,bool claimedSupplies=false,bool dangerMovement=false,bool opening=false,string openingApproach="bypass",bool vineHarvest=false,bool penCompetition=false,bool cutbankReturn=false,string sillScribe=null,string dispatchReading=null,bool wetHurler=false,bool wetHurlerFirstPoint=false,bool hurlerEarned=false,bool collectorHurler=false,string collectorFieldArm=null,bool hydroCrossing=false,bool peatHaft=false,bool acidRecovery=false,string saltTrial=null,string sharedSite=null)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play before launching the Spread discovery audit.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save scene edits before launching; the Spread discovery audit will not discard them.");
            var snapshot = EditorSceneManager.GetSceneManagerSetup().Select(s => new SceneRow
                { path = s.path, loaded = s.isLoaded, active = s.isActive }).ToArray();
            if (snapshot.Any(s => string.IsNullOrEmpty(s.path)))
                throw new InvalidOperationException("Save untitled scenes before launching the Spread discovery audit.");
            string token = NativeSaveIsolation.Begin(Prefix, "Density-Spread discovery-marker-" + Guid.NewGuid().ToString("N"), exitEditor);
            SessionState.SetString(Prefix + "token", token);
            SessionState.SetString(Prefix + "scenes", JsonUtility.ToJson(new SceneRows { rows = snapshot }));
            SessionState.SetString(Prefix + "oldStartScene", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) ?? "");
            SessionState.SetInt(Prefix + "oldSeed", NativeAuditBootstrapSettings.RequestedSeed);
            SessionState.SetBool(Prefix + "oldBuildChoice", NativeAuditBootstrapSettings.AllowStartingBuildChoice);
            SessionState.SetString(Prefix + "connectedBuild", connectedBuild??"");
            SessionState.SetBool(Prefix + "opening", opening);
            SessionState.SetString(Prefix + "openingApproach", openingApproach);
            SessionState.SetBool(Prefix + "fieldwork", fieldwork);
            SessionState.SetBool(Prefix + "vineHarvest", vineHarvest);
            SessionState.SetBool(Prefix + "wetHurler",wetHurler);
            SessionState.SetBool(Prefix + "wetHurlerFirstPoint",wetHurlerFirstPoint);
            SessionState.SetBool(Prefix + "hurlerEarned",hurlerEarned);
            SessionState.SetBool(Prefix + "collectorHurler",collectorHurler);
            SessionState.SetString(Prefix + "saltTrial",saltTrial ?? "");
            SessionState.SetString(Prefix + "sharedSite", sharedSite ?? "");
            SessionState.SetBool(Prefix + "acidRecovery",acidRecovery);
            SessionState.SetBool(Prefix + "peatHaft",peatHaft);
            SessionState.SetBool(Prefix + "hydroCrossing",hydroCrossing);
            SessionState.SetString(Prefix + "collectorFieldArm",collectorFieldArm ?? "");
            SessionState.SetString(Prefix + "dispatchReading", dispatchReading ?? "");
            SessionState.SetString(Prefix + "sillScribe", sillScribe ?? "");
            SessionState.SetBool(Prefix + "cutbankReturn", cutbankReturn);
            SessionState.SetBool(Prefix + "penCompetition", penCompetition);
            SessionState.SetBool(Prefix + "predatorDiversion", predatorDiversion);
            SessionState.SetBool(Prefix + "trapJamming", trapJamming);
            SessionState.SetBool(Prefix + "soddenDistrict", soddenDistrict);
            SessionState.SetBool(Prefix + "tacticalWater", tacticalWater);
            SessionState.SetBool(Prefix + "expeditionReport", expeditionReport);
            SessionState.SetBool(Prefix + "fairRetreat", fairRetreat);
            SessionState.SetBool(Prefix + "claimedSupplies", claimedSupplies);
            SessionState.SetBool(Prefix + "dangerMovement", dangerMovement);
            SessionState.SetBool(Prefix + "mendleafYard", mendleafYard);
            SessionState.SetInt(Prefix + "seed", seed);
            SessionState.SetBool(Prefix + "ordinary", ordinary);
            SessionState.SetBool(Prefix + "cards", cards);
            SessionState.SetBool(Prefix + "district", district);
            SessionState.SetBool(Prefix + "districtCombat", districtCombat);
            SessionState.SetBool(Prefix + "districtPrepared", districtPrepared);
            SessionState.SetBool(Prefix + "active", true);
            SessionState.SetBool(Prefix + "restoreScenes", false);
            SessionState.SetBool(Prefix + "exitEditor", exitEditor);
            SessionState.SetInt(Prefix + "errors", 0);
            SessionState.SetFloat(Prefix + "deadline", (float)EditorApplication.timeSinceStartup + (string.IsNullOrEmpty(connectedBuild)?660:1260));
            try
            {
                if (sillScribe != null)
                    StageArchivedCheckpoint("2026-12-03-sill-scribe/earned-start",
                        "ec8dea65e7b5a8eb6652ad87e38bc3aa3ce7574a0000b18668f8f8eb14173361",
                        "efb88834170be4a7b82d1cfc6197632d76386f86b26e2232898f1d16af1b34d0");
                else if (sharedSite == "gantry-filter-baseline")
                    StageArchivedCheckpoint("2026-12-04-posy-harvest-choice/native/pick-return",
                        SpreadDiscoveryNativePlayer.GantryPosyBody, SpreadDiscoveryNativePlayer.GantryPosyMeta, "campaign-posy-decision-resolved");
                else if (sharedSite == "gantry-filter-six" || sharedSite == "gantry-filter-five" || sharedSite == "gantry-filter-decline")
                    StageArchivedCheckpoint("2026-12-04-earlier-commitment/native/registrar",
                        SpreadDiscoveryNativePlayer.GantryForkBody, SpreadDiscoveryNativePlayer.GantryForkMeta, "campaign-gantry-before-count");
                else if (sharedSite == "peat-timber-baseline")
                    StageArchivedCheckpoint("2026-12-04-optional-detour/source", SpreadDiscoveryNativePlayer.PeatDetourSource, SpreadDiscoveryNativePlayer.PeatDetourMeta);
                else if (sharedSite == "peat-timber-baseline-return" || sharedSite == "peat-timber-continue" || sharedSite == "peat-timber-detour")
                    StageArchivedCheckpoint("2026-12-04-optional-detour/native/ordinary-timber", SpreadDiscoveryNativePlayer.PeatFrameSource,
                        SpreadDiscoveryNativePlayer.PeatFrameMeta, "campaign-peat-before-frame");
                else if (sharedSite == "posy-harvest-baseline")
                    StageArchivedCheckpoint("2026-12-04-posy-camp/native/single-visit",
                        SpreadDiscoveryNativePlayer.PosyDepartureBody, SpreadDiscoveryNativePlayer.PosyDepartureMeta, "campaign-posy-town-departure");
                else if (sharedSite == "posy-harvest-pick" || sharedSite == "posy-harvest-uproot")
                    StageArchivedCheckpoint("2026-12-04-posy-harvest-choice/native/first-menu-baseline",
                        SpreadDiscoveryNativePlayer.PosyHarvestBody, SpreadDiscoveryNativePlayer.PosyHarvestMeta, "campaign-posy-before-harvest");
                else if (sharedSite == "posy-direct" || sharedSite == "posy-field" || sharedSite == "posy-single")
                    StageArchivedCheckpoint("2026-12-04-posy-camp/town",
                        "2cf94b6d60347bbf6915bc3140899ab11299183a03ecd65134bdb02d9c9f757f",
                        "47022b247a95fdcf9323ab1493ba6d15e89449f8b2fb3976226bb612189e65b9");
                else if (sharedSite == "pump-field-camp")
                    StageArchivedCheckpoint("2026-12-03-pump-lesson/native/field-serpent-return",
                        "a9f717174ba6b4ad9943fa72b69a6735b3cb29e933f8e4cdaae8ac34a6da2bb8",
                        "450e474e9cd29c889335fc480fb7e265143bed0345552eb1dc4da50eb82d25a0", "campaign-pump-field-common");
                else if (sharedSite == "pump-field-continued")
                    StageArchivedCheckpoint("2026-12-03-pump-lesson/native/field-first-camp",
                        "abd909f9d8ac0644ab505e03c68fe6f6a5bf1cb0b2186bdb1b0bca2c581a1bad",
                        "d7d1d06216fc0fd28e7cf6a187cbfda2fb6be0c6b67c451a33201a1475c451c4", "campaign-pump-oil-carried");
                else if (sharedSite == "pump-field")
                    StageArchivedCheckpoint("2026-12-03-pump-lesson/field-source",
                        "bfb7996b76bdb1e062af6fd66d596a8277e8359686e29b43621d03b906c790b6",
                        "5c9a3d7a6661f7905c28bdc22399c7d96ab5b1f2013c7c5a0ca6abdf801e944e");
                else if (sharedSite == "pump-tray")
                    StageArchivedCheckpoint("2026-12-03-pump-lesson/native/peat-first-refuel",
                        "b6a6d8a2e04586fdca4acfc858db9f94309ab1fd45839f58a05ccdb9126436ac",
                        "a2fc247570e5e2888d7151ec3f07e5611cf4ba32d14646f726666312f341c675", "campaign-pump-transfer");
                else if (sharedSite == "pump-lesson")
                    StageArchivedCheckpoint("2026-12-03-pump-lesson/source",
                        "b0ed24d08c390b4c79dbc5c6fc26e1d3761431eefca28db887659978de91d5f9",
                        "553a9e6aacb3ac1baa29a7d486f25c21b6bd4c2d9d35bd19da7f54fd860dab98");
                else if (sharedSite == "cart-wheel")
                    StageArchivedCheckpoint("2026-12-03-cart-setback/bought",
                        "d996c77d33daba52f75829a2afbe913d068967c58b883a79a87a9967219e7298",
                        "52b4c52fa1573ca7856c084408af5df2de5c52c16917bc98059aee04dac0f5d7");
                else if (sharedSite == "cart-setback")
                    StageArchivedCheckpoint("2026-12-03-cart-setback/cold",
                        "c1a1ea0bbdbbcb47f8de5d35b7161e2aa4cc1b15fd9251112767e579e3290413",
                        "2b30355ecdb19f5ea329f17f3df9bcb7d2fec506a5f42524f6472b0b2c774c05");
                else if (sharedSite == "cart-fallback" || sharedSite == "cart-control")
                    StageArchivedCheckpoint("2026-12-03-cart-setback/doused",
                        "fbbde976b8d66adcffe21b591b464479a7fc936a485bb5702630f7a036c411a9",
                        "58d6b0b6c20ebecb28509d5da085c75b181095a6c6860640e5c82269b72b2220");
                Subscribe();
                EditorSceneManager.OpenScene("Assets/Scenes/Main/SampleScene.unity");
                EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Main/SampleScene.unity");
                EditorApplication.isPlaying = true;
            }
            catch (Exception error) { Debug.LogError("[SpreadDiscoveryNative] Launch failed: " + error); Finish(4); }
        }
        private static void Subscribe()
        {
            NativeSaveIsolation.Restore(Prefix, SessionState.GetString(Prefix + "token", ""), Finish);
            NativeAuditBootstrapSettings.RequestedSeed = SessionState.GetInt(Prefix + "seed", 0);
            NativeAuditBootstrapSettings.AllowStartingBuildChoice = !string.IsNullOrEmpty(SessionState.GetString(Prefix + "connectedBuild", ""));
            GameBootstrap.OnAfterBootstrap -= Apply; GameBootstrap.OnAfterBootstrap += Apply;
            EditorApplication.update -= Poll; EditorApplication.update += Poll;
            Application.logMessageReceived -= OnLog; Application.logMessageReceived += OnLog;
        }
        private static void Apply(Zone zone, EntityFactory factory, Entity player, TurnManager turns)
        {
            GameBootstrap.OnAfterBootstrap -= Apply;
            var driver = new GameObject("Spread Discovery Native Audit").AddComponent<SpreadDiscoveryNativePlayer>();
            string sill = SessionState.GetString(Prefix + "sillScribe", "");
            string yard=SessionState.GetString(Prefix + "dispatchReading", "");
            string sharedSite = SessionState.GetString(Prefix + "sharedSite", "");
            if (sharedSite.StartsWith("gantry-filter-", StringComparison.Ordinal))
                driver.InitializeGantryFilter(new ScenarioContext(zone, factory, player, turns), sharedSite);
            else if (sharedSite == "peat-timber-baseline" || sharedSite == "peat-timber-baseline-return" || sharedSite == "peat-timber-continue" || sharedSite == "peat-timber-detour")
                driver.InitializePeatTimber(new ScenarioContext(zone, factory, player, turns), sharedSite);
            else if (sharedSite == "posy-harvest-baseline" || sharedSite == "posy-harvest-pick" || sharedSite == "posy-harvest-uproot")
                driver.InitializePosyHarvest(new ScenarioContext(zone, factory, player, turns), sharedSite);
            else if (sharedSite == "posy-direct" || sharedSite == "posy-field" || sharedSite == "posy-single")
                driver.InitializePosyCamp(new ScenarioContext(zone, factory, player, turns), sharedSite == "posy-direct", sharedSite == "posy-single");
            else if (sharedSite == "pump-field" || sharedSite == "pump-field-continued" || sharedSite == "pump-field-camp") driver.InitializePumpField(new ScenarioContext(zone, factory, player, turns), sharedSite == "pump-field-continued", sharedSite == "pump-field-camp");
            else if (sharedSite == "pump-lesson" || sharedSite == "pump-tray")
                driver.InitializePumpLesson(new ScenarioContext(zone, factory, player, turns), sharedSite == "pump-tray");
            else if (sharedSite == "cart-wheel") driver.InitializeCartWheel(new ScenarioContext(zone, factory, player, turns));
            else if (sharedSite == "cart-control") driver.InitializeCartControl(new ScenarioContext(zone, factory, player, turns));
            else if (sharedSite == "cart-setback" || sharedSite == "cart-fallback")
                driver.InitializeCartSetback(new ScenarioContext(zone, factory, player, turns), sharedSite == "cart-fallback");
            else if (sharedSite == "bridge-freight-live-cost") driver.InitializeFreightLiveCost(new ScenarioContext(zone, factory, player, turns));
            else if (sharedSite == "bridge-freight-packed")
                driver.InitializeBridgeFreightFromPacked(new ScenarioContext(zone, factory, player, turns),
                    "Docs/DesignLab/evidence/2026-12-03-west-bridge/freight",
                    "ac3d0b55f0017fde1dfddef1276cd3bc7a7dc861b1bbefebc0dde8e9756a4d17",
                    "b59ae72d70177c3c1096f94cc1a5ec37ff58d5fd0a72aecba0f8305865dad56c");
            else if (sharedSite == "bridge-freight") driver.InitializeBridgeFreight(new ScenarioContext(zone, factory, player, turns));
            else if (sharedSite == "bridge-freight-supply") driver.InitializeBridgeFreight(new ScenarioContext(zone, factory, player, turns), supplyOnly: true);
            else if (sharedSite == "bridge-bay") driver.InitializeBridgeBay(new ScenarioContext(zone, factory, player, turns));
            else if (sharedSite == "west-bridge") driver.InitializeWestBridge(new ScenarioContext(zone, factory, player, turns));
            else if (sharedSite == "allotment") driver.InitializeAllotmentRain(new ScenarioContext(zone, factory, player, turns));
            else if (Enum.TryParse(SessionState.GetString(Prefix + "saltTrial", ""), true, out SpreadDiscoveryNativePlayer.WellmeetTrial trial) && trial != SpreadDiscoveryNativePlayer.WellmeetTrial.None)
                driver.InitializeWellmeetTrial(new ScenarioContext(zone, factory, player, turns), trial);
            else if(SessionState.GetString(Prefix + "saltTrial","")=="oath") driver.InitializeSaltOath(new ScenarioContext(zone,factory,player,turns));
            else if(SessionState.GetString(Prefix + "saltTrial","")=="escort-reentry") driver.InitializeSaltEscort(new ScenarioContext(zone,factory,player,turns),true,true);
            else if(SessionState.GetString(Prefix + "saltTrial","")=="escort-north") driver.InitializeSaltEscort(new ScenarioContext(zone,factory,player,turns),true);
            else if(SessionState.GetString(Prefix + "saltTrial","")=="escort") driver.InitializeSaltEscort(new ScenarioContext(zone,factory,player,turns));
            else if(SessionState.GetString(Prefix + "saltTrial","")=="prepared") driver.InitializeSaltCarrier(new ScenarioContext(zone,factory,player,turns),true);
            else if(SessionState.GetString(Prefix + "saltTrial","")=="cord") driver.InitializeSaltCarrier(new ScenarioContext(zone,factory,player,turns));
            else if(SessionState.GetBool(Prefix + "acidRecovery",false)) driver.InitializeAcidRecovery(new ScenarioContext(zone,factory,player,turns));
            else if(SessionState.GetBool(Prefix + "peatHaft",false)) driver.InitializePeatHaft(new ScenarioContext(zone,factory,player,turns));
            else if(SessionState.GetBool(Prefix + "hydroCrossing",false)) driver.InitializeHydroCrossing(new ScenarioContext(zone,factory,player,turns));
            else if(SessionState.GetBool(Prefix + "collectorHurler",false)) driver.InitializeCollectorHurler(new ScenarioContext(zone,factory,player,turns),SessionState.GetString(Prefix + "collectorFieldArm",""));
            else if(SessionState.GetBool(Prefix + "wetHurlerFirstPoint",false)) driver.InitializeWetHurlerFirstPoint(new ScenarioContext(zone,factory,player,turns),SessionState.GetBool(Prefix+"hurlerEarned",false));
            else if(SessionState.GetBool(Prefix + "wetHurler",false)) driver.InitializeWetHurler(new ScenarioContext(zone,factory,player,turns));
            else if(yard.Length!=0) driver.InitializeDispatchReading(new ScenarioContext(zone, factory, player, turns),yard);
            else if (sill.Length != 0)
                driver.InitializeSillScribe(new ScenarioContext(zone, factory, player, turns), sill == "scout");
            else if (SessionState.GetBool(Prefix + "cutbankReturn", false))
                driver.InitializeCutbankReturn(new ScenarioContext(zone, factory, player, turns));
            else if (SessionState.GetBool(Prefix + "penCompetition", false))
                driver.InitializePenCompetition(new ScenarioContext(zone, factory, player, turns));
            else if (SessionState.GetBool(Prefix + "vineHarvest", false))
                driver.InitializeVineHarvest(new ScenarioContext(zone, factory, player, turns));
            else if (SessionState.GetBool(Prefix + "opening", false))
                driver.InitializeOpening(new ScenarioContext(zone, factory, player, turns),SessionState.GetString(Prefix + "connectedBuild", "duelist"),SessionState.GetInt(Prefix + "seed",0),SessionState.GetString(Prefix + "openingApproach","bypass"));
            else if (SessionState.GetBool(Prefix + "dangerMovement", false))
                driver.InitializeDangerMovement(new ScenarioContext(zone, factory, player, turns));
            else if (SessionState.GetBool(Prefix + "claimedSupplies", false))
                driver.InitializeClaimedSupplies(new ScenarioContext(zone, factory, player, turns));
            else if (SessionState.GetBool(Prefix + "fairRetreat", false))
                driver.InitializeFairRetreat(new ScenarioContext(zone, factory, player, turns));
            else if (SessionState.GetBool(Prefix + "expeditionReport", false))
                driver.InitializeExpeditionReport(new ScenarioContext(zone, factory, player, turns));
            else if (SessionState.GetBool(Prefix + "tacticalWater", false))
                driver.InitializeTacticalWater(new ScenarioContext(zone, factory, player, turns));
            else if (SessionState.GetBool(Prefix + "mendleafYard", false))
                driver.InitializeMendleafYard(new ScenarioContext(zone, factory, player, turns));
            else if (SessionState.GetBool(Prefix + "soddenDistrict", false))
                driver.InitializeSoddenDistrict(new ScenarioContext(zone, factory, player, turns));
            else if (SessionState.GetBool(Prefix + "trapJamming", false))
                driver.InitializeTrapJamming(new ScenarioContext(zone, factory, player, turns));
            else if (SessionState.GetBool(Prefix + "predatorDiversion", false))
                driver.InitializePredatorDiversion(new ScenarioContext(zone, factory, player, turns));
            else driver.Initialize(new ScenarioContext(zone, factory, player, turns),SessionState.GetBool(Prefix+"ordinary",false),SessionState.GetBool(Prefix+"cards",false),SessionState.GetBool(Prefix+"district",false),SessionState.GetBool(Prefix+"districtCombat",false),SessionState.GetBool(Prefix+"districtPrepared",false),SessionState.GetString(Prefix+"connectedBuild",""),SessionState.GetBool(Prefix+"fieldwork",false));
        }
        private static void Poll()
        {
            if (!SessionState.GetBool(Prefix + "active", false)) return;
            var driver = UnityEngine.Object.FindFirstObjectByType<SpreadDiscoveryNativePlayer>();
            if (driver != null && driver.Finished)
            {
                driver.SetUnexpectedErrors(SessionState.GetInt(Prefix + "errors", 0));
                Finish(driver.NativeResultPassed ? 0 : 1); return;
            }
            if (EditorApplication.timeSinceStartup > SessionState.GetFloat(Prefix + "deadline", 0))
            {
                if (driver != null) driver.Abort("Editor watchdog exceeded the finite native audit deadline.");
                else { Debug.LogError("[SpreadDiscoveryNative] Bootstrap did not create the native driver."); Finish(2); }
            }
        }
        private static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                SessionState.SetInt(Prefix + "errors", SessionState.GetInt(Prefix + "errors", 0) + 1);
        }
        private static void Finish(int code)
        {
            SessionState.SetBool(Prefix + "active", false);
            GameBootstrap.OnAfterBootstrap -= Apply; EditorApplication.update -= Poll; Application.logMessageReceived -= OnLog;
            NativeAuditBootstrapSettings.RequestedSeed = SessionState.GetInt(Prefix + "oldSeed", 0);
            NativeAuditBootstrapSettings.AllowStartingBuildChoice = SessionState.GetBool(Prefix + "oldBuildChoice", false);
            SaveGameService.RegisterRuntime(null, null);
            string oldStart=SessionState.GetString(Prefix+"oldStartScene","");
            EditorSceneManager.playModeStartScene=string.IsNullOrEmpty(oldStart)?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(oldStart);
            Debug.Log("[SpreadDiscoveryNative] Native capture exit=" + code);
            if (!SessionState.GetBool(Prefix + "exitEditor", false))
            { SessionState.SetBool(Prefix + "restoreScenes", true); AwaitSceneRestore(); }
            NativeSaveIsolation.Finish(Prefix, SessionState.GetString(Prefix + "token", ""), code);
        }
        private static void AwaitSceneRestore()
        {
            // A one-shot delay can fire during Play teardown and be consumed
            // before the editor is ready. Keep one retry until restoration ends.
            EditorApplication.update -= RestoreScenes;
            EditorApplication.update += RestoreScenes;
            EditorApplication.playModeStateChanged -= OnStopped;
            EditorApplication.playModeStateChanged += OnStopped;
            if (!EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.delayCall += RestoreScenes;
        }
        private static void OnStopped(PlayModeStateChange state)
        { if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += RestoreScenes; }
        private static void RestoreScenes()
        {
            if (!SessionState.GetBool(Prefix + "restoreScenes", false))
            { EditorApplication.update -= RestoreScenes; return; }
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorApplication.update -= RestoreScenes;
            SessionState.SetBool(Prefix + "restoreScenes", false);
            EditorApplication.playModeStateChanged -= OnStopped;
            var rows = JsonUtility.FromJson<SceneRows>(SessionState.GetString(Prefix + "scenes", ""))?.rows;
            if (rows != null && rows.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(rows.Select(s => new SceneSetup
                    { path = s.path, isLoaded = s.loaded, isActive = s.active }).ToArray());
        }
        [Serializable] private sealed class SceneRows { public SceneRow[] rows; }
        [Serializable] private sealed class SceneRow { public string path; public bool loaded, active; }
    }
}
