const string owner = "Codex.TineWeirContractDay20261127.";
if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
    || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty
    || CavesOfOoo.Core.SaveGameService.SaveRootOverride != null
    || CavesOfOoo.Scenarios.ScenarioRunner.PendingScenario != null)
    throw new InvalidOperationException("Editor unavailable for a fresh isolated run");
if (!EditorSettings.enterPlayModeOptionsEnabled
    || (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) == 0)
    throw new InvalidOperationException("Seed 2 must be set before GameBootstrap; use the established editor Play mode without domain reload");

string token = CavesOfOoo.Editor.NativeSaveIsolation.Begin(owner, "tine-weir-contract-day", false);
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
    CavesOfOoo.Core.NativeAuditBootstrapSettings.RequestedSeed = 2;
    CavesOfOoo.Core.NativeAuditBootstrapSettings.AllowStartingBuildChoice = true;
    if (CavesOfOoo.Core.NativeAuditBootstrapSettings.ResolveSeed() != 2)
        throw new InvalidOperationException("Native seed requires an owned private save root");
    EditorApplication.isPlaying = true;
    return new { root, token, titleInput = "N after prepare-new.cs; ordinary build picker" };
}
catch
{
    CavesOfOoo.Core.NativeAuditBootstrapSettings.RequestedSeed = SessionState.GetInt(owner + "previousSeed", 0);
    CavesOfOoo.Core.NativeAuditBootstrapSettings.AllowStartingBuildChoice = SessionState.GetBool(owner + "previousBuildChoice", false);
    CavesOfOoo.Editor.NativeSaveIsolation.Finish(owner, token, 4);
    throw;
}
