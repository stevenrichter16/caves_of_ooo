using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexFireCategoryAudit
{
    const string Root = "/Users/steven/coo-verification/runs/FireCategoryAudit20261201";
    const string Game = "c864550dcaa84202befdb13ec862055d";
    const string Original = "/Users/steven/coo-verification/runs/RecipeRequirements20261130/mac-prepared-bed";
    const int X = 41, Y = 13;
    static string Slot(string label) => Path.Combine(Root, label, Game);

    static EntityFactory Factory()
    {
        if (Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets" || !Application.isBatchMode)
            throw new InvalidOperationException("Use the isolated verification editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        return factory;
    }

    public static void BuildAndPrepare()
    {
        var factory = Factory();
        var source = Path.Combine(Original, Game);
        var state = SaveGameService.LoadState(Path.Combine(source, "Quick.sav.gz"), factory);
        var zone = state.ZoneManager.ActiveZone;
        var pack = state.Player.GetPart<InventoryPart>();
        var cell = zone.GetCell(X, Y);
        if (zone.ZoneID != "Overworld.17.8.0" || zone.GetEntityPosition(state.Player) != (42, 12)
            || cell.Objects.Count != 1 || cell.Objects[0].BlueprintName != "Grass" || zone.TileState.Get(X, Y) != null)
            throw new InvalidOperationException("The expected dry neighboring tile is unavailable.");
        if (!zone.AddEntity(factory.CreateEntity("Bush"), X, Y)) throw new InvalidOperationException("Cannot add the supplied bush.");
        foreach (var blueprint in new[] { "Torch", "FlintStriker" })
            if (!pack.AddObject(factory.CreateEntity(blueprint))) throw new InvalidOperationException("Cannot add " + blueprint);
        zone.TileState.WriteCoating(X, Y, "oil", 30);
        var candle = factory.CreateEntity("WickrushCandle");
        candle.GetPart<FuelPart>().FuelMass = 0.25f;
        candle.GetPart<ThermalPart>().Temperature = 450f;
        candle.GetPart<LightSourcePart>().Enabled = true;
        if (!zone.AddEntity(candle, 42, 13)) throw new InvalidOperationException("Cannot add the supplied candle.");
        var slot = Slot("matched-start");
        Directory.CreateDirectory(slot);
        File.Copy(Path.Combine(source, "Quick.json"), Path.Combine(slot, "Quick.json"));
        using (var file = File.Create(Path.Combine(slot, "Quick.sav.gz")))
        using (var stream = new GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
            state.Save(new SaveWriter(stream));
        CodexCandidateBuild.Run();
    }

    public static void Verify()
    {
        var factory = Factory();
        var states = Directory.GetDirectories(Root).Select(directory => Path.GetFileName(directory))
            .Where(label => File.Exists(Path.Combine(Slot(label), "Quick.sav.gz")))
            .OrderBy(label => label).Select(label => Snapshot(factory, label)).ToArray();
        File.WriteAllText(Path.Combine(Root, "native-outcomes.json"), JsonConvert.SerializeObject(states, Formatting.Indented));
    }

    static object Snapshot(EntityFactory factory, string label)
    {
        var state = SaveGameService.LoadState(Path.Combine(Slot(label), "Quick.sav.gz"), factory);
        var zone = state.ZoneManager.ActiveZone;
        var pack = state.Player.GetPart<InventoryPart>();
        var torch = pack.Objects.Single(e => e.BlueprintName == "Torch");
        var striker = pack.Objects.Single(e => e.BlueprintName == "FlintStriker");
        var bush = zone.GetCell(X, Y).Objects.SingleOrDefault(e => e.BlueprintName == "Bush");
        return new { label, turn = state.TurnManager.TickCount, hp = state.Player.GetStatValue("Hitpoints"),
            torch = torch.ID, fuel = torch.GetPart<FuelPart>().FuelMass,
            striker = striker.ID, strikes = striker.GetPart<FlintStrikerPart>().Strikes,
            bush = bush?.ID, bushBurning = bush?.HasEffect<BurningEffect>(),
            coating = zone.TileState.Get(X, Y)?.Coatings.Select(layer => new { layer.Id, layer.Turns }).ToArray(),
            residue = zone.TileState.Get(X, Y)?.Residues.Select(layer => new { layer.Id, layer.Turns }).ToArray() };
    }
}
