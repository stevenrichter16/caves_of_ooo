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

        if (Application.dataPath != "/Users/steven/coo-verification/clone3/Assets") throw new Exception("Fixture requires the private clone");
        string root = "/Users/steven/coo-verification/runs/WorkshopShift20261213";
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        TraderPart.Factory = TraderRestockSystem.Factory = factory;
        LootTableRegistry.Initialize(Resources.Load<TextAsset>("Content/Data/Loot/LootTables").text);
        foreach (var scenario in new[] { "sieve-control", "awning-control" })
        {
            string src = Path.Combine(root, "earned-sweepings", "50e670c30b6d48feb82756df64bd1cbc");
            var state = SaveGameService.LoadState(Path.Combine(src, "Quick.sav.gz"), factory);
            var player = state.Player;
            var pack = player.GetPart<InventoryPart>();
            var manager = state.ZoneManager;
            var existing = manager.GetZone(state.ActiveZoneID);
            var id = (from x in Enumerable.Range(1, WorldMap.Width-2) from y in Enumerable.Range(1, WorldMap.Height-2)
                      let key = WorldMap.ToZoneID(x,y,0)
                      where WorldMapAuthoring.BiomeAt(x,y)==BiomeType.Beating && HeldPlaceZones.Classify(manager,key)==HeldPlaceZoneClass.WildSurface
                      orderby Math.Abs(x-8)+Math.Abs(y-16),x,y select key).First();
            var zone = manager.GetZone(id);
            bool Open(int x, int y)
            {
                var cell = zone.GetCell(x,y);
                return cell != null && !cell.IsInterior && !cell.BlocksMovement() && !PlacementCheck.Hazard(zone,cell)
                    && !cell.Occupants.Any(e => e.HasTag("Creature") || e.HasPart<LiquidPoolPart>());
            }
            var otherActors=zone.GetAllEntities().Where(e=>e.HasPart<BrainPart>()).Select(zone.GetEntityCell).Where(c=>c!=null).ToArray();
            var start=(from x in Enumerable.Range(5,Zone.Width-13) from y in Enumerable.Range(5,Zone.Height-10)
                      where Enumerable.Range(-1,8).All(dx=>Enumerable.Range(-1,3).All(dy=>Open(x+dx,y+dy)))
                      orderby otherActors.Select(c=>Math.Max(Math.Abs(x-c.X),Math.Abs(y-c.Y))).DefaultIfEmpty(15).Min() descending
                      select zone.GetCell(x,y)).First();
            if (!existing.RemoveEntity(player) || !zone.AddEntity(player,start.X,start.Y)) throw new Exception("Cannot place traveler");
            manager.SetActiveZone(zone); state.ActiveZoneID = zone.ZoneID;
            foreach (var entry in state.TurnManager.GetSavedEntries()) if(entry.Entity!=player && zone.GetEntityCell(entry.Entity)==null) state.TurnManager.RemoveEntity(entry.Entity);
            foreach (var wildlife in zone.GetAllEntities().Where(e=>e.HasPart<BrainPart>())) state.TurnManager.AddEntity(wildlife);
            if (scenario == "sieve-control")
            {
                if (!pack.AddObject(factory.CreateEntity("CampBox"))) throw new Exception("No room for box");
            }
            else
            {
                var bird = factory.CreateEntity("SkySari");
                if (!zone.AddEntity(bird,start.X+6,start.Y)) throw new Exception("Cannot place sky-sari");
                state.TurnManager.AddEntity(bird);
                bird.GetPart<BrainPart>().SetPersonallyHostile(player, false);
                if(!pack.AddObject(factory.CreateEntity("CampAwning"))) throw new Exception("No room for awning");
                Debug.Log($"AWNING CONTROL: {id}, traveler {start.X},{start.Y} bird {start.X+6},{start.Y}; no windup or dive preloaded.");
            }
            string dest = Path.Combine(root,scenario,state.GameID);
            Directory.CreateDirectory(dest);
            using (var stream=File.Create(Path.Combine(dest,"Quick.sav.gz")))
            using (var zip=new GZipStream(stream,CompressionMode.Compress)) state.Save(new SaveWriter(zip));
            File.Copy(Path.Combine(src,"Quick.json"),Path.Combine(dest,"Quick.json"),true);
            foreach (var file in new[]{"Quick.sav.gz","Quick.json"}) File.Copy(Path.Combine(dest,file),Path.Combine(dest,file+".bak"),true);
            Debug.Log("WORKSITE CONTROL: "+dest);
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
