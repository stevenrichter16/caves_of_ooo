using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

public static class CodexSeepOilAudit
{
    const string Root = "/Users/steven/coo-verification/runs/StumpShoreChoice20261201/";
    const string Game = "50e670c30b6d48feb82756df64bd1cbc";
    static string Slot(string name) => Path.Combine(Root, name, Game);

    static EntityFactory Factory()
    {
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated batch worktree.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        TraderPart.Factory = factory;
        LootTableRegistry.Initialize(Resources.Load<TextAsset>("Content/Data/Loot/LootTables").text);
        LiquidRegistry.InitializeFromJsonSources(Resources.LoadAll<TextAsset>("Content/Data/LiquidDefinitions").Select(asset => asset.text));
        return factory;
    }

    public static void Prepare()
    {
        var factory = Factory();
        foreach (var (label, amount) in new[] { ("seep-equipped-95", 95), ("seep-last-measure", 1) })
        {
            var original = Slot("tar-unprepared");
            var state = SaveGameService.LoadState(Path.Combine(original, "Quick.sav.gz"), factory);
            var zone = state.ZoneManager.ActiveZone;
            var pack = state.Player.GetPart<InventoryPart>();
            var site = zone.GetReadOnlyEntities().Single(e => e.ID == "65081" && e.BlueprintName == "TarSeep");
            if (zone.ZoneID != "Overworld.4.5.0" || zone.GetEntityPosition(state.Player) != (15, 11)
                || state.TurnManager.TickCount != 8040 || zone.GetEntityPosition(site) != (16, 12) || site.GetPart<LiquidPoolPart>().Volume != 95
                || pack.Objects.Any(item => item.BlueprintName is "LiquidFlask" or "Torch")) throw new InvalidOperationException("Wrong earned checkpoint");
            var flask = factory.CreateEntity("LiquidFlask");
            var torch = factory.CreateEntity("Torch");
            torch.GetPart<FuelPart>().FuelMass = 42;
            if (!pack.AddObject(flask) || !pack.AddObject(torch)) throw new InvalidOperationException("Couldn't supply tools");
            site.GetPart<LiquidPoolPart>().Volume = amount;

            var folder = Slot(label);
            Directory.CreateDirectory(folder);
            File.Copy(Path.Combine(original, "Quick.json"), Path.Combine(folder, "Quick.json"));
            using (var file = File.Create(Path.Combine(folder, "Quick.sav.gz")))
            using (var gzip = new GZipStream(file, CompressionMode.Compress))
                state.Save(new SaveWriter(gzip));
            File.WriteAllText(Path.Combine(Root, label + "-fixture.json"), JsonConvert.SerializeObject(new { flask.ID, torch = torch.ID, amount, fuel = 42 }, Formatting.Indented));
        }
    }

    public static void Inspect()
    {
        var factory = Factory();
        var rows = new[] { "tar-unprepared", "seep-equipped-95", "seep-last-measure", "seep-drawn", "seep-ready-refill", "seep-refueled", "seep-continue", "seep-drained", "seep-drained-continue" }
            .Where(label => File.Exists(Path.Combine(Slot(label), "Quick.sav.gz"))).Select(label =>
            {
                var state = SaveGameService.LoadState(Path.Combine(Slot(label), "Quick.sav.gz"), factory);
                var zone = state.ZoneManager.ActiveZone;
                var site = zone.GetReadOnlyEntities().Single(e => e.ID == "65081");
                var pack = state.Player.GetPart<InventoryPart>();
                var flask = pack.Objects.FirstOrDefault(e => e.BlueprintName == "LiquidFlask");
                var torch = pack.Objects.FirstOrDefault(e => e.BlueprintName == "Torch");
                var tile = zone.TileState.Get(16, 12);
                var pos = zone.GetEntityPosition(state.Player);
                return new { label, tick = state.TurnManager.TickCount, at = new { pos.x, pos.y }, hp = state.Player.GetStatValue("Hitpoints"),
                    site.ID, stock = site.GetPart<LiquidPoolPart>().Volume, poolFilm = tile?.Coatings.Select(layer => new { layer.Id, layer.Turns }),
                    flask = flask?.ID, volume = flask?.GetPart<LiquidVesselPart>()?.Volume, liquid = flask?.GetPart<LiquidVesselPart>()?.LiquidId,
                    light = torch?.ID, fuel = torch?.GetPart<FuelPart>()?.FuelMass,
                    flame = torch?.GetPart<TorchLightPart>()?.ControlledFlameActive, enabled = torch?.GetPart<LightSourcePart>()?.Enabled };
            }).ToArray();
        File.WriteAllText(Path.Combine(Root, "native-observations.json"), JsonConvert.SerializeObject(rows, Formatting.Indented));
    }
}
