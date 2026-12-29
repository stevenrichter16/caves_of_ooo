using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

public static class CodexStumpShoreScout
{
    const string Parent = "/Users/steven/coo-verification/runs/";
    static readonly string[] Seeds = {
        "StumpSprayLedge20261127/archives/FilledAtDryShore/c6079358f8fc4e4d83fd8416612932e3/Quick.sav.gz",
        "StumpPithGround20261128/archives/Harvested/50e670c30b6d48feb82756df64bd1cbc/Quick.sav.gz",
        "SecureStumpPlay20261128/archives/BoxAt8460/50e670c30b6d48feb82756df64bd1cbc/Quick.sav.gz",
        "SecondBowlPerchSale20261130/caught/50e670c30b6d48feb82756df64bd1cbc/Quick.sav.gz",
        "StumpShoreChoice20261201/equipped-foothill/c6079358f8fc4e4d83fd8416612932e3/Quick.sav.gz",
    };
    static readonly (int dx, int dy, string key)[] Steps = { (1, 0, "Right"), (-1, 0, "Left"), (0, -1, "Up"), (0, 1, "Down") };

    public static void Read()
    {
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated batch worktree.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        TraderPart.Factory = factory;
        LootTableRegistry.Initialize(Resources.Load<TextAsset>("Content/Data/Loot/LootTables").text);
        LiquidRegistry.InitializeFromJsonSources(Resources.LoadAll<TextAsset>("Content/Data/LiquidDefinitions").Select(asset => asset.text));

        var rows = Seeds.Select(relative =>
        {
            var state = SaveGameService.LoadState(Parent + relative, factory);
            var zone = state.ZoneManager.ActiveZone;
            var position = zone.GetEntityPosition(state.Player);
            var wet = zone.GetReadOnlyEntities().Where(e => e.HasTag("FishWater") || e.HasPart<FishTrapPart>() || e.BlueprintName == "TarSeep")
                .Select(e =>
                {
                    var cell = zone.GetEntityCell(e);
                    return new { e.ID, e.BlueprintName, cell.X, cell.Y, cell.Explored, cell.IsVisible,
                        liquid = e.GetPart<LiquidPoolPart>()?.LiquidId, amount = e.GetPart<LiquidPoolPart>()?.Volume };
                }).ToArray();
            var slippery = Enumerable.Range(0, Zone.Height).SelectMany(y => Enumerable.Range(0, Zone.Width).Select(x => zone.GetCell(x, y)))
                .Select(cell => new { cell, liquid = LiquidSlipSystem.FindSlipperyLiquid(zone, cell) })
                .Where(item => item.liquid != null).Select(item => new { item.cell.X, item.cell.Y, item.cell.Explored, item.cell.IsVisible,
                    item.liquid.Id, objects = item.cell.Occupants.Select(e => e.BlueprintName),
                    nearestFishWaterSteps = wet.Where(e => e.liquid == "water").Select(e => Math.Max(Math.Abs(e.X - item.cell.X), Math.Abs(e.Y - item.cell.Y))).DefaultIfEmpty(-1).Min() });
            var inventory = state.Player.GetPart<InventoryPart>().Objects.Select(e => new { e.ID, e.BlueprintName,
                liquid = e.GetPart<LiquidVesselPart>()?.LiquidId, amount = e.GetPart<LiquidVesselPart>()?.Volume,
                fuel = e.GetPart<FuelPart>()?.FuelMass, count = e.GetPart<StackerPart>()?.StackCount });
            var routes = Routes(zone, state.Player, position, keepExplored: !relative.StartsWith("StumpShoreChoice20261201"));
            var oilApproaches = wet.Where(o => o.BlueprintName == "TarSeep").Select(o => new { o.ID, o.X, o.Y,
                approaches = routes.Where(p => Math.Max(Math.Abs(p.Key.x - o.X), Math.Abs(p.Key.y - o.Y)) == 1)
                    .OrderBy(p => p.Value.Count(c => c == ' ')).Select(p => new { p.Key.x, p.Key.y, steps = p.Value }).Take(4) });
            return new { relative, zone.ZoneID, player = new { position.x, position.y }, wet, slippery, inventory, oilApproaches };
        }).ToArray();
        File.WriteAllText(Parent + "StumpShoreChoice20261201/shore-scout.json", JsonConvert.SerializeObject(rows, Formatting.Indented));
    }

    static Dictionary<(int x, int y), string> Routes(Zone zone, Entity player, (int x, int y) position, bool keepExplored)
    {
        var routes = new Dictionary<(int x, int y), string> { [position] = "" };
        var queue = new Queue<(int x, int y)>();
        queue.Enqueue(position);
        while (queue.Count > 0)
        {
            var at = queue.Dequeue();
            foreach (var step in Steps)
            {
                var next = (x: at.x + step.dx, y: at.y + step.dy);
                var cell = zone.GetCell(next.x, next.y);
                var tile = zone.TileState.Get(next.x, next.y);
                if (routes.ContainsKey(next) || cell == null || (keepExplored && !cell.Explored) || cell.BlocksMovement(player)
                    || cell.Occupants.Any(e => e.HasTag("Creature") || e.HasPart<LiquidPoolPart>())
                    || tile?.Coatings.Count > 0 || tile?.CloudTurns > 0 || tile?.Heat > 0) continue;
                routes[next] = (routes[at] + " " + step.key).TrimStart();
                queue.Enqueue(next);
            }
        }
        return routes;
    }
}
