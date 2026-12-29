using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexSettlingTrayAudit
{
    const string Root = "/Users/steven/coo-verification/runs/SettlingTrayReader20261201";
    const string Archives = "/Users/steven/coo-verification/checkpoints/SettlingTrayCue20261127";
    const string Game = "d3c56928ecec4cd0a4532b3402867974";

    static EntityFactory Factory()
    {
        if (Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets" || !Application.isBatchMode)
            throw new InvalidOperationException("Use the isolated verification editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        return factory;
    }

    static string Slot(string directory) => Path.Combine(directory, Game);
    static string Binary(string directory) => Path.Combine(Slot(directory), "Quick.sav.gz");

    public static void BuildAndPrepare()
    {
        var factory = Factory();
        var source = Path.Combine(Archives, "Ready3610");
        var state = SaveGameService.LoadState(Binary(source), factory);
        var zone = state.ZoneManager.ActiveZone;
        var pack = state.Player.GetPart<InventoryPart>();
        var tray = zone.GetCell(15, 14).Objects.Single(e => e.ID == "2134").GetPart<SettlingTrayPart>();
        var sameStock = zone.GetCell(14, 16).Objects.Single(e => e.ID == "2105");
        var adjacentVent = zone.GetCell(15, 16).Objects.Single(e => e.ID == "2106");
        if (state.TurnManager.TickCount != 3610 || state.Player.GetStatValue("Hitpoints") != 343 ||
            zone.GetEntityPosition(state.Player) != (15, 13) || tray.Held != 0 ||
            tray.HeldNow(zone, 3610) != 1 || sameStock.HasPart<SourceStockPart>() || adjacentVent.HasPart<SourceStockPart>())
            throw new InvalidOperationException("The original ready-tray checkpoint changed.");

        // Simulate three further half-days of collection elapsed only for this tray.
        // Real Gather must still commit the stock and observe the controlled carry limit.
        tray.Progress += 3 * SettlingTrayPart.CatchTicks;
        if (tray.HeldNow(zone, 3610) != 4 || sameStock.HasPart<SourceStockPart>())
            throw new InvalidOperationException("Expected four projected catches with no created stock ledger.");
        pack.MaxWeight = pack.GetCarriedWeight() + 2;
        string destination = Path.Combine(Root, "projected-four");
        Directory.CreateDirectory(Slot(destination));
        File.Copy(Path.Combine(Slot(source), "Quick.json"), Path.Combine(Slot(destination), "Quick.json"));
        using (var file = File.Create(Binary(destination)))
        using (var stream = new GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
            state.Save(new SaveWriter(stream));
        CodexCandidateBuild.Run();
    }

    public static void Verify()
    {
        var factory = Factory();
        var directories = new[] { Path.Combine(Archives, "Ready3610"), Path.Combine(Archives, "Scraped3670") }
            .Concat(Directory.GetDirectories(Root)).Where(directory => File.Exists(Binary(directory)));
        var receipts = directories.Select(directory => Snapshot(factory, directory)).ToArray();
        File.WriteAllText(Path.Combine(Root, "native-outcomes.json"), JsonConvert.SerializeObject(receipts, Formatting.Indented));
    }

    static object Snapshot(EntityFactory factory, string directory)
    {
        var state = SaveGameService.LoadState(Binary(directory), factory);
        var zone = state.ZoneManager.ActiveZone;
        var player = state.Player;
        var pack = player.GetPart<InventoryPart>();
        int tick = state.TurnManager.TickCount;
        var tray = zone.GetCell(15, 14).Objects.Single(e => e.ID == "2134").GetPart<SettlingTrayPart>();
        var vents = new[] { zone.GetCell(14, 16), zone.GetCell(15, 16) }
            .Select(cell => cell.Objects.Single(e => e.BlueprintName == "SteamVent")).Select(e => new {
                e.ID, stock = e.GetPart<SourceStockPart>()?.Available, capacity = e.GetPart<SourceStockPart>()?.Capacity
            }).ToArray();
        var caught = pack.Objects.Where(e => e.BlueprintName == "VentScale").Select(e => new {
            e.ID, count = e.GetPart<StackerPart>()?.StackCount ?? 1
        }).ToArray();
        return new { label = Path.GetFileName(directory), tick, zone = zone.ZoneID,
            position = zone.GetEntityPosition(player).ToString(), hp = player.GetStatValue("Hitpoints"),
            pack.MaxWeight, weight = pack.GetCarriedWeight(), caught, tray.Held, tray.Element, tray.Progress,
            forecast = tray.HeldNow(zone, tick), vents };
    }
}
