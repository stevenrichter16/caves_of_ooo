using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

public static class CodexFilterDeliveryAudit
{
    const string Run = "/Users/steven/coo-verification/runs/WellmeetFilterDelivery20261201";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";
    const string Original = "/Users/steven/coo-verification/runs/WellmeetBallast20261130/arrived/" + Game;
    const string Town = "Overworld.8.16.0", Bank = "Overworld.8.17.0", Request = "wellmeet-filters";
    static readonly (int x, int y, string key)[] Directions = {
        (-1,0,"Left"),(1,0,"Right"),(0,-1,"Up"),(0,1,"Down"),(-1,-1,"Keypad7"),(1,-1,"Keypad9"),(-1,1,"Keypad1"),(1,1,"Keypad3")
    };
    static EntityFactory Factory()
    {
        Require(Application.isBatchMode && Application.dataPath == "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets", "isolated verification only");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        TraderRestockSystem.Factory = factory;
        TraderPart.Factory = factory;
        LootTableRegistry.Initialize(Resources.Load<TextAsset>("Content/Data/Loot/LootTables").text);
        return factory;
    }
    static void Require(bool value, string note) { if (!value) throw new InvalidOperationException(note); }
    static int Units(Entity item) => item.GetPart<StackerPart>()?.StackCount ?? 1;
    static int[] At(Zone zone, Entity e) => e != null && zone?.GetEntityCell(e) is Cell c ? new[] {c.X,c.Y} : null;
    static string Walk(Zone zone, Entity player, (int x,int y) start, (int x,int y) finish)
    {
        var previous = new Dictionary<(int,int),((int,int) point,string key)> { [start]=(start,null) };
        var queue = new Queue<(int,int)>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var point = queue.Dequeue();
            if (point == finish)
            {
                var steps = new List<string>();
                for (var at = point; at != start; at = previous[at].point) steps.Add(previous[at].key);
                steps.Reverse();
                return string.Join(" ", steps);
            }
            foreach (var direction in Directions)
            {
                var next = (point.Item1 + direction.x, point.Item2 + direction.y);
                var cell = zone.GetCell(next.Item1,next.Item2);
                if (previous.ContainsKey(next) || cell == null || cell.BlocksMovement(player)
                    || cell.Occupants.Any(e => e != player && (e.HasTag("Creature") || e.HasPart<LiquidPoolPart>()))) continue;
                previous.Add(next, (point, direction.key));
                queue.Enqueue(next);
            }
        }
        return null;
    }
    static object ToNeighbor(Zone zone, Entity player, (int x,int y) start, (int x,int y) target)
    {
        return Directions.Select(d => new { seek = d.key, at = (target.x-d.x,target.y-d.y), steps=Walk(zone,player,start,(target.x-d.x,target.y-d.y)) })
            .Where(row => row.steps != null).OrderBy(row => row.steps.Split(' ',StringSplitOptions.RemoveEmptyEntries).Length).FirstOrDefault();
    }
    static object Inspect(EntityFactory factory, string label, string directory)
    {
        var state=SaveGameService.LoadState(Path.Combine(directory,"Quick.sav.gz"),factory);
        var player=state.Player;
        var active=state.ZoneManager.ActiveZone;
        var town=state.ZoneManager.GetZone(Town);
        var field=state.ZoneManager.GetZone(Bank);
        var recipient=town.GetReadOnlyEntities().SingleOrDefault(e => e.GetPart<RegionalRequestPart>()?.DefinitionId==Request);
        Require(recipient!=null,"Save has no bound merchant for this request "+label);
        var request=recipient.GetPart<RegionalRequestPart>();
        string cargoId=RegionalSituations.SourceId(RegionalSituations.Find(Request),state.WorldSeed);
        var cargo=field.GetReadOnlyEntities().FirstOrDefault(e => e.ID==cargoId);
        var pack=player.GetPart<InventoryPart>().Objects;
        var stock=recipient.GetPart<InventoryPart>().Objects;
        bool atTown=active==town;
        var goal=atTown?recipient:cargo;
        var route=goal!=null ? ToNeighbor(active,player,active.GetEntityPosition(player),active.GetEntityPosition(goal)) : null;
        return new {label, state.WorldSeed, tick=state.TurnManager.TickCount, zone=active.ZoneID, hp=player.GetStatValue("Hitpoints"),
          drams=TradeSystem.GetDrams(player), at=At(active,player), recipient=recipient.ID, buyer=recipient.GetDisplayName(), buyerAt=At(town,recipient),
          request.Accepted, request.Completed, cargoId, fieldCargo=cargo!=null, cargoAt=At(field,cargo),
          cargoInPack=pack.Any(e=>e.ID==cargoId),
          carried=pack.Where(e=>e.BlueprintName is "FireClay" or "SilverSand" or "LiquidFlask").Select(e=>new {e.BlueprintName,e.ID,units=Units(e)}).ToArray(),
          shop=stock.Where(e=>e.BlueprintName=="SilverSand").Select(e=>new {e.ID,units=Units(e),price=TradeSystem.GetBuyPrice(e,TradeSystem.GetTradePerformance(player),recipient,1)}).ToArray(),
          notes=RegionalSituationNotes.Read(player), route };
    }
    public static void Prepare()
    {
        var state=SaveGameService.LoadState(Path.Combine(Original,"Quick.sav.gz"),Factory());
        var town=state.ZoneManager.ActiveZone;
        var player=state.Player;
        var recipient=town.GetReadOnlyEntities().Single(e=>e.GetPart<RegionalRequestPart>()?.DefinitionId==Request);
        var original=At(town,player);
        Require(town.ZoneID==Town && town.GetEntityPosition(recipient)==(36,4) && original.SequenceEqual(new[]{39,11}), "Wrong Wellmeet checkpoint");
        Require(town.MoveEntity(player,35,5), "Cannot stand on the observed court approach");
        var enemies=town.GetReadOnlyEntities().Where(e => e.HasTag("Creature") && FactionManager.IsHostile(e,player)
            && town.GetEntityCell(e) is Cell c && Math.Abs(c.X-35)+Math.Abs(c.Y-5)<=14).ToArray();
        var removed=enemies.Select(e=>new {e.ID,e.BlueprintName,at=At(town,e)}).ToArray();
        foreach (var enemy in enemies)
        {
            Require(town.RemoveEntity(enemy),"Nearby enemy removal failed");
            state.TurnManager.RemoveEntity(enemy);
        }
        string slot=Path.Combine(Run,"fixture",Game);
        Directory.CreateDirectory(slot);
        File.Copy(Path.Combine(Original,"Quick.json"),Path.Combine(slot,"Quick.json"));
        using (var file=File.Create(Path.Combine(slot,"Quick.sav.gz")))
        using (var gzip=new GZipStream(file,CompressionMode.Compress)) state.Save(new SaveWriter(gzip));
        foreach (var name in new[]{"Quick.json","Quick.sav.gz"}) File.Copy(Path.Combine(slot,name),Path.Combine(slot,name+".bak"));
        File.WriteAllText(Path.Combine(Run,"setup.json"),JsonConvert.SerializeObject(new {original, start=At(town,player), removed, source=Original},Formatting.Indented));
    }

    public static void Probe()
    {
        var factory=Factory();
        var rows=new List<object> { Inspect(factory,"original",Original) };
        foreach (var directory in Directory.GetDirectories(Run))
        {
            string slot=Path.Combine(directory,Game);
            if (File.Exists(Path.Combine(slot,"Quick.sav.gz"))) rows.Add(Inspect(factory,Path.GetFileName(directory),slot));
        }
        File.WriteAllText(Path.Combine(Run,"probe.json"),JsonConvert.SerializeObject(rows,Formatting.Indented));
    }
}
