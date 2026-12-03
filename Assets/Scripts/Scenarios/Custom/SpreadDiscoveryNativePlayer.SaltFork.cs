using System.Collections;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        bool SaltTrialActive => _saltCarrier || _saltEscort || _saltOath;
        string SaltTrialMode => "ordinary-first-tent-" + (_saltEscortNorth ? "escort-north" : _saltEscort ? "escort" : _saltOath ? "oath" : "cord");
        string[] SaltTrialChecks => _saltEscort ? SaltEscortChecks : _saltOath ? SaltOathChecks : SaltCarrierChecks;
        bool SaltTrialEvidence => _saltEscort ? SaltEscortEvidence : _saltOath ? SaltOathEvidence : SaltCarrierEvidence;
        string SaltTrialIntent => _saltEscort ? SaltEscortIntent : _saltOath ? SaltOathIntent : SaltCarrierIntent;
        string SaltTrialLimits => _saltEscort ? SaltEscortLimits : _saltOath ? SaltOathLimits : SaltCarrierLimits;
        IEnumerator SaltTrialJourney() => _saltEscort ? SaltEscortJourney() : _saltOath ? SaltOathJourney() : SaltCarrierJourney();

        // Both investment runs take their two hashes from the baseline's raw
        // native receipt. Its completed F5/F6 verifies the living guest and quest.
        IEnumerator LoadSaltCarrierFork()
        {
            const string directory = "Docs/DesignLab/evidence/2026-12-03-salt-carrier";
            string path = Path.Combine(UnityEngine.Application.dataPath, "..", directory, "cord-field.json.gz");
            JObject baseline;
            using (var file = File.OpenRead(path))
            using (var gzip = new GZipStream(file, CompressionMode.Decompress))
            using (var reader = new StreamReader(gzip))
                baseline = JObject.Parse(reader.ReadToEnd());
            Require((string)baseline["mode"] == "ordinary-first-tent-cord" &&
                baseline["passedChecks"].Values<string>().Contains("salt_working_fork"),
                "native baseline verified the original populated working quest across F5/F6");
            var fork = baseline["observations"].Single(o => (string)o["phase"] == "salt-checkpoint" && (string)o["label"] == "working");
            const string milestone = "campaign-salt-working";
            Require((string)fork["binary"] == milestone + ".sav.gz" && (string)fork["metadata"] == milestone + ".json",
                "the shared branch takes both files from the same native save");
            string meta = Path.Combine(UnityEngine.Application.dataPath, "..", directory, milestone + ".json");
            Require(HashFile(meta) == (string)fork["metadataHash"], "verified native metadata for the working fork");
            string game = (string)JObject.Parse(File.ReadAllText(meta))["GameID"];
            Require(System.Guid.TryParseExact(game, "N", out _) && game.Length == 32, "canonical campaign identifier");
            yield return LoadArchivedCampaignSave(directory, milestone, game, (string)fork["hash"], (string)fork["metadataHash"]);
        }
    }
}
