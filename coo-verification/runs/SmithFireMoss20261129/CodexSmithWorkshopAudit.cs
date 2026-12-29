using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using UnityEngine;

public static class CodexSmithWorkshopAudit
{
    private const string Output = "/Users/steven/coo-verification/runs/SmithFireMoss20261129";
    private const string Project = "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets";
    private const string Source = "/Users/steven/coo-verification/checkpoints/ChoirIronField20261127/ForgeReady/c6079358f8fc4e4d83fd8416612932e3";

    public static void Build()
    {
        if (!Application.isBatchMode || Application.dataPath != Project) throw new InvalidOperationException("Wrong builder");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        TraderRestockSystem.Factory = factory;
        var state = SaveGameService.LoadState(Path.Combine(Source, "Quick.sav.gz"), factory);
        var zone = state.ZoneManager.ActiveZone;
        var actor = state.Player;
        var smith = zone.GetReadOnlyEntities().Single(e => e.GetPart<TraderPart>()?.StockTable == "WeaponsmithStock");
        if (zone.ZoneID != "Overworld.6.6.0" || state.TurnManager.TickCount != 7510)
            throw new InvalidOperationException("Unexpected workshop fixture");
        var (sx, sy) = zone.GetEntityPosition(smith);
        var (x, y) = zone.GetEntityPosition(actor);
        if (Math.Max(Math.Abs(x - sx), Math.Abs(y - sy)) != 1)
        {
            var offsets = new[] { (0,1),(-1,0),(1,0),(0,-1),(-1,1),(1,1),(-1,-1),(1,-1) };
            foreach (var (dx, dy) in offsets)
                if (zone.CanPlaceFootprint(actor, sx + dx, sy + dy) &&
                    zone.MoveEntity(actor, sx + dx, sy + dy)) break;
            (x, y) = zone.GetEntityPosition(actor);
        }
        if (Math.Max(Math.Abs(x - sx), Math.Abs(y - sy)) != 1)
            throw new InvalidOperationException("Could not place in the real shop approach");
        if (smith.GetPart<MerchantStockPart>() == null &&
            !MerchantStockService.Reconcile(smith, zone, state.TurnManager.TickCount))
            throw new InvalidOperationException("Could not prepare the ordinary stock lot");
        var stock = smith.GetPart<MerchantStockPart>();
        if (stock.Specials.Any(item => item.HasPart<WeaponTemperPart>()) ||
            smith.GetPart<InventoryPart>().Objects.Any(item => item.BlueprintName == "FireMoss"))
            throw new InvalidOperationException("Baseline stock already supplied");
        // Set up half a dozen turns before the daily boundary. All trades and
        // waits in the native proof will use the normal player controls.
        stock.LastSpecialTick = state.TurnManager.TickCount - WorldClock.DayLengthTicks + 60;
        var moss = factory.CreateEntity("FireMoss");
        var pack = actor.GetPart<InventoryPart>();
        if (!pack.AddObject(moss) || !pack.Objects.Remove(moss)) throw new InvalidOperationException("Could not put one test moss in pack");
        pack.Objects.Insert(0, moss);
        var destination = Path.Combine(Output, "fixture", state.GameID);
        Directory.CreateDirectory(destination);
        foreach (string file in new[] { "Quick.json", "Quick.json.bak" })
            File.Copy(Path.Combine(Source, file), Path.Combine(destination, file), true);
        using (var stream = File.Create(Path.Combine(destination, "Quick.sav.gz")))
        using (var gzip = new GZipStream(stream, CompressionMode.Compress))
            state.Save(new SaveWriter(gzip));
        File.Copy(Path.Combine(destination, "Quick.sav.gz"), Path.Combine(destination, "Quick.sav.gz.bak"), true);
        File.WriteAllLines(Path.Combine(Output, "fixture-terms.txt"), new[] {
            $"{sx - x},{sy - y}", $"player={x},{y}", $"smith={sx},{sy}", $"merchant={smith.ID}",
            $"moss={moss.ID}", $"ready={stock.LastSpecialTick + WorldClock.DayLengthTicks}",
            $"originalLot={stock.SelectionRaw}", $"sellerPurse={TradeSystem.GetDrams(actor)}" });
        CodexCandidateBuild.Run();
    }
}
