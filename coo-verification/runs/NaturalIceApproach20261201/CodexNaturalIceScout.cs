using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

public static class CodexNaturalIceScout
{
    const string Run = "/Users/steven/coo-verification/runs/NaturalIceApproach20261201";
    const string Seed = "/Users/steven/coo-verification/runs/RimeBlade20261201/rime-coat-continued/c6079358f8fc4e4d83fd8416612932e3/Quick.sav.gz";
    static readonly (int dx, int dy, string key)[] Steps = {(1,0,"Right"), (-1,0,"Left"), (0,-1,"Up"), (0,1,"Down")};
    public static void Probe()
    {
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Isolated verification only");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        TraderPart.Factory = factory;
        LootTableRegistry.Initialize(Resources.Load<TextAsset>("Content/Data/Loot/LootTables").text);
        var state = SaveGameService.LoadState(Seed, factory);
        var active = state.ZoneManager.ActiveZone;
        var player = state.Player;
        var start = active.GetEntityCell(player);
        var knownDry = new Dictionary<(int x,int y),string> { [(start.X,start.Y)] = "" };
        var queue = new Queue<(int x,int y)>();
        queue.Enqueue((start.X,start.Y));
        while (queue.Count > 0)
        {
            var point = queue.Dequeue();
            foreach(var step in Steps)
            {
                var next = (x:point.x+step.dx,y:point.y+step.dy);
                var cell = active.GetCell(next.x,next.y);
                var tile = active.TileState.Get(next.x,next.y);
                if (knownDry.ContainsKey(next) || cell is not { Explored: true } || cell.BlocksMovement(player)
                    || cell.Objects.Any(e => e.HasTag("Creature") || e.HasPart<LiquidPoolPart>() || e.BlueprintName == "IceSheet" || e.HasPart<TileStateSourcePart>())
                    || tile?.Coatings.Count > 0 || tile?.CloudTurns > 0) continue;
                knownDry[next] = (knownDry[point] + " " + step.key).TrimStart();
                queue.Enqueue(next);
            }
        }
        var zones = state.ZoneManager.CachedZones.Values.Where(z => z.ZoneID.StartsWith("Overworld.") && !z.ZoneID.EndsWith(".0"));
        var rows = zones.Select(z => new { zone=z.ZoneID, ice=z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="IceSheet").Select(e=>{
            var c=z.GetEntityCell(e); var tile=z.TileState.Get(c.X,c.Y);
            return new {e.ID, c.X,c.Y,c.Explored,c.IsVisible, pureCold=e.GetPart<TileStateSourcePart>()?.Cold,
                cold=tile?.Cold, heat=tile?.Heat, coatings=tile?.Coatings.Select(layer=>new { layer.Id,layer.Turns }),
                neighbors=Steps.Select(d=>{
                    var adjacent=z.GetCell(c.X-d.dx,c.Y-d.dy);
                    return adjacent == null? null : new { adjacent.X, adjacent.Y, adjacent.Explored, blocked=adjacent.BlocksMovement(player),
                        occupants=adjacent.Objects.Select(e=>e.BlueprintName), knownDryApproach=z==active && knownDry.TryGetValue((adjacent.X,adjacent.Y),out var path)?path:null, intoIce=d.key};
                }).Where(x=>x!=null).ToArray()};
        }).ToArray() }).Where(x=>x.ice.Length>0).ToArray();
        File.WriteAllText(Path.Combine(Run,"scout.json"),JsonConvert.SerializeObject(new {state.WorldSeed, actorAt=new{ start.X,start.Y}, active=active.ZoneID, countDry=knownDry.Count, rows},Formatting.Indented));
    }
}
