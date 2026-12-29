const string owner = "Codex.OlderdeepLampReadout20261128.";
const string checkpoint = "/Users/steven/coo-verification/runs/OlderdeepLampReadout20261128/archives/OlderdeepAdjacentLamp/9ba2c3d179134acc9f898addede41f94";
string marker = "9ba2c3d179134acc9f898addede41f94";
if (!Guid.TryParseExact(marker, "N", out _)
    || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
    || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty
    || CavesOfOoo.Core.SaveGameService.SaveRootOverride != null
    || CavesOfOoo.Scenarios.ScenarioRunner.PendingScenario != null)
    throw new InvalidOperationException("Editor unavailable for an isolated Olderdeep lamp fork");

string token = CavesOfOoo.Editor.NativeSaveIsolation.Begin(owner, marker, false);
SessionState.SetString(owner + "token", token);
try
{
    string root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
    SessionState.SetString(owner + "root", root);
    SessionState.SetInt(owner + "previousSeed", CavesOfOoo.Core.NativeAuditBootstrapSettings.RequestedSeed);
    SessionState.SetBool(owner + "previousBuildChoice", CavesOfOoo.Core.NativeAuditBootstrapSettings.AllowStartingBuildChoice);
    SessionState.SetString(owner + "lastScenario", CavesOfOoo.Scenarios.ScenarioRunner.LastLaunched?.AssemblyQualifiedName ?? "");
    SessionState.SetBool(owner + "lastWild", CavesOfOoo.Scenarios.ScenarioRunner.LastWildStart);
    SessionState.SetInt(owner + "lastBiome", (int)CavesOfOoo.Scenarios.ScenarioRunner.LastWildBiome);
    SessionState.SetInt(owner + "lastDepth", CavesOfOoo.Scenarios.ScenarioRunner.LastWildDepth);
    SessionState.SetString(owner + "lastStart", CavesOfOoo.Scenarios.ScenarioRunner.LastStartZoneID);
    CavesOfOoo.Editor.NativeSaveIsolation.SetPresentation(owner, token, CavesOfOoo.Rendering.WorldPresentationMode.Flat16x24);
    var target = System.IO.Path.Combine(root, marker);
    foreach (string name in new[] { "Quick.json", "Quick.sav.gz", "Quick.json.bak", "Quick.sav.gz.bak" })
    {
        string source = System.IO.Path.Combine(checkpoint, name);
        if (System.IO.File.Exists(source))
            System.IO.File.Copy(source, System.IO.Path.Combine(target, name), true);
        else if (!name.EndsWith(".bak"))
            throw new InvalidOperationException("Required checkpoint file absent: " + name);
    }
    EditorApplication.isPlaying = true;
    return new { root, token, checkpoint, target, titleInput = "C: native Continue" };
}
catch
{
    CavesOfOoo.Editor.NativeSaveIsolation.Finish(owner, token, 4);
    throw;
}
