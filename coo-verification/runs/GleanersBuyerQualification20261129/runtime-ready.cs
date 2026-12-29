const string owner = "Codex.GleanersBuyerQualification20261129.";
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
return new
{
    playing = EditorApplication.isPlaying,
    compiling = EditorApplication.isCompiling,
    owned = root != null && root == SessionState.GetString(owner + "root", ""),
    root,
    player = input?.PlayerEntity?.ID,
    zone = input?.CurrentZone?.ZoneID,
    seed = (input?.ZoneManager as CavesOfOoo.Core.OverworldZoneManager)?.WorldSeed,
    requestedSeed = CavesOfOoo.Core.NativeAuditBootstrapSettings.RequestedSeed,
    pendingScenario = CavesOfOoo.Scenarios.ScenarioRunner.PendingScenario != null
};
