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
        if (!pack.Objects.Any(item => item.HasPart<FishTrapPart>())) throw new Exception("Owned trap missing");
        if (pack.Objects.Any(item => item.BlueprintName == FishSpecies.Cutlass || item.BlueprintName == FishSpecies.Ordinary))
            throw new Exception("Player must start without fish");
        var manager = state.ZoneManager;
        var stumps = (from x in Enumerable.Range(0,WorldMap.Width) from y in Enumerable.Range(0,WorldMap.Height)
            where manager.WorldMap.GetBiome(x,y) == BiomeType.Stump
            orderby Math.Max(Math.Abs(x-3),Math.Abs(y-6)), x, y select (x,y)).Take(12);
        Zone found = null; Cell bank = null;
        foreach (var (wx,wy) in stumps)
        {
            var zone=manager.GetZone(WorldMap.ToZoneID(wx,wy,0));
            var seen = new System.Collections.Generic.HashSet<Cell>();
            foreach(var water in zone.GetAllEntities().Where(e => e.HasPart<LiquidPoolPart>()))
            {
                var at=zone.GetEntityCell(water);
                if(FishPond.StructuralAt(zone,at.X,at.Y)!=water) continue;
                for(int dx=-1;dx<=1 && bank==null;dx++)
                    for(int dy=-1;dy<=1 && bank==null;dy++)
                    {
                        var cell=zone.GetCell(at.X+dx,at.Y+dy);
                        if(cell==null || !seen.Add(cell) || cell.IsInterior || cell.IsWall() || cell.Occupants.Any(e=>e.GetPart<PhysicsPart>() is {Solid:true})
                            || FishPond.StructuralAt(zone,cell.X,cell.Y)!=null || !FishPond.TryFind(zone,cell.X,cell.Y,out var anchor)
                            || FishSpecies.ForPond(zone,anchor)!=FishSpecies.Cutlass) continue;
                        found=zone; bank=cell;
                    }
                if(bank!=null)break;
            }
            if(bank!=null)break;
        }
        if(found==null || !manager.GetZone(state.ActiveZoneID).RemoveEntity(player) || !found.AddEntity(player,bank.X,bank.Y))
            throw new Exception("No cutlass shore or traveller could not arrive");
        manager.SetActiveZone(found); state.ActiveZoneID=found.ZoneID;
        player.GetStat("Hitpoints").BaseValue=40;
        if (!pack.AddObject(factory.CreateEntity("FrostLichen"))) throw new Exception("No room for lichen");
        Debug.Log($"Cutlass start: {state.ActiveZoneID} ({bank.X},{bank.Y}), zero fish, own trap, full health, one frost lichen.");
        string dest = "/Users/steven/coo-verification/runs/WorkshopShift20261213/cutlass-start/" + state.GameID;
        Directory.CreateDirectory(dest);
        using(var stream = File.Create(Path.Combine(dest,"Quick.sav.gz")))
        using(var zip = new GZipStream(stream, CompressionMode.Compress)) state.Save(new SaveWriter(zip));
        File.Copy(Path.Combine(src,"Quick.json"), Path.Combine(dest,"Quick.json"), true);
        foreach (string file in new[]{"Quick.sav.gz","Quick.json"}) File.Copy(Path.Combine(dest,file),Path.Combine(dest,file+".bak"),true);
        Debug.Log("Cutlass arrival control written");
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
