using System.Collections;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        public enum WellmeetTrial { None, Delivery, Rendezvous, Cargo, Carriage }
        WellmeetTrial _wellmeetTrial;
        bool _saltRendezvous => _wellmeetTrial == WellmeetTrial.Rendezvous;

        public void InitializeWellmeetTrial(ScenarioContext context, WellmeetTrial trial)
        {
            _wellmeetTrial = trial;
            _saltEscortNorth = _saltEscortReentry = trial != WellmeetTrial.Delivery;
            _openingExpectedSeed = 65;
            Initialize(context, connectedBuild: "duelist");
        }

        bool SaltTrialActive => _saltCarrier || _saltEscort || _saltOath || _wellmeetTrial != WellmeetTrial.None;

        string SaltTrialMode => "ordinary-first-tent-" + (_wellmeetTrial switch {
            WellmeetTrial.Delivery => "delivery",
            WellmeetTrial.Rendezvous => "rendezvous",
            WellmeetTrial.Carriage => "carriage",
            WellmeetTrial.Cargo => "cargo",
            _ => _saltEscortReentry ? "escort-reentry" : _saltEscortNorth ? "escort-north" : _saltEscort ? "escort" : _saltOath ? "oath" : "cord"
        });

        string[] SaltTrialChecks => _wellmeetTrial switch {
            WellmeetTrial.Delivery => SaltDeliveryChecks,
            WellmeetTrial.Rendezvous => SaltRendezvousChecks,
            WellmeetTrial.Carriage => CarriageChecks,
            WellmeetTrial.Cargo => SaltCargoChecks,
            _ => _saltEscortReentry ? SaltResumeChecks : _saltEscort ? SaltEscortChecks : _saltOath ? SaltOathChecks : SaltCarrierChecks
        };

        bool SaltTrialEvidence => _wellmeetTrial switch {
            WellmeetTrial.Delivery => SaltDeliveryEvidence,
            WellmeetTrial.Rendezvous => SaltRendezvousEvidence,
            WellmeetTrial.Carriage => CarriageEvidence,
            WellmeetTrial.Cargo => SaltCargoEvidence,
            _ => _saltEscortReentry ? SaltResumeEvidence : _saltEscort ? SaltEscortEvidence : _saltOath ? SaltOathEvidence : SaltCarrierEvidence
        };

        string SaltTrialIntent => _wellmeetTrial switch {
            WellmeetTrial.Delivery => "Take the filter-sand job at Wellmeet and return with the original parcel. Check payment, stock and the state after revisiting and reloading.",
            WellmeetTrial.Rendezvous => "Meet the original recruit at the last border, reach Wellmeet together and speak to her after ordinary dismissal.",
            WellmeetTrial.Carriage => "Ask the clan and the carrier separately, deliver her actual consignment, and report her replacement service.",
            WellmeetTrial.Cargo => "Bring the original parcel to Parrit in the recruited carrier’s pack. Check who can deliver, who gets paid and what survives a reload.",
            _ => _saltEscortReentry ? "Load the northern escort at the saved corner. Test ordinary movement and a companion order, then continue toward Wellmeet." : _saltEscort ? SaltEscortIntent : _saltOath ? SaltOathIntent : SaltCarrierIntent
        };

        string SaltTrialLimits => _wellmeetTrial switch {
            WellmeetTrial.Delivery => "One guided solo trip from the saved First Tent decision. Destination and source coordinates are known.",
            WellmeetTrial.Rendezvous => "Begins at the saved third border. The route uses known atlas coordinates and local edge geometry.",
            WellmeetTrial.Carriage => "An old save already contains a recruit who reached Wellmeet. This guided field comparison tests paid work, release and return.",
            WellmeetTrial.Cargo => "Begins with the original carrier recruited and present in Wellmeet. The route uses known local border geometry and parcel coordinates.",
            _ => _saltEscort ? SaltEscortLimits : _saltOath ? SaltOathLimits : SaltCarrierLimits
        };

        IEnumerator SaltTrialJourney() => _wellmeetTrial switch {
            WellmeetTrial.Delivery => SaltDeliveryJourney(),
            WellmeetTrial.Rendezvous => SaltRendezvousJourney(),
            WellmeetTrial.Carriage => CarriageJourney(),
            WellmeetTrial.Cargo => SaltCargoJourney(),
            _ => _saltEscort ? SaltEscortJourney() : _saltOath ? SaltOathJourney() : SaltCarrierJourney()
        };

        // Both investment runs take their two hashes from the baseline's raw
        // native receipt. Its completed F5/F6 verifies the living guest and quest.
        IEnumerator LoadSaltCarrierFork() => LoadSaltFieldCheckpoint("cord", "salt_working_fork", "working");
        IEnumerator LoadNorthernEscortCheckpoint() => LoadSaltFieldCheckpoint("escort-north", "salt_escort_outcome_saved", "escort-north-outcome");

        IEnumerator LoadSaltFieldCheckpoint(string route, string requiredCheck, string checkpoint)
        {
            const string directory = "Docs/DesignLab/evidence/2026-12-03-salt-carrier";
            string path = Path.Combine(UnityEngine.Application.dataPath, "..", directory, route + "-field.json.gz");
            JObject baseline;
            using (var file = File.OpenRead(path))
            using (var gzip = new GZipStream(file, CompressionMode.Decompress))
            using (var reader = new StreamReader(gzip))
                baseline = JObject.Parse(reader.ReadToEnd());
            Require((string)baseline["mode"] == "ordinary-first-tent-" + route &&
                baseline["passedChecks"].Values<string>().Contains(requiredCheck),
                "native journey verified its saved carrier and quest across F5/F6");
            var fork = baseline["observations"].Single(o => (string)o["phase"] == "salt-checkpoint" && (string)o["label"] == checkpoint);
            string milestone = "campaign-salt-" + checkpoint;
            Require((string)fork["binary"] == milestone + ".sav.gz" && (string)fork["metadata"] == milestone + ".json",
                "the shared branch takes both files from the same native save");
            string meta = Path.Combine(UnityEngine.Application.dataPath, "..", directory, milestone + ".json");
            Require(HashFile(meta) == (string)fork["metadataHash"], "verified native metadata for this saved checkpoint");
            string game = (string)JObject.Parse(File.ReadAllText(meta))["GameID"];
            Require(System.Guid.TryParseExact(game, "N", out _) && game.Length == 32, "canonical campaign identifier");
            yield return LoadArchivedCampaignSave(directory, milestone, game, (string)fork["hash"], (string)fork["metadataHash"]);
        }
    }
}
