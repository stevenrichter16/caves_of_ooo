const string owner = "Codex.GleanersDryBranch20261127.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", "")
    || CavesOfOoo.Scenarios.ScenarioRunner.PendingScenario != null)
    throw new InvalidOperationException("No isolated ordinary Tine run");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var world = input?.ZoneManager as CavesOfOoo.Core.OverworldZoneManager;
if (input?.PlayerEntity == null || world == null)
    throw new InvalidOperationException("Wait for GameBootstrap to reach the boot menu");
if (world.WorldSeed != 2 || CavesOfOoo.Core.NativeAuditBootstrapSettings.ResolveSeed() != 2)
    throw new InvalidOperationException("The already-generated boot world must be seed 2 before native N");
return new { seed = world.WorldSeed, pendingScenario = false, root, titleInput = "N" };
