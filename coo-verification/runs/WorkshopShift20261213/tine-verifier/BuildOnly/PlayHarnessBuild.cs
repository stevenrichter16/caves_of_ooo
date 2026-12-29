using System;
using System.Linq;
using UnityEditor;
using System.IO;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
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
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/clone/Assets") throw new Exception("isolated verification required");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var archive = "/Users/steven/coo-verification/runs/TineFieldStakes20261130/at-weir/c864550dcaa84202befdb13ec862055d/Quick.sav.gz";
        var state = SaveGameService.LoadState(archive, factory);
        var zone = state.ZoneManager.ActiveZone;
        File.WriteAllLines("/Users/steven/coo-verification/runs/WorkshopShift20261213/tine-start.txt",zone.GetReadOnlyEntities().Where(e=>e.HasPart<TraderPart>() || e.HasPart<PlaceSiteObjectPart>() || e.HasTag("Player")).Select(e=>e.BlueprintName+" "+e.GetDisplayName()+" "+zone.GetEntityPosition(e)+" stock="+e.GetPart<TraderPart>()?.StockTable+" last delivery="+e.GetPart<MerchantStockPart>()?.LastSpecialTick));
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
