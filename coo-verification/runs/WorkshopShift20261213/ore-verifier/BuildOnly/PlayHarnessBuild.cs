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
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/clone2/Assets") throw new Exception("Wrong verification project");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        TraderPart.Factory = TraderRestockSystem.Factory = factory;
        LootTableRegistry.Initialize(Resources.Load<TextAsset>("Content/Data/Loot/LootTables").text);
        string src = "/Users/steven/coo-verification/runs/WorkshopShift20261213/earned-perch-supper/50e670c30b6d48feb82756df64bd1cbc";
        var state = SaveGameService.LoadState(Path.Combine(src, "Quick.sav.gz"), factory);
        var player = state.Player;
        var pack = player.GetPart<InventoryPart>();
        if (pack.Objects.Any(i => i.BlueprintName=="ChoirIron" || i.BlueprintName=="IronWashings")) throw new Exception("Packed ore at start");
        var manager=state.ZoneManager;
        var candidates=(from x in Enumerable.Range(1,WorldMap.Width-2) from y in Enumerable.Range(1,WorldMap.Height-2)
            let distance=Math.Max(Math.Abs(x-6),Math.Abs(y-6)) where distance<=3
            orderby distance,x,y select (x,y)).ToArray();
        Zone found=null; Cell stand=null; Entity source=null;
        foreach(var (x,y) in candidates)
        {
            for(int depth=1;depth<=2 && found==null;depth++)
            {
                var zone=manager.GetZone(WorldMap.ToZoneID(x,y,depth)); if(zone==null)continue;
                foreach(var cache in zone.GetAllEntities().Where(i=>i.BlueprintName=="OreCache" && i.GetPart<ContainerPart>() is {IsLocked:false} c && c.Contents.Any(lot=>lot.BlueprintName=="IronWashings")))
                {
                    var at=zone.GetEntityCell(cache);
                    for(int dx=-1;dx<=1 && stand==null;dx++)for(int dy=-1;dy<=1 && stand==null;dy++)
                    {
                        if(dx==0 && dy==0)continue;
                        var cell=zone.GetCell(at.X+dx,at.Y+dy);
                        if(cell==null || cell.IsWall() || cell.Occupants.Any(e=>e.GetPart<PhysicsPart>() is {Solid:true})) continue;
                        stand=cell; found=zone; source=cache;
                    }
                    if(found!=null)break;
                }
            }
            if(found!=null)break;
        }
        if(found==null || !manager.GetZone(state.ActiveZoneID).RemoveEntity(player) || !found.AddEntity(player,stand.X,stand.Y))
            throw new Exception("No naturally loaded shallow ore cache in range");
        manager.SetActiveZone(found); state.ActiveZoneID=found.ZoneID;
        player.GetStat("Hitpoints").BaseValue=40;
        if (!pack.AddObject(factory.CreateEntity("HandSieve"))) throw new Exception("No room for sieve");
        var position=found.GetEntityCell(source);
        Debug.Log($"Quarry start: {state.ActiveZoneID} at {stand.X},{stand.Y}; natural ore cache {source.ID} at {position.X},{position.Y}; its existing contents: {string.Join(", ",source.GetPart<ContainerPart>().Contents.Select(i=>i.BlueprintName))}. No ore carried.");
        string dest="/Users/steven/coo-verification/runs/WorkshopShift20261213/quarry-start/"+state.GameID;
        Directory.CreateDirectory(dest);
        using(var stream = File.Create(Path.Combine(dest,"Quick.sav.gz")))
        using(var zip = new GZipStream(stream, CompressionMode.Compress)) state.Save(new SaveWriter(zip));
        File.Copy(Path.Combine(src,"Quick.json"), Path.Combine(dest,"Quick.json"), true);
        foreach (string file in new[]{"Quick.sav.gz","Quick.json"}) File.Copy(Path.Combine(dest,file),Path.Combine(dest,file+".bak"),true);
        Debug.Log("Quarry arrival control written");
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
