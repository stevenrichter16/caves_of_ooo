using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexSecondBowlPickupAudit
{
    private const string Root = "/Users/steven/coo-verification/runs";
    private const string Game = "50e670c30b6d48feb82756df64bd1cbc";

    public static void MakeEmptyShelf()
    {
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Expected the isolated verification project.");
        string original = Path.Combine(Root, "SecondBowlCampBox20261130", "lane-moved", Game);
        string run = Path.Combine(Root, "SecondBowlPickupReader20261201");
        string output = Path.Combine(run, "empty-shelf", Game);
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var game = SaveGameService.LoadState(Path.Combine(original, "Quick.sav.gz"), factory);
        var zone = game.ZoneManager.ActiveZone;
        var buyer = MorrowfastSceneRuntime.FindOwner(zone, "southern-food-vendor");
        var stock = buyer.GetPart<InventoryPart>();
        var oldItems = stock.Objects.ToArray();
        if (oldItems.Length == 0 || buyer.GetPart<MerchantPickupPart>() is not { Phase: MerchantPickupPhase.Ready }
            || game.TurnManager.TickCount != 9050)
            throw new InvalidOperationException("Expected the unopened and unbooked comparison save.");
        foreach (var item in oldItems)
            if (!stock.RemoveObject(item)) throw new InvalidOperationException("Expected removable shop stock.");
        if (stock.Objects.Count != 0) throw new InvalidOperationException("Shelf should be empty.");

        Directory.CreateDirectory(output);
        File.Copy(Path.Combine(original, "Quick.json"), Path.Combine(output, "Quick.json"));
        using (var file = File.Create(Path.Combine(output, "Quick.sav.gz")))
        using (var compressed = new GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
            game.Save(new SaveWriter(compressed));
        File.WriteAllText(Path.Combine(run, "shelf-fixture.json"), JsonConvert.SerializeObject(new
        {
            original, tick = game.TurnManager.TickCount, buyer = buyer.ID,
            lastRestock = buyer.GetIntProperty(TraderRestockSystem.LastRestockProp, int.MinValue),
            removed = oldItems.Select(item => new { item.ID, item.BlueprintName }).ToArray()
        }, Formatting.Indented));
    }
}
