using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexWellmeetBallastVerify
{
    private const string Work = "/Users/steven/coo-verification/runs/WellmeetBallast20261130";
    private const string Game = "c6079358f8fc4e4d83fd8416612932e3";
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

    public static void Audit()
    {
        var factory = Factory();
        var records = new List<object>();
        foreach (var label in new[] { "arrived", "at-scales", "before-trade", "patched", "near-market", "working-trade", "continued" })
        {
            if (!File.Exists(Path.Combine(Slot(label), "Quick.sav.gz"))) continue;
            var game = Read(factory, label);
            game.ZoneManager.SetTurnProvider(() => game.TurnManager.TickCount);
            typeof(SettlementManager).GetProperty("Current").SetValue(null, game.ZoneManager.SettlementManager);
            var zone = game.ZoneManager.ActiveZone;
            var player = game.Player;
            if (zone.ZoneID != Wellmeet) throw new InvalidOperationException("Wrong Wellmeet scene at " + label);
            var scales = Scales(zone);
            var site = game.ZoneManager.SettlementManager.GetSite(Wellmeet, "Scales");
            var pack = player.GetPart<InventoryPart>();
            var at = zone.GetEntityPosition(player);
            var market = zone.GetReadOnlyEntities().Where(item => item.HasPart<TraderPart>()
                && item.GetPart<InventoryPart>() != null && item.GetStatValue("Hitpoints") > 0).Select(item =>
            {
                var here = zone.GetEntityPosition(item);
                var landings = Directions.Select(direction =>
                    (point: (x: here.x - direction.x, y: here.y - direction.y), aim: direction.key))
                    .Where(landing => Safe(zone, player, landing.point))
                    .Select(landing => (landing.point, landing.aim, route: PathTo(zone, player, at, landing.point)))
                    .Where(landing => landing.route != null).OrderBy(landing => landing.route.Split(' ').Length).ToArray();
                var quote = landings.FirstOrDefault();
                var stock = item.GetPart<InventoryPart>().Objects.Where(ware => ware != null).Select(ware =>
                    new { ware.ID, ware.BlueprintName, count = ware.GetPart<StackerPart>()?.StackCount ?? 1 }).ToArray();
                return new { item.ID, name = item.GetDisplayName(), x = here.x, y = here.y,
                    aim = quote.aim, moves = quote.route, stock, factor = PlaceConsequences.PriceModifier(item) };
            }).ToArray();
            records.Add(new {
                label, tick = game.TurnManager.TickCount, x = at.x, y = at.y, hp = player.GetStatValue("Hitpoints"), scales = scales.ID,
                stage = site.Stage.ToString(), method = site.ResolvedByMethod.ToString(),
                resolved = site.ResolvedAtTurn, expires = site.RelapseAtTurn,
                reported = game.ZoneManager.SettlementManager.HasExistingCondition(zone.ZoneID, "Wellmeet.ScalesTrue"),
                stocks = pack.Objects.Where(i => i.BlueprintName is "SilverSand" or "CoarseGrit" or "HandSieve" or "LiquidFlask")
                    .Select(i => new { i.ID, i.BlueprintName, count = i.GetPart<StackerPart>()?.StackCount ?? 1 }).ToArray(),
                market
            });
        }
        File.WriteAllText(Path.Combine(Work, "native-market.json"), JsonConvert.SerializeObject(records, Formatting.Indented));
    }
}
