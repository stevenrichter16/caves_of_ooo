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
        string src = "/Users/steven/coo-verification/runs/CinderholdPorterSale20261130/fixture/c6079358f8fc4e4d83fd8416612932e3";
        var state = SaveGameService.LoadState(Path.Combine(src, "Quick.sav.gz"), factory);
        var zone = state.ZoneManager.ActiveZone;
        var buyer = zone.GetReadOnlyEntities().Single(x => x.ID == "33101");
        var box = zone.GetReadOnlyEntities().Single(x => x.ID == "33206");
        var moss = box.GetPart<ContainerPart>().Contents.Single();
        if (moss.BlueprintName != "FireMoss" || moss.GetPart<StackerPart>().StackCount != 3 || WorkshopQuenchStock.Held(buyer) != 0) throw new Exception("Wrong starting stock");
        Entity Lichen(int units, bool contaminated)
        {
            var plant = factory.CreateEntity("FrostLichen");
            plant.GetPart<StackerPart>().StackCount = units;
            if (contaminated) plant.GetPart<ReagentPart>().PropertiesRaw = "cold:2, heat:2";
            return plant;
        }
        var dirty = Lichen(3,true);
        if (!buyer.GetPart<InventoryPart>().AddObject(dirty)) throw new Exception("Shelf stock rejected");
        var spoiled = Lichen(1,true); var clean = Lichen(2,false);
        var store = box.GetPart<ContainerPart>();
        if (!store.AddItem(spoiled) || !store.AddItem(clean) || !store.Contents.Contains(spoiled) || !store.Contents.Contains(clean)) throw new Exception("Reagents merged");
        if (WorkshopQuenchStock.Held(buyer) != 0) throw new Exception("Unusable stock filled a commission");
        File.WriteAllText("/Users/steven/coo-verification/runs/WorkshopShift20261213/quality-start.txt", "player "+zone.GetEntityPosition(state.Player)+" smith "+zone.GetEntityPosition(buyer)+" box "+zone.GetEntityPosition(box)+"\nstock "+string.Join(", ",store.Contents.Select(e=>e.GetDisplayName()+" "+e.GetPart<ReagentPart>()?.PropertiesRaw)));
        string dest = "/Users/steven/coo-verification/runs/WorkshopShift20261213/quality-start/" + state.GameID;
        Directory.CreateDirectory(dest);
        using(var stream = File.Create(Path.Combine(dest,"Quick.sav.gz")))
        using(var zip = new GZipStream(stream, CompressionMode.Compress)) state.Save(new SaveWriter(zip));
        File.Copy(Path.Combine(src,"Quick.json"), Path.Combine(dest,"Quick.json"), true);
        foreach (string file in new[]{"Quick.sav.gz","Quick.json"}) File.Copy(Path.Combine(dest,file),Path.Combine(dest,file+".bak"),true);
        Debug.Log("Workshop grade control: 3 contaminated on shelf, 1 contaminated and 2 sound lichen in the original moss box");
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
