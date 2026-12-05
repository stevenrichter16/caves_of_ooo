$ErrorActionPreference='Stop'
$env:COO_REPO=(Get-Location).Path
$bin='/tmp/coo-dl036-ops/house-regression/bin/Debug/net8.0'
$dll=Join-Path $bin EditModeRunner.dll
$null=[Reflection.Assembly]::LoadFrom($dll)
$refs=@($dll)+ (Get-ChildItem "$PSHome/ref/*.dll").FullName
Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
public static class ArchiveHouseCheck {
    public static void Run(string path, string expected) {
        var factory = new EntityFactory();
        string root=Environment.GetEnvironmentVariable("COO_REPO");
        factory.LoadBlueprints(File.ReadAllText(Path.Combine(root,"Assets/Resources/Content/Blueprints/Objects.json")));
        HouseDramaLoader.LoadAll();
        HouseDramaRuntime.Reset();
        foreach(var def in HouseDramaLoader.GetAll()) HouseDramaRuntime.RegisterDrama(def);
        var ids=HouseDramaRuntime.GetAllDramaIds();
        var initial=ids.ToDictionary(id=>id, id=>HouseDramaRuntime.GetDrama(id));
        if(initial.Values.Any(d=>d.IsActive)) throw new Exception("unclean cold start");
        AppDomain.CurrentDomain.AssemblyResolve += (_, args) => args.Name.StartsWith("CavesOfOoo,") ? typeof(Entity).Assembly : null;
        var state=SaveGameService.LoadState(path,factory);
        var manager=state.ZoneManager;
        var active=string.Join(",",ids.Where(id=>HouseDramaRuntime.IsDramaActive(id)).OrderBy(id=>id));
        Console.WriteLine($"Turn={state.TurnManager.TickCount}; ActiveZone={manager.ActiveZone.ZoneID}; ActiveDrama={active}");
        bool capsule=state.World!=null && state.World.Properties.ContainsKey("HouseDrama.Runtime.v1");
        Console.WriteLine($"Progress capsule present={capsule}");
        if(capsule || active!=expected) throw new Exception("unexpected activation: "+active);
        foreach(var pair in manager.CachedZones) {
            var z=pair.Value;
            var cast=z.GetReadOnlyEntitiesWithPart<HouseDramaPart>();
            if(cast.Count==0)continue;
            var xy=WorldMap.FromZoneID(pair.Key);
            Console.WriteLine($"Saved cast {pair.Key}, {manager.WorldMap.GetPOI(xy.x,xy.y)?.Name}, visited={manager.WorldMap.IsVisited(xy.x,xy.y)}: "+string.Join(", ",cast.Select(e=>e.GetPart<HouseDramaPart>().DramaID+"/"+e.GetPart<HouseDramaPart>().NpcId+"#"+e.ID)));
        }
        foreach(var id in ids) {
            var house=HouseDramaRuntime.GetDrama(id); var authored=initial[id];
            bool same=house.WitnessKnowledge.Count==authored.WitnessKnowledge.Count && authored.WitnessKnowledge.All(p=>house.WitnessKnowledge.TryGetValue(p.Key,out var found)&&found.SetEquals(p.Value));
            bool initialPressure=house.PressurePoints.Count==authored.PressurePoints.Count && authored.PressurePoints.Keys.All(k=>house.PressurePoints.TryGetValue(k,out var pp)&&pp.State==(house.IsActive?"active":"dormant")&&pp.Substate==null&&pp.PathTaken==null);
            Console.WriteLine($"{id}: all {house.WitnessKnowledge.Count} witness sets match authored initial facts={same}, all {house.PressurePoints.Count} pressure points initial/pathless={initialPressure}, closed paths={house.ClosedPaths.Count}, corruption={house.CorruptionScore}");
            if(!same||!initialPressure||house.ClosedPaths.Count!=0||house.CorruptionScore!=0)throw new Exception("unexpected invented progress");
        }
        var receipts=state.Player.IntProperties.Count(p=>p.Key.StartsWith("HouseVexTestimony:"));
        Console.WriteLine("New-format traveler testimony receipts="+receipts);
        if(receipts!=0)throw new Exception("unexpected receipt");
    }
}
'@ -ReferencedAssemblies $refs -IgnoreWarnings -WarningAction SilentlyContinue
[ArchiveHouseCheck]::Run($env:HOUSE_ARCHIVE,$env:HOUSE_EXPECTED)