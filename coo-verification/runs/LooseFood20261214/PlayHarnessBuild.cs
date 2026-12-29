using System;
using System.Linq;
using System.IO;
using System.IO.Compression;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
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
    private static void PrepareComparison()
    {
        if (!Application.isBatchMode || !Application.dataPath.EndsWith("/clone4/Assets")) throw new InvalidOperationException(Application.dataPath);
        const string root = "/Users/steven/coo-verification/runs/";
        const string id = "c6079358f8fc4e4d83fd8416612932e3";
        string source = Path.Combine(root, "ReadingKnotflaxCord20261214/after-inspected", id);
        string destination = Path.Combine(root, "LooseFood20261214/supplied", id);
        if (File.Exists(Path.Combine(destination,"Quick.sav.gz"))) return;
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var state = SaveGameService.LoadState(Path.Combine(source,"Quick.sav.gz"), factory);
        var actor = state.Player;
        var zone = state.ZoneManager.ActiveZone;
        if (zone.GetEntityPosition(actor) != (65,10)) throw new InvalidOperationException("position changed");
        var pack = actor.GetPart<InventoryPart>();
        var fruit = factory.CreateEntity("EmberFruit");
        if (!pack.AddObject(fruit)) throw new InvalidOperationException("could not place fruit");
        BrewRuleRegistry.EnsureInitialized();
        if (!BrewingService.TryBrew(actor, factory, new[]{fruit}, out var snack,out var result,out var why)) throw new InvalidOperationException(why);
        if (result.Form != "Food" || !pack.RemoveObject(snack) || !zone.AddEntity(snack,65,11)) throw new InvalidOperationException("snack");
        var meal = factory.CreateEntity("FieldMeal");
        if (!zone.AddEntity(meal,66,10)) throw new InvalidOperationException("field meal");
        actor.GetStat("Hitpoints").BaseValue = 16;
        if (!actor.ApplyEffect(new BleedingEffect(100,"1"), null, zone) || !actor.ApplyEffect(new ParchedEffect {Stacks=2},null,zone)) throw new InvalidOperationException("conditions");
        Directory.CreateDirectory(destination);
        File.Copy(Path.Combine(source,"Quick.json"),Path.Combine(destination,"Quick.json"));
        using (var file=File.Create(Path.Combine(destination,"Quick.sav.gz")))
        using (var stream=new GZipStream(file,System.IO.Compression.CompressionLevel.Fastest))
            state.Save(new SaveWriter(stream));
        Debug.Log("LOOSE_FOOD_CONTROL: "+meal.ID+" / "+snack.ID+" "+snack.GetDisplayName());
    }

    public static void Mac()
    {
        string output = Environment.GetEnvironmentVariable("COO_BUILD_OUT");
        if (string.IsNullOrEmpty(output)) { Debug.Log("COO_BUILD_RESULT: no COO_BUILD_OUT"); EditorApplication.Exit(2); return; }
        PrepareComparison();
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
