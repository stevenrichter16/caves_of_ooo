using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexTineFieldStakesAudit
{
    private const string Work = "/Users/steven/coo-verification/runs/TineFieldStakes20261130";
    private const string Game = "c864550dcaa84202befdb13ec862055d";
    private const string Tine = "Overworld.13.7.0";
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

    private static object Nearest(Zone zone, Entity player, Entity target, (int,int) start)
    {
        var at = zone.GetEntityPosition(target);
        var options = Directions.Select(direction =>
                (point: (x: at.x - direction.x, y: at.y - direction.y), aim: direction.key))
            .Where(option => Safe(zone, player, option.point))
            .Select(option => (option.point, option.aim, route: PathTo(zone, player, start, option.point)))
            .Where(option => option.route != null).OrderBy(option => option.route.Split(' ').Length).ToArray();
        if (options.Length == 0) return null;
        var goal = options[0];
        return new { target.ID, target.BlueprintName, sourceX = at.x, sourceY = at.y,
            x = goal.point.x, y = goal.point.y, goal.aim, moves = goal.route, steps = goal.route == "" ? 0 : goal.route.Split(' ').Length };
    }

    public static void PrepareAndBuild()
    {
        Audit();
        CodexCandidateBuild.Run();
    }

    public static void Audit()
    {
        var factory = Factory(); var records = new List<object>();
        object initial = null;
        foreach (var label in new[] { "earned", "extra-timber", "shaped", "tine-arrival", "at-weir", "browsed", "repaired", "stocked", "continued" })
        {
            if (!File.Exists(Path.Combine(Slot(label),"Quick.sav.gz"))) continue;
            var game = Read(factory, label);
            typeof(SettlementManager).GetProperty("Current").SetValue(null, game.ZoneManager.SettlementManager);
            game.ZoneManager.SetTurnProvider(() => game.TurnManager.TickCount);
            var zone = game.ZoneManager.ActiveZone;
            var player = game.Player;
            var at = zone.GetEntityPosition(player);
            var pack = player.GetPart<InventoryPart>();
            var tine = game.ZoneManager.CachedZones.TryGetValue(Tine, out var found) ? found : null;
            var weir = tine?.GetReadOnlyEntities().SingleOrDefault(e => e.BlueprintName == "FishingWeir");
            var site = weir == null ? null : game.ZoneManager.SettlementManager.GetSite(Tine, "Weir");
            var merchants = tine?.GetReadOnlyEntities().Where(e => e.BlueprintName == "Merchant").Select(e =>
            {
                var p = tine.GetEntityPosition(e);
                var lot = e.GetPart<InventoryPart>()?.Objects.Where(x => x.BlueprintName == "LakePerch")
                    .Select(x => new { x.ID, count = x.GetPart<StackerPart>()?.StackCount ?? 1 }).ToArray();
                return new {e.ID, e.BlueprintName, name = e.GetDisplayName(), x = p.x, y = p.y, lot };
            }).ToArray();
            records.Add(new {
                label, tick = game.TurnManager.TickCount, zone = zone.ZoneID, x = at.x, y = at.y, hp = player.GetStatValue("Hitpoints"),
                pack = pack.Objects.Where(e => e.BlueprintName is "SalvagedTimber" or "FieldHaftComponent" or "OakHaftComponent"
                        or "Hatchet" or "LakePerch").Select(e => new {e.ID, e.BlueprintName, count = e.GetPart<StackerPart>()?.StackCount ?? 1}).ToArray(),
                weir = weir?.ID, weirFlavor = weir?.GetPart<ExaminablePart>()?.GetDescriptionText(), stage = site?.Stage.ToString(), method = site?.ResolvedByMethod.ToString(), merchants
            });
            if (label == "earned")
            {
                var trees = zone.GetReadOnlyEntities()
                    .Where(e => e.BlueprintName == "DeadTree" && e.GetPart<PhysicsPart>()?.Solid == true)
                    .Where(e => Math.Abs(zone.GetEntityPosition(e).x - at.x) + Math.Abs(zone.GetEntityPosition(e).y - at.y) < 20)
                    .Select(e => Nearest(zone, player, e, at)).Where(e => e != null).ToArray();
                initial = new { x = at.x, y = at.y, trees, weir = weir == null ? null : Nearest(tine, player, weir, (39,11)) };
            }
            if (label is "at-weir" or "stocked")
            {
                var candidates = zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "Merchant").ToArray();
                var routes = new[] { at, (x: 39, y: 11) }.Select(start => new {
                    start, merchants = candidates.Select(e => Nearest(zone, player, e, start)).Where(e => e != null).ToArray()
                }).ToArray();
                File.WriteAllText(Path.Combine(Work, label + "-merchant-routes.json"),JsonConvert.SerializeObject(routes, Formatting.Indented));
            }
            if (label == "tine-arrival" && weir != null && zone == tine)
            {
                var route = Nearest(zone, player, weir, at);
                File.WriteAllText(Path.Combine(Work,"actual-tine-route.json"),JsonConvert.SerializeObject(route, Formatting.Indented));
            }
        }
        File.WriteAllText(Path.Combine(Work,"saved-graph.json"),JsonConvert.SerializeObject(records, Formatting.Indented));
        File.WriteAllText(Path.Combine(Work,"source-route.json"),JsonConvert.SerializeObject(initial, Formatting.Indented));
    }
}
