using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Clone-only player build for play evidence. Gives the player its own company and product
/// name so its saves and preferences live apart from the owner's normal game. Copied into
/// the clone's Assets/Editor only for the build, and removed again afterwards -- it must
/// never be committed under Assets.
/// </summary>
public static class PlayHarnessBuild
{
    public static void Mac()
    {
        if (Application.dataPath != "/Users/steven/coo-verification/clone3/Assets") throw new System.Exception("Use a verification clone.");
        var factory = new CavesOfOoo.Data.EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var save = System.IO.Directory.GetFiles("/Users/steven/coo-verification/runs/WorkshopShift20261213/earned-quarry-payment", "Quick.sav.gz", System.IO.SearchOption.AllDirectories).Single();
        var state = CavesOfOoo.Core.SaveGameService.LoadState(save, factory);
        var zone = state.ZoneManager.GetZone(state.ActiveZoneID);
        foreach (var owner in zone.GetReadOnlyEntities())
        {
            var pack = owner.GetPart<CavesOfOoo.Core.InventoryPart>();
            var storage = owner.GetPart<CavesOfOoo.Core.ContainerPart>();
            var harvest = owner.GetPart<CavesOfOoo.Core.HarvestablePart>();
            var useful = pack?.Objects.Where(e => e.BlueprintName == "FireClay" || e.BlueprintName == "DryClaySpoil").ToList();
            var contents = storage?.Contents.Where(e => e.BlueprintName == "FireClay" || e.BlueprintName == "DryClaySpoil").ToList();
            if (owner.BlueprintName != "MinePump" && (useful == null || useful.Count == 0) && (contents == null || contents.Count == 0)) continue;
            var cell = zone.GetEntityCell(owner);
            Debug.Log($"Mine survey {owner.BlueprintName} {owner.GetDisplayName()} at {cell.X},{cell.Y}, pack {string.Join(",",useful?.Select(e=>e.BlueprintName) ?? Enumerable.Empty<string>())}, container {string.Join(",",contents?.Select(e=>e.BlueprintName) ?? Enumerable.Empty<string>())}, basket {harvest?.Name}, spent {harvest?.Harvested}.");
        }
        string output = Environment.GetEnvironmentVariable("COO_BUILD_OUT");
        if (string.IsNullOrEmpty(output)) { Debug.Log("COO_BUILD_RESULT: no COO_BUILD_OUT"); EditorApplication.Exit(2); return; }
        PlayerSettings.companyName = "CavesOfOooPlaytests";
        PlayerSettings.productName = Environment.GetEnvironmentVariable("COO_BUILD_PRODUCT") ?? "Caves of Ooo Playtest";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.cavesofooo.playharness");
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 800;
        PlayerSettings.resizableWindow = true;
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes, locationPathName = output, target = BuildTarget.StandaloneOSX,
            options = BuildOptions.None,
        });
        var summary = report.summary;
        Debug.Log($"COO_BUILD_RESULT: {summary.result} errors={summary.totalErrors} warnings={summary.totalWarnings}"
            + $" seconds={summary.totalTime.TotalSeconds:0.###} size={summary.totalSize}");
        EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
