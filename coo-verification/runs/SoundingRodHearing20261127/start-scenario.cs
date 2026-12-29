string owner="Codex.SoundingRodHearing20261127.";
if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty||CavesOfOoo.Core.SaveGameService.SaveRootOverride!=null||CavesOfOoo.Scenarios.ScenarioRunner.PendingScenario!=null)
    throw new InvalidOperationException("Editor unavailable");
var token=CavesOfOoo.Editor.NativeSaveIsolation.Begin(owner,"sounding-rod-hearing",false);
SessionState.SetString(owner+"token",token);
CavesOfOoo.Editor.NativeSaveIsolation.SetPresentation(owner,token,CavesOfOoo.Rendering.WorldPresentationMode.Flat16x24);
SessionState.SetBool(owner+"scenario",true);
SessionState.SetInt(owner+"previousSeed",CavesOfOoo.Core.NativeAuditBootstrapSettings.RequestedSeed);
SessionState.SetString(owner+"lastScenario",CavesOfOoo.Scenarios.ScenarioRunner.LastLaunched?.AssemblyQualifiedName??"");
SessionState.SetBool(owner+"lastWild",CavesOfOoo.Scenarios.ScenarioRunner.LastWildStart);
SessionState.SetInt(owner+"lastBiome",(int)CavesOfOoo.Scenarios.ScenarioRunner.LastWildBiome);
SessionState.SetInt(owner+"lastDepth",CavesOfOoo.Scenarios.ScenarioRunner.LastWildDepth);
SessionState.SetString(owner+"lastStart",CavesOfOoo.Scenarios.ScenarioRunner.LastStartZoneID);
CavesOfOoo.Core.NativeAuditBootstrapSettings.RequestedSeed=64;
CavesOfOoo.Scenarios.ScenarioRunner.LaunchAt<CavesOfOoo.Scenarios.Custom.SoundingRodShowcase>("Overworld.10.11.1");
return new {root=CavesOfOoo.Core.SaveGameService.SaveRootOverride,token};
