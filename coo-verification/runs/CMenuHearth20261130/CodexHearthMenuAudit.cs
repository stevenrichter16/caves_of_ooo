using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexHearthMenuAudit
{
    const string Work = "/Users/steven/coo-verification/runs/CMenuHearth20261130";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";
    static string Slot(string label) => Path.Combine(Work, label, Game);
    static EntityFactory Factory()
    {
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        return factory;
    }
    static Entity Hearth(Zone zone) => zone.GetReadOnlyEntities().Single(entity => entity.ID == "9886" && entity.BlueprintName == "CampHearth");
    static GameSessionState Read(EntityFactory factory, string label) => SaveGameService.LoadState(Path.Combine(Slot(label), "Quick.sav.gz"), factory);
    static void Write(string filename, object value) => File.WriteAllText(Path.Combine(Work, filename), JsonConvert.SerializeObject(value, Formatting.Indented));
    public static void Prepare()
    {
        var factory = Factory();
        var game = Read(factory, "earned");
        var zone = game.ZoneManager.ActiveZone;
        var hearth = Hearth(zone);
        var owner = game.Player;
        var pack = owner.GetPart<InventoryPart>();
        if (game.TurnManager.TickCount != 4280 || hearth.GetPart<FuelPart>().FuelMass != 9.75f || !pack.Objects.Any(item => item.BlueprintName == "Emberwheat"))
            throw new InvalidOperationException("Unexpected retained trial.");
        var source = zone.GetEntityPosition(hearth);
        var traveler = zone.GetEntityPosition(owner);
        string aim = (source.x - traveler.x, source.y - traveler.y) switch
        {
            (0, -1) => "Up", (0, 1) => "Down",
            (-1, 0) => "Left", (1, 0) => "Right",
            (-1, -1) => "Keypad7", (1, -1) => "Keypad9",
            (-1, 1) => "Keypad1", (1, 1) => "Keypad3",
            _ => throw new InvalidOperationException("Traveler is not beside the hearth.")
        };
        Entity Add(string blueprint)
        {
            var item = factory.CreateEntity(blueprint);
            if (item == null || !pack.AddObject(item)) throw new InvalidOperationException("Cannot carry " + blueprint);
            return item;
        }
        var timber = Add("SalvagedTimber");
        timber.GetPart<StackerPart>().StackCount = 3;
        var flask = Add("LiquidFlask");
        var liquid = flask.GetPart<LiquidVesselPart>();
        liquid.LiquidId = "oil";
        liquid.Volume = 4;
        var meat = Add("RawMeat");
        var cloak = Add("Cloak");
        var dagger = Add("Dagger");
        if (!cloak.ApplyEffect(new WetEffect(.75f)) || !dagger.ApplyEffect(new WetEffect(.75f)))
            throw new InvalidOperationException("Wet gear did not apply.");
        if (Directory.Exists(Slot("controlled"))) throw new InvalidOperationException("A controlled fork already exists.");
        Directory.CreateDirectory(Slot("controlled"));
        File.Copy(Path.Combine(Slot("earned"), "Quick.json"), Path.Combine(Slot("controlled"), "Quick.json"));
        using (var file = File.Create(Path.Combine(Slot("controlled"), "Quick.sav.gz")))
        using (var compressed = new GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
            game.Save(new SaveWriter(compressed));
        Write("native-setup.json", new { aim, steps = Array.Empty<string>(), hearth = hearth.ID, timber = timber.ID, flask = flask.ID, meat = meat.ID, cloak = cloak.ID, dagger = dagger.ID, traveler, source });
    }

    public static void Audit()
    {
        var factory = Factory();
        var labels = new[] { "earned", "controlled", "browsed", "fueled", "dried", "cooked", "continued" };
        Write("save-graph.json", labels.Where(label => Directory.Exists(Slot(label))).Select(label =>
        {
            var game = Read(factory, label);
            var owner = game.Player;
            var pack = owner.GetPart<InventoryPart>();
            var hearth = Hearth(game.ZoneManager.ActiveZone);
            return new
            {
                label, tick = game.TurnManager.TickCount,
                fuel = hearth.GetPart<FuelPart>().FuelMass,
                heat = hearth.GetPart<ThermalPart>().Temperature,
                gear = pack.Objects.Where(item => item.BlueprintName is "Cloak" or "Dagger").Select(item => new { item.ID, item.BlueprintName, moisture = item.GetEffect<WetEffect>()?.Moisture }).ToArray(),
                inputs = pack.Objects.Where(item => item.BlueprintName is "SalvagedTimber" or "LiquidFlask" or "Emberwheat" or "RawMeat" or "ToastedEmberwheat" or "CookedMeat").Select(item => new { item.ID, item.BlueprintName, count = item.GetPart<StackerPart>()?.StackCount ?? 1, liquid = item.GetPart<LiquidVesselPart>()?.LiquidId, volume = item.GetPart<LiquidVesselPart>()?.Volume }).ToArray()
            };
        }).ToArray());
    }
}
