using System;
using System.Linq;
using UnityEditor;
using System.IO;
using System.IO.Compression;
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
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/clone/Assets") throw new Exception("Wrong verification project");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        TraderPart.Factory = TraderRestockSystem.Factory = factory;
        LootTableRegistry.Initialize(Resources.Load<TextAsset>("Content/Data/Loot/LootTables").text);
        string src = "/Users/steven/coo-verification/runs/WorkshopShift20261213/saved-after-tine/c864550dcaa84202befdb13ec862055d";
        var state = SaveGameService.LoadState(Path.Combine(src, "Quick.sav.gz"), factory);
        foreach (string name in new[]{"LakePerch", "CutlassPerch"})
        {
            var fish = factory.CreateEntity(name);
            fish.GetPart<StackerPart>().StackCount = 2;
            if (!state.Player.GetPart<InventoryPart>().AddObject(fish)) throw new Exception("Cannot give control catch");
        }
        string dest = "/Users/steven/coo-verification/runs/WorkshopShift20261213/catch-start/" + state.GameID;
        Directory.CreateDirectory(dest);
        using(var stream = File.Create(Path.Combine(dest,"Quick.sav.gz")))
        using(var zip = new GZipStream(stream, CompressionMode.Compress)) state.Save(new SaveWriter(zip));
        File.Copy(Path.Combine(src,"Quick.json"), Path.Combine(dest,"Quick.json"), true);
        foreach (string file in new[]{"Quick.sav.gz","Quick.json"}) File.Copy(Path.Combine(dest,file),Path.Combine(dest,file+".bak"),true);
        Debug.Log("Workshop catch control: added two fresh fish of each species to the traveller after the Tine weir gapped");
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
