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
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/clone3/Assets") throw new Exception("Wrong verification project");
        string output = Environment.GetEnvironmentVariable("COO_BUILD_OUT");
        if (string.IsNullOrEmpty(output)) { Debug.Log("COO_BUILD_RESULT: no COO_BUILD_OUT"); EditorApplication.Exit(2); return; }
        PlayerSettings.companyName = "CavesOfOooPlaytests";
        PlayerSettings.productName = Environment.GetEnvironmentVariable("COO_BUILD_PRODUCT") ?? "Caves of Ooo Playtest";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.cavesofooo.playharness");
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 800;
        PlayerSettings.resizableWindow = true;
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        string fixtureSource = Environment.GetEnvironmentVariable("COO_LEDGER_FIXTURE");
        if (!string.IsNullOrEmpty(fixtureSource))
        {
            const string root="/Users/steven/coo-verification/runs/LedgerSecondPatch20261213/";
            const string id="c6079358f8fc4e4d83fd8416612932e3";
            if (fixtureSource!=root+"old-arrival/"+id) throw new Exception("Unexpected private source.");
            string dest=root+"six-timber/"+id;
            if (!Directory.Exists(dest))
            {
                var factory=new EntityFactory();
                factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath,"Resources/Content/Blueprints/Objects.json")));
                var session=SaveGameService.LoadState(Path.Combine(fixtureSource,"Quick.sav.gz"),factory);
                var pack=session.Player.GetPart<InventoryPart>();
                if (session.TurnManager.TickCount!=2250 || session.ActiveZoneID!="Overworld.17.5.0" || pack.Objects.Any(o=>o.BlueprintName=="SalvagedTimber")) throw new Exception("Wrong private state.");
                var wood=factory.CreateEntity("SalvagedTimber");
                wood.ID="private-ledger-six-wood";wood.GetPart<StackerPart>().StackCount=6;
                if(!pack.AddObject(wood))throw new Exception("Failed arrange.");
                Directory.CreateDirectory(dest);
                File.Copy(Path.Combine(fixtureSource,"Quick.json"),Path.Combine(dest,"Quick.json"));
                using (var file=File.Create(Path.Combine(dest,"Quick.sav.gz")))
                using (var gzip=new GZipStream(file,System.IO.Compression.CompressionLevel.Optimal))
                    session.Save(new SaveWriter(gzip));
            }
        }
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
