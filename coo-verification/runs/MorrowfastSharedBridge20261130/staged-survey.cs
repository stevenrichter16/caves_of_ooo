using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexWestBankSurvey
{
    public static void Analyze()
    {
        const string expected = "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets";
        if (!Application.isBatchMode || Application.dataPath != expected)
            throw new InvalidOperationException("Use the dedicated verification project.");
        const string initial = "/Users/steven/coo-verification/runs/SecondBowlCampBox20261130/fixture/50e670c30b6d48feb82756df64bd1cbc/Quick.sav.gz";
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var game = SaveGameService.LoadState(initial, factory);
        var zone = game.ZoneManager.ActiveZone;
        var buyer = MorrowfastSceneRuntime.FindOwner(zone, "southern-food-vendor");
        var carrier = buyer.GetPart<MerchantPickupPart>().Worker;
        var player = game.Player;
        var box = player.GetPart<InventoryPart>().Objects.Single(e => e.BlueprintName == "CampBox");
        var spec = PackableFixtureRegistry.Get(CampKinds.Box).Spec;
        var route = typeof(LocalPorterPart).GetMethod("RouteToCell", BindingFlags.Static | BindingFlags.NonPublic);
        var exact = typeof(LocalPorterPart).GetMethod("RouteToExactCell", BindingFlags.Static | BindingFlags.NonPublic);
        var physics = box.GetPart<PhysicsPart>();
        player.GetPart<InventoryPart>().RemoveObject(box);
        var entries = new List<object>();
        string[] Crossing(List<Cell> path) => path == null ? null
            : path.Where(c => c.X is >= 23 and <= 25 && c.Y is 13 or 14).Select(c => $"{c.X},{c.Y}").ToArray();
        for (int x = 18; x <= 22; x++)
            for (int y = 10; y <= 18; y++)
            {
                var cell = zone.GetCell(x, y);
                var availability = PlacementCheck.Evaluate(game.ZoneManager, zone, x, y, spec, box);
                if (availability.Reasons.Any(reason => reason != "poi-zone")) continue;
                physics.Solid = true;
                if (!zone.AddEntity(box, x, y)) throw new Exception("Could not stage occupancy.");
                try
                {
                    var there = (List<Cell>)route.Invoke(null, new object[] { carrier, cell, zone, null, null, 32 });
                    var defaultLanding = there?.LastOrDefault();
                    var choices = new List<object>();
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            if (dx == 0 && dy == 0) continue;
                            var landing = zone.GetCell(x + dx, y + dy);
                            var walk = (List<Cell>)exact.Invoke(null, new object[] { carrier, landing, zone, 32, null });
                            if (walk == null) continue;
                            var home = (List<Cell>)route.Invoke(null, new object[] { carrier, zone.GetEntityCell(buyer), zone, null, landing, 64 });
                            if (home == null) continue;
                            choices.Add(new { landing = new { landing.X, landing.Y }, outSteps = walk.Count, backSteps = home.Count,
                                @default = landing == defaultLanding, deck = Crossing(home) });
                        }
                    entries.Add(new { x, y, choices });
                }
                finally { zone.RemoveEntity(box); }
            }

        var result = new { tick = game.TurnManager.TickCount, zone.ZoneID,
            player = zone.GetEntityPosition(player).ToString(), buyer = zone.GetEntityPosition(buyer).ToString(),
            carrier = zone.GetEntityPosition(carrier).ToString(), entries };
        File.WriteAllText("/Users/steven/coo-verification/runs/MorrowfastSharedBridge20261130/west-bank-survey.json",
            JsonConvert.SerializeObject(result, Formatting.Indented));
    }
}
