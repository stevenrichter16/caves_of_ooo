using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

internal static class CodexGroundDistilAudit
{
    const string Runs = "/Users/steven/coo-verification/runs/";
    const string Work = Runs + "CMenuGroundDistil20261130/";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";

    static EntityFactory Factory()
    {
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        HarvestablePart.Factory = MaterialReactionResolver.Factory = AlchemyStillPart.Factory = factory;
        LiquidRegistry.InitializeFromJsonSources(Resources.LoadAll<TextAsset>("Content/Data/LiquidDefinitions").Select(asset => asset.text));
        return factory;
    }

    static void Check(bool yes, string message)
    {
        if (!yes) throw new InvalidOperationException(message);
    }

    public static void PrepareAndBuild()
    {
        Prepare();
        CodexCandidateBuild.Run();
    }

    public static void Prepare()
    {
        var factory = Factory();
        var original = Path.Combine(Runs, "CMenuChoices20261130/still", Game);
        var state = SaveGameService.LoadState(Path.Combine(original, "Quick.sav.gz"), factory);
        var zone = state.ZoneManager.ActiveZone;
        var actor = state.Player;
        var pack = actor.GetPart<InventoryPart>();
        var (x, y) = zone.GetEntityPosition(actor);
        var stillCell = zone.GetCell(x, y + 1);
        var still = stillCell.Occupants.Single(e => e.BlueprintName == "CampStill");
        var input = pack.Objects.Single(item => item.GetPart<LiquidVesselPart>() is { LiquidId: "brine", Volume: 12 });
        var receiver = factory.CreateEntity("LiquidFlask");
        Check(pack.AddObject(receiver), "Cannot carry the empty receiver");
        var supplied = new[] { "HushStrip", "KnotflaxCord", "FrogOil", "SilverSand" }
            .Select(name =>
            {
                var item = pack.Objects.FirstOrDefault(old => old.BlueprintName == name);
                if (item != null) return item;
                item = factory.CreateEntity(name);
                Check(pack.AddObject(item), "Could not carry " + name);
                return item;
            }).ToArray();
        var process = WorldMenuLayout.Children(stillCell, actor, WorldMenuLayout.Process, still, false);
        Check(process.Any(row => row.WorldMenuOptions?.Any(option => option.Label == "1 water + crust") == true),
            "The archived still lacks both output choices: " + string.Join(" / ", process.Select(row => row.Display + " " + row.Hint)));
        var ground = new[] { (1, 0, "Right"), (-1, 0, "Left"), (0, -1, "Up"),
            (1, -1, "Keypad9"), (-1, -1, "Keypad7"), (1, 1, "Keypad3"), (-1, 1, "Keypad1") }
            .Select(entry => (cell: zone.GetCell(x + entry.Item1, y + entry.Item2), key: entry.Item3))
            .First(entry =>
            {
                var rows = WorldMenuLayout.Target(WorldInteractionSystem.ResolveTarget(entry.cell, actor), entry.cell, actor);
                return rows.Any(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == ToolGroups.Lay) &&
                    rows.Any(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == ToolGroups.Spread);
            });
        var shelf = Path.Combine(Work, "still", Game);
        Directory.CreateDirectory(shelf);
        File.Copy(Path.Combine(original, "Quick.json"), Path.Combine(shelf, "Quick.json"));
        using (var file = File.Create(Path.Combine(shelf, "Quick.sav.gz")))
        using (var gzip = new GZipStream(file, CompressionMode.Compress))
            state.Save(new SaveWriter(gzip));
        var torch = zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "Torch" && e.GetPart<ThermalPart>()?.IsAflame == true);
        File.WriteAllText(Work + "native-setup.json", JsonConvert.SerializeObject(new {
            still = new { aim = "Down", steps = Array.Empty<string>(), ground = ground.key, ground.cell.X, ground.cell.Y,
                source = input.ID, receiver = receiver.ID, fire = torch.ID, original,
                supplied = supplied.Select(item => new { item.ID, item.BlueprintName }).ToArray() }
        }, Formatting.Indented));
    }

    public static void Verify()
    {
        var factory = Factory();
        var setup = JObject.Parse(File.ReadAllText(Work + "native-setup.json"))["still"];
        var snapshots = new[] { "still", "browsed", "laid", "distilled", "continued" }.Select(label =>
        {
            var state = SaveGameService.LoadState(Path.Combine(Work, label, Game, "Quick.sav.gz"), factory);
            var zone = state.ZoneManager.ActiveZone;
            var actor = state.Player;
            var pack = actor.GetPart<InventoryPart>();
            object Vessel(string key)
            {
                var item = pack.Objects.Single(e => e.ID == (string)setup[key]);
                var vessel = item.GetPart<LiquidVesselPart>();
                return new { item.ID, vessel.LiquidId, vessel.Volume };
            }
            var torch = zone.GetReadOnlyEntities().Single(e => e.ID == (string)setup["fire"]);
            var tile = zone.GetCell((int)setup["X"], (int)setup["Y"]);
            return new {
                label, tick = state.TurnManager.TickCount, hp = actor.GetStatValue("Hitpoints"), position = zone.GetEntityPosition(actor),
                source = Vessel("source"), receiver = Vessel("receiver"), fuel = torch.GetPart<FuelPart>().FuelMass,
                crust = zone.GetEntityCell(actor).Occupants.Where(e => e.BlueprintName == "BrineCrust").Select(e => e.ID).ToArray(),
                laid = tile.Occupants.Where(e => e.BlueprintName is "HushStripLaid" or "CordSnare").Select(e => new { e.ID, e.BlueprintName }).ToArray(),
                supplies = pack.Objects.Where(e => e.BlueprintName is "HushStrip" or "KnotflaxCord" or "FrogOil" or "SilverSand")
                    .Select(e => new { e.ID, e.BlueprintName, count = e.GetPart<StackerPart>()?.StackCount ?? 1 }).ToArray()
            };
        }).ToArray();
        File.WriteAllText(Work + "save-graph.json", JsonConvert.SerializeObject(snapshots, Formatting.Indented));
    }
}
