using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using UnityEngine;

public static class CodexSmithNoCombatAudit
{
    private const string Work = "/Users/steven/coo-verification/runs/SmithFireMoss20261129";

    public static void Run()
    {
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Wrong project");
        var source = Path.Combine(Work, "sold", "c6079358f8fc4e4d83fd8416612932e3");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        TraderRestockSystem.Factory = factory;
        var state = SaveGameService.LoadState(Path.Combine(source, "Quick.sav.gz"), factory);
        var zone = state.ZoneManager.ActiveZone;
        var smith = zone.GetReadOnlyEntities().Single(entity => entity.ID == "25614");
        var stock = smith.GetPart<MerchantStockPart>();
        if (zone.ZoneID != "Overworld.6.6.0" || state.TurnManager.TickCount != 7510 ||
            stock.SelectionRaw != "Warhammer|SteelBladeComponent" ||
            !smith.GetPart<InventoryPart>().Objects.Any(entity => entity.ID == "28405" && entity.BlueprintName == "FireMoss") ||
            TradeSystem.GetDrams(state.Player) != 7)
            throw new InvalidOperationException("Unexpected paid checkpoint");
        var (x, y) = zone.GetEntityPosition(state.Player);
        var snakes = zone.GetReadOnlyEntities().Where(entity => entity.BlueprintName.Contains("Sari", StringComparison.OrdinalIgnoreCase))
            .Where(entity => {
                var (ex, ey) = zone.GetEntityPosition(entity);
                return Math.Max(Math.Abs(ex - x), Math.Abs(ey - y)) <= 12;
            }).ToArray();
        if (snakes.Length == 0)
            throw new InvalidOperationException("No local snake to isolate");
        foreach (var entity in snakes)
        {
            state.TurnManager.RemoveEntity(entity);
            zone.RemoveEntity(entity);
        }
        var destination = Path.Combine(Work, "sold-cleared", state.GameID);
        Directory.CreateDirectory(destination);
        foreach (string file in new[] { "Quick.json", "Quick.json.bak" })
            File.Copy(Path.Combine(source, file), Path.Combine(destination, file), true);
        using (var stream = File.Create(Path.Combine(destination, "Quick.sav.gz")))
        using (var gzip = new GZipStream(stream, CompressionMode.Compress))
            state.Save(new SaveWriter(gzip));
        File.Copy(Path.Combine(destination, "Quick.sav.gz"), Path.Combine(destination, "Quick.sav.gz.bak"), true);
        File.WriteAllLines(Path.Combine(Work, "control-terms.txt"), new[] { $"Removed {snakes.Length} local snakes", $"Player {x},{y}",
            $"Turn {state.TurnManager.TickCount}", $"Fire-moss 28405 in smith 25614", $"Original lot {stock.SelectionRaw}" });
    }
}
