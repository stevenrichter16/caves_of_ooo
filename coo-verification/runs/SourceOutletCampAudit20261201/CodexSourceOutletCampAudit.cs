using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexSourceOutletCampAudit
{
    const string Verification = "/Users/steven/coo-verification";
    const string Root = Verification + "/runs/SourceOutletCampAudit20261201";
    const string PackedCamp = Verification + "/runs/ConsolidatedCMenu20261130/box-baked";
    const string CampGame = "c6079358f8fc4e4d83fd8416612932e3";
    const string ScrapeGame = "d3c56928ecec4cd0a4532b3402867974";

    static EntityFactory Factory()
    {
        if (Application.dataPath != Verification + "/mac-82f5cc2df-20261127/Assets" || !Application.isBatchMode)
            throw new InvalidOperationException("Use the isolated verification editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        return factory;
    }

    static string Binary(string dir, string id) => Path.Combine(dir, id, "Quick.sav.gz");

    public static void BuildAndPrepare()
    {
        var factory = Factory();
        var state = SaveGameService.LoadState(Binary(PackedCamp, CampGame), factory);
        var player = state.Player;
        var zone = state.ZoneManager.ActiveZone;
        if (zone.ZoneID != "Overworld.17.7.0" || zone.GetEntityPosition(player) != (41, 3) || state.TurnManager.TickCount != 5180)
            throw new InvalidOperationException("Expected the exact Peat Works bake outcome.");
        var pack = player.GetPart<InventoryPart>();
        var position = zone.GetEntityPosition(player);
        var camp = zone.GetReadOnlyEntitiesWithPart<PackableFixturePart>()
            .Where(e => HeldFixtureActions.IsPlayerHeld(e))
            .Where(e =>
            {
                var cell = zone.GetEntityCell(e);
                return Math.Max(Math.Abs(cell.X - position.x), Math.Abs(cell.Y - position.y)) <= HeldFixtureActions.PackUpReach;
            }).ToArray();
        var box = camp.Single(e => e.ID == "15190");
        var still = camp.Single(e => e.ID == "15138");
        if (camp.Length != 2 || box.GetPart<ContainerPart>().Contents.Single().ID != "15192" || still.GetPart<FieldPickupPlanPart>().Storage != box)
            throw new InvalidOperationException("The original two fittings and the exact clay must be present.");
        int combined = camp.Sum(InventoryPart.GetItemWeight);
        int carried = pack.GetCarriedWeight();
        int cap = carried + combined - 1;
        if (InventoryPart.GetItemWeight(box) > combined - 1 || InventoryPart.GetItemWeight(still) > combined - 1 ||
            carried + combined > pack.GetMaxCarryWeight())
            throw new InvalidOperationException("Both fittings must fit separately within the controlled cap.");
        pack.MaxWeight = cap;
        string dest = Path.Combine(Root, "camp-load-limit", CampGame);
        Directory.CreateDirectory(dest);
        File.Copy(Path.Combine(PackedCamp, CampGame, "Quick.json"), Path.Combine(dest, "Quick.json"));
        using (var file = File.Create(Path.Combine(dest, "Quick.sav.gz")))
        using (var stream = new GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
            state.Save(new SaveWriter(stream));
        File.WriteAllText(Path.Combine(Root, "camp-fixture.json"), JsonConvert.SerializeObject(new {
            cap, carried, combined, position = position.ToString(), targetBox = zone.GetEntityPosition(box).ToString(),
            targetStill = zone.GetEntityPosition(still).ToString(),
            kitWeights = camp.Select(e => new { e.ID, weight = InventoryPart.GetItemWeight(e) }).ToArray(),
            pack = pack.Objects.Select(e => new { e.ID, e.BlueprintName, weight = InventoryPart.GetItemWeight(e) }).ToArray()
        }, Formatting.Indented));
        CodexCandidateBuild.Run();
    }

    public static void Verify()
    {
        var factory = Factory();
        var slots = new[] {
            (label: "scrape-original", slot: Binary(Verification + "/checkpoints/SettlingTrayCue20261127/Scraped3670", ScrapeGame)),
            (label: "pump-original", slot: Binary(Verification + "/runs/SoddenMountedIntake20261129/archives/Pumped", CampGame)),
            (label: "camp-original", slot: Binary(PackedCamp, CampGame))
        }.Concat(Directory.GetDirectories(Root).SelectMany(directory =>
            new[] { (label: Path.GetFileName(directory), slot: Binary(directory, CampGame)),
                (label: Path.GetFileName(directory), slot: Binary(directory, ScrapeGame)) }))
            .Where(input => File.Exists(input.slot));
        var receipts = slots.Select(input => Snapshot(factory, input.label, input.slot)).ToArray();
        File.WriteAllText(Path.Combine(Root, "native-outcomes.json"), JsonConvert.SerializeObject(receipts, Formatting.Indented));
    }

    static object Snapshot(EntityFactory factory, string label, string file)
    {
        var state = SaveGameService.LoadState(file, factory);
        var zone = state.ZoneManager.ActiveZone;
        var actor = state.Player;
        var pack = actor.GetPart<InventoryPart>();
        var ground = zone.GetReadOnlyEntities().ToArray();
        var observed = ground.Concat(pack.Objects).Where(e =>
            new[] { "2105", "2106", "2733", "2134", "17249", "18117", "18122", "17251", "15190", "15138", "10241" }.Contains(e.ID))
            .OrderBy(e => e.ID).Select(e => new {
                e.ID, e.BlueprintName, position = zone.GetEntityPosition(e).ToString(), packed = pack.Objects.Contains(e),
                weight = InventoryPart.GetItemWeight(e), quantity = e.GetPart<StackerPart>()?.StackCount,
                sourceStock = e.GetPart<SourceStockPart>()?.Available, volume = e.GetPart<LiquidPoolPart>()?.Volume,
                contents = e.GetPart<ContainerPart>()?.Contents.Select(item => item.ID).ToArray(),
                linkedBox = e.GetPart<FieldPickupPlanPart>()?.Storage?.ID
            }).ToArray();
        return new { label, tick = state.TurnManager.TickCount, zone = zone.ZoneID,
            position = zone.GetEntityPosition(actor).ToString(), hp = actor.GetStatValue("Hitpoints"), pack.MaxWeight,
            weight = pack.GetCarriedWeight(), noise = actor.IntProperties.TryGetValue(Noise.Property, out int lastNoise) ? (int?)lastNoise : null, observed };
    }
}
