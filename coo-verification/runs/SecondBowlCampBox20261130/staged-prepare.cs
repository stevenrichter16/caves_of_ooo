using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexSecondBowlCampBoxAudit
{
    const string Work = "/Users/steven/coo-verification/runs/SecondBowlCampBox20261130";
    const string Game = "50e670c30b6d48feb82756df64bd1cbc";
    static string Slot(string label) => Path.Combine(Work, label, Game);
    public static void Prepare()
    {
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var game = SaveGameService.LoadState(Path.Combine(Slot("earned"), "Quick.sav.gz"), factory);
        var zone = game.ZoneManager.ActiveZone;
        var pack = game.Player.GetPart<InventoryPart>();
        var buyer = MorrowfastSceneRuntime.FindOwner(zone, "southern-food-vendor");
        var worker = buyer?.GetPart<MerchantPickupPart>()?.Worker;
        if (worker == null || !pack.Objects.Any(item => item.ID == "71588" && item.BlueprintName == "LakePerch"))
            throw new InvalidOperationException("Expected the ordinary fish and existing counter.");
        var box = factory.CreateEntity("CampBox");
        var spec = PackableFixtureRegistry.Get(CampKinds.Box).Spec;
        var route = typeof(LocalPorterPart).GetMethod("RouteToCell", BindingFlags.Static | BindingFlags.NonPublic);
        var candidate = new[] { (26,17), (27,17), (21,14), (21,15), (22,15), (22,16), (28,17) };
        var squares = candidate.Select(at =>
        {
            var cell = zone.GetCell(at.Item1, at.Item2);
            var placement = PlacementCheck.Evaluate(game.ZoneManager, zone, cell.X, cell.Y, spec, box);
            List<Cell> there = (List<Cell>)route.Invoke(null, new object[] { worker, cell, zone, null, null });
            Cell landing = there?.LastOrDefault() ?? zone.GetEntityCell(worker);
            List<Cell> home = (List<Cell>)route.Invoke(null, new object[] { worker, zone.GetEntityCell(buyer), zone, null, landing });
            return new { cell.X, cell.Y, placement.Reasons, there = there?.Count, home = home?.Count, landing = new { landing.X, landing.Y } };
        }).ToArray();
        if (!pack.AddObject(box)) throw new InvalidOperationException("Could not carry the supplied empty kit.");
        Directory.CreateDirectory(Slot("fixture"));
        File.Copy(Path.Combine(Slot("earned"), "Quick.json"), Path.Combine(Slot("fixture"), "Quick.json"));
        using (var file = File.Create(Path.Combine(Slot("fixture"), "Quick.sav.gz")))
        using (var compressed = new GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
            game.Save(new SaveWriter(compressed));
        File.WriteAllText(Path.Combine(Work, "setup.json"), JsonConvert.SerializeObject(new {
            zone = zone.ZoneID, tick = game.TurnManager.TickCount, actor = zone.GetEntityPosition(game.Player),
            day = TradeSystem.GetDrams(game.Player), box = box.ID, buyer = zone.GetEntityPosition(buyer),
            worker = zone.GetEntityPosition(worker), squares
        }, Formatting.Indented));
    }
}
