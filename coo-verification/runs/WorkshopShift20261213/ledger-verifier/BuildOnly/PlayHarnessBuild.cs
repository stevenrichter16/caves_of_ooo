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
        string src = "/Users/steven/caves-of-ooo/Docs/Verification/GraphicsExecution/DrownedLedgerCourts/AfterCheckpoint";
        var state = SaveGameService.LoadState(Path.Combine(src, "Quick.sav.gz"), factory);
        var zone = state.ZoneManager.ActiveZone;
        var carried = state.Player.GetPart<InventoryPart>();
        foreach (var entry in new[] { (name: "SalvagedTimber", units: 4), (name: "FieldHaftComponent", units: 3) })
        {
            var stock = factory.CreateEntity(entry.name);
            stock.GetPart<StackerPart>().StackCount = entry.units;
            if (!carried.AddObject(stock)) throw new Exception("Cannot add survey control stock");
        }
        File.WriteAllText("/Users/steven/coo-verification/runs/WorkshopShift20261213/ledger-start.txt", "Player: "+zone.GetEntityPosition(state.Player)+"\n"+string.Join("\n",zone.GetReadOnlyEntities().Where(e=>e.HasPart<TraderPart>() || e.HasPart<PlaceSiteObjectPart>()).Select(e=>e.GetDisplayName()+" "+zone.GetEntityPosition(e)+" "+e.GetPart<TraderPart>()?.StockTable)));
        string dest = "/Users/steven/coo-verification/runs/WorkshopShift20261213/ledger-start/" + state.GameID;
        Directory.CreateDirectory(dest);
        using(var stream = File.Create(Path.Combine(dest,"Quick.sav.gz")))
        using(var zip = new GZipStream(stream, CompressionMode.Compress)) state.Save(new SaveWriter(zip));
        File.Copy(Path.Combine(src,"Quick.json"), Path.Combine(dest,"Quick.json"), true);
        foreach (string file in new[]{"Quick.sav.gz","Quick.json"}) File.Copy(Path.Combine(dest,file),Path.Combine(dest,file+".bak"),true);
        Debug.Log("Controlled supply: four timber and three hafts in the historic survey traveler pack");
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
