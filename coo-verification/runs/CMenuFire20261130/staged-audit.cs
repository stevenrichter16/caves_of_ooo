using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexCMenuFireAudit
{
    const string Root = "/Users/steven/coo-verification/runs/";
    const string Work = Root + "CMenuFire20261130/";
    const string Source = Root + "BurningCartCooking20261127/archives/LitBeforeCook/";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";

    static EntityFactory Factory()
    {
        if (!Application.isBatchMode || !Application.dataPath.EndsWith("mac-82f5cc2df-20261127/Assets"))
            throw new InvalidOperationException("Wrong editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        LiquidRegistry.InitializeFromJsonSources(Resources.LoadAll<TextAsset>("Content/Data/LiquidDefinitions").Select(asset => asset.text));
        return factory;
    }

    public static void Prepare()
    {
        var factory = Factory();
        var directory = Path.Combine(Source, Game);
        var game = SaveGameService.LoadState(Path.Combine(directory, "Quick.sav.gz"), factory);
        var zone = game.ZoneManager.ActiveZone;
        var player = game.Player;
        var pack = player.GetPart<InventoryPart>();
        var cart = zone.GetReadOnlyEntities().Single(e => e.ID == "12336");
        var flask = pack.Objects.Single(e => e.ID == "9873");
        if (zone.ZoneID != "Overworld.10.11.0" || game.TurnManager.TickCount != 2510
            || zone.GetEntityPosition(player) != (61, 2) || zone.GetEntityPosition(cart) != (62, 2)
            || cart.GetEffect<BurningEffect>()?.Duration != 2 || flask.GetPart<LiquidVesselPart>().LiquidId != "water")
            throw new InvalidOperationException("Unexpected earned fire checkpoint.");
        var clay = factory.CreateEntity("FireClay");
        if (!pack.AddObject(clay)) throw new InvalidOperationException("The controlled clay could not be carried.");
        var folder = Path.Combine(Work, "fixture", Game);
        Directory.CreateDirectory(folder);
        File.Copy(Path.Combine(directory, "Quick.json"), Path.Combine(folder, "Quick.json"));
        using (var file = File.Create(Path.Combine(folder, "Quick.sav.gz")))
        using (var gzip = new GZipStream(file, CompressionMode.Compress))
            game.Save(new SaveWriter(gzip));
        File.WriteAllText(Work + "native-setup.json", JsonConvert.SerializeObject(new {
            fixture = new { aim = "Right", steps = Array.Empty<string>(), clay = clay.ID, flask = flask.ID,
                cart = cart.ID, water = flask.GetPart<LiquidVesselPart>().Volume }
        }, Formatting.Indented));
    }

    public static void Verify()
    {
        var factory = Factory();
        var records = new[] { "fixture", "browsed", "quenched", "continued" }.Select(label =>
        {
            var path = Path.Combine(Work, label, Game, "Quick.sav.gz");
            var game = SaveGameService.LoadState(path, factory);
            var zone = game.ZoneManager.ActiveZone;
            var player = game.Player;
            var pack = player.GetPart<InventoryPart>();
            var cart = zone.GetReadOnlyEntities().Single(e => e.ID == "12336");
            var flask = pack.Objects.Single(e => e.ID == "9873");
            return new { label, tick = game.TurnManager.TickCount, hp = player.GetStatValue("Hitpoints"),
                structuralHp = cart.GetPart<DestructiblePart>().HP, flame = cart.GetEffect<BurningEffect>()?.Duration ?? 0,
                water = flask.GetPart<LiquidVesselPart>().Volume, wet = cart.HasEffect<WetEffect>(),
                clay = pack.Objects.Where(e => e.BlueprintName == "FireClay").Select(e => new { e.ID, units = e.GetPart<StackerPart>()?.StackCount ?? 1 }).ToArray(),
                raw = pack.Objects.Any(e => e.ID == "9881") };
        }).ToArray();
        File.WriteAllText(Work + "saved-graph.json", JsonConvert.SerializeObject(records, Formatting.Indented));
    }
}
