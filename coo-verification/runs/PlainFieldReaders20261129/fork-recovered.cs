const string owner = "Codex.PlainFieldReaders20261129.";
const string checkpoint = "/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CargoSled20261124/Actual/Recovered85/7ce9d799d2c946a08602e63db9b82446";
string marker = "7ce9d799d2c946a08602e63db9b82446";
if (!Guid.TryParseExact(marker, "N", out _)
    || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
    || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty
    || CavesOfOoo.Core.SaveGameService.SaveRootOverride != null
    || CavesOfOoo.Scenarios.ScenarioRunner.PendingScenario != null)
    throw new InvalidOperationException("Editor unavailable for an isolated Sodden fork");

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
