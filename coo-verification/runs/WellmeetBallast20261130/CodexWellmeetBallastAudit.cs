using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexWellmeetBallastAudit
{
    private const string Work = "/Users/steven/coo-verification/runs/WellmeetBallast20261130";
    private const string Game = "b343f331bf5d40a189c86e4aaba9aa47";
    private const string Wellmeet = "Overworld.8.16.0";
    private static readonly (int x, int y, string key)[] Directions = {
        (-1,0,"Left"),(1,0,"Right"),(0,-1,"Up"),(0,1,"Down"),(-1,-1,"Keypad7"),(1,-1,"Keypad9"),(-1,1,"Keypad1"),(1,1,"Keypad3")
    };

    private static EntityFactory Factory()
    {
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated batch project.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        return factory;
    }

    private static string Slot(string label) => Path.Combine(Work, label, Game);

    private static GameSessionState Read(EntityFactory factory, string label) =>
        SaveGameService.LoadState(Path.Combine(Slot(label), "Quick.sav.gz"), factory);

    private static bool Safe(Zone zone, Entity player, (int x, int y) point)
    {
        var cell = zone.GetCell(point.x, point.y);
        return cell != null && !cell.BlocksMovement(player)
            && cell.Occupants.All(item => item == player || !item.HasTag("Creature") && !item.HasPart<LiquidPoolPart>());
    }

    private static Entity Scales(Zone zone) => zone.GetReadOnlyEntities().Single(item => item.BlueprintName == "PanScales");

    private static string PathTo(Zone zone, Entity player, (int x,int y) start, (int x,int y) finish)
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
                if (previous.ContainsKey(next) || !Safe(zone, player, next)) continue;
                previous.Add(next, (point, direction.key));
                queue.Enqueue(next);
            }
        }
        return null;
    }

    public static void Prepare()
    {
        var factory = Factory();
        var game = Read(factory, "fixture");
        var zone = game.ZoneManager.ActiveZone;
        var player = game.Player;
        if (zone.ZoneID != Wellmeet || game.TurnManager.TickCount != 5290)
            throw new InvalidOperationException("Wrong retained Wellmeet checkpoint.");
        var scales = Scales(zone);
        var site = game.ZoneManager.SettlementManager.GetSite(Wellmeet, "Scales");
        if (site == null || site.Stage != RepairStage.Fouled)
            throw new InvalidOperationException("The original scales should still be low.");
        var pack = player.GetPart<InventoryPart>();
        foreach (var blueprint in new[] { "HandSieve", "DryClaySpoil", "SilverSand" })
        {
            if (pack.Objects.Any(item => item.BlueprintName == blueprint || item.BlueprintName == "CoarseGrit") ||
                !pack.AddObject(factory.CreateEntity(blueprint)))
                throw new InvalidOperationException("Wrong comparison inventory: " + blueprint);
        }
        var at = zone.GetEntityPosition(scales);
        var original = zone.GetEntityPosition(player);
        var landings = Directions.Select(direction =>
            (point: (x: at.x - direction.x, y: at.y - direction.y), aim: direction.key))
            .Where(landing => Safe(zone, player, landing.point))
            .Select(landing => (landing.point, landing.aim, route: PathTo(zone, player, original, landing.point)))
            .Where(landing => landing.route != null).OrderBy(landing => landing.route.Split(' ').Length).ToArray();
        if (landings.Length == 0) throw new InvalidOperationException("No ordinary route to the original scales.");
        var goal = landings[0];
        var merchants = zone.GetReadOnlyEntities().Where(item => item.BlueprintName == "Merchant"
            && item.GetPart<InventoryPart>() != null && item.GetStatValue("Hitpoints") > 0)
            .Select(item => new { item, spot = zone.GetEntityPosition(item), name = item.GetDisplayName() }).ToArray();
        if (Directory.Exists(Slot("prepared"))) throw new InvalidOperationException("Keep the previous controlled fork.");
        Directory.CreateDirectory(Slot("prepared"));
        File.Copy(Path.Combine(Slot("fixture"), "Quick.json"), Path.Combine(Slot("prepared"), "Quick.json"));
        using (var file = File.Create(Path.Combine(Slot("prepared"), "Quick.sav.gz")))
        using (var compressed = new GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
            game.Save(new SaveWriter(compressed));
        File.WriteAllText(Path.Combine(Work,"route-plan.json"),JsonConvert.SerializeObject(new {
            scales = scales.ID, x = at.x, y = at.y, startX = original.x, startY = original.y, aim = goal.aim,
            landingX = goal.point.x, landingY = goal.point.y, moves = goal.route, merchants = merchants.Select(m => new { m.name, x = m.spot.x, y = m.spot.y })
        },Formatting.Indented));
    }
}
