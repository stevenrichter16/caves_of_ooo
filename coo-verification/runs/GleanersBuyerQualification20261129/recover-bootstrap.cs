const string owner = "Codex.GleanersBuyerQualification20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", "") || CavesOfOoo.Scenarios.ScenarioRunner.PendingScenario != null)
    throw new System.InvalidOperationException("No private Stump game");
var bootstrap = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.GameBootstrap>();
var input = bootstrap.GetComponent<CavesOfOoo.Rendering.InputHandler>();
var f = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var t=bootstrap.GetType();
if (t.GetField("_player",f).GetValue(bootstrap)!=null || t.GetField("_factory",f).GetValue(bootstrap)!=null
 || t.GetField("_zoneManager",f).GetValue(bootstrap)!=null || input.PlayerEntity!=null || input.CurrentZone!=null)
    throw new System.InvalidOperationException("Bootstrap already ran or is in progress");
t.GetMethod("Start",f).Invoke(bootstrap,null);
return new { inputPlayer=input.PlayerEntity == null ? null : input.PlayerEntity.ID, inputZone=input.CurrentZone == null ? null : input.CurrentZone.ZoneID };
