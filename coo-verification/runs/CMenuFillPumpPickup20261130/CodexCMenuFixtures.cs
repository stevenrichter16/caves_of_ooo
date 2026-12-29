using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

public static class CodexCMenuFixtures
{
    const string Runs = "/Users/steven/coo-verification/runs/";
    const string Work = Runs + "CMenuFillPumpPickup20261130/";
    const string Sill = Runs + "WellmeetBallast20261130/two-fractions/";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";

    static EntityFactory Factory()
    {
        if (!Application.isBatchMode || !Application.dataPath.EndsWith("mac-82f5cc2df-20261127/Assets"))
            throw new InvalidOperationException("Use the isolated editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        TraderPart.Factory = TraderRestockSystem.Factory = HarvestablePart.Factory = factory;
        LootTableRegistry.Initialize(Resources.Load<TextAsset>("Content/Data/Loot/LootTables").text);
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
        var original = Path.Combine(Sill, Game);
        var state = SaveGameService.LoadState(Path.Combine(original, "Quick.sav.gz"), factory);
        var zone = state.ZoneManager.ActiveZone;
        Check(zone.ZoneID == "Overworld.10.10.0" && state.TurnManager.TickCount == 1540, "Unexpected Sill checkpoint");
        var well = zone.GetReadOnlyEntitiesWithPart<WellPart>()
            .First(e => e.BlueprintName == "Well" && e.GetPart<WellPart>().Stock != 0);
        var (x, y) = zone.GetEntityPosition(well);
        string aim = null;
        foreach (var (dx, dy, key) in new[] { (0, 1, "Up"), (1, 0, "Left"), (0, -1, "Down"), (-1, 0, "Right") })
        {
            var approach = zone.GetCell(x + dx, y + dy);
            if (approach == null || approach.BlocksMovement(state.Player)) continue;
            Check(zone.MoveEntity(state.Player, x + dx, y + dy), "Approach refused");
            aim = key;
            break;
        }
        Check(aim != null, "No exposed side of the original well");
        var pack = state.Player.GetPart<InventoryPart>();
        var skin = factory.CreateEntity("Waterskin");
        skin.GetPart<WaterskinPart>().Charges = 0;
        var flask = factory.CreateEntity("LiquidFlask");
        Check(pack.AddObject(skin) && pack.AddObject(flask), "Supplied vessels refused");
        var shelf = Path.Combine(Work, "water", Game);
        Directory.CreateDirectory(shelf);
        File.Copy(Path.Combine(original, "Quick.json"), Path.Combine(shelf, "Quick.json"));
        using (var file = File.Create(Path.Combine(shelf, "Quick.sav.gz")))
        using (var gzip = new GZipStream(file, CompressionMode.Compress))
            state.Save(new SaveWriter(gzip));
        var cell = zone.GetEntityCell(well);
        cell.IsVisible = cell.Explored = true;
        File.WriteAllText(Work + "native-setup.json", JsonConvert.SerializeObject(new {
            merchant = new { aim = "U", steps = Array.Empty<string>() },
            pump = new { aim = "Keypad3", steps = Array.Empty<string>() },
            water = new { aim, steps = Array.Empty<string>(), well = well.ID, x, y, stock = well.GetPart<WellPart>().Stock,
                skin = skin.ID, flask = flask.ID, rows = WorldMenuLayout.Target(well, cell, state.Player).Select(row => row.Display).ToArray() }
        }, Formatting.Indented));
    }

    public static void Verify()
    {
        var factory = Factory();
        var setup = JObject.Parse(File.ReadAllText(Work + "native-setup.json"));
        var result = new JArray();
        foreach (string label in new[] { "merchant", "merchant-browsed", "merchant-scheduled", "merchant-continued",
            "pump", "pump-used", "pump-continued", "water", "water-used", "water-continued" })
        {
            var path = Path.Combine(Work, label, Game, "Quick.sav.gz");
            if (!File.Exists(path)) continue;
            var state = SaveGameService.LoadState(path, factory);
            var zone = state.ZoneManager.ActiveZone;
            var pack = state.Player.GetPart<InventoryPart>();
            Entity Ground(string identity) => zone.GetReadOnlyEntities().Single(e => e.ID == identity);
            object data;
            if (label.StartsWith("merchant", StringComparison.Ordinal))
            {
                var buyer = Ground("33101");
                var order = buyer.GetPart<MerchantPickupPart>();
                var box = Ground("33206");
                data = new { order.ScheduleId, order.NextCollectionTick, order.Phase, lot = box.GetPart<ContainerPart>().Contents.Select(e => e.ID).ToArray(),
                    buyerPurse = TradeSystem.GetDrams(buyer), playerPurse = TradeSystem.GetDrams(state.Player), order.Payout };
            }
            else if (label.StartsWith("pump", StringComparison.Ordinal))
            {
                var source = Ground("17249");
                var brace = Ground("18117");
                data = new { source = source.GetPart<LiquidPoolPart>().Volume, serial = brace.GetPart<PackableFixturePart>().PlacementSerial,
                    nearbyPools = zone.GetReadOnlyEntitiesWithPart<LiquidPoolPart>().Select(e => new {e.ID, at = zone.GetEntityPosition(e), e.GetPart<LiquidPoolPart>().Volume})
                        .Where(e => e.at.Item1 >= 12 && e.at.Item1 <= 14 && e.at.Item2 >= 17 && e.at.Item2 <= 19).ToArray() };
            }
            else
            {
                var quote = setup["water"];
                var skin = pack.Objects.Single(e => e.ID == (string)quote["skin"]);
                var flask = pack.Objects.Single(e => e.ID == (string)quote["flask"]);
                data = new { stock = Ground((string)quote["well"]).GetPart<WellPart>().Stock,
                    charges = skin.GetPart<WaterskinPart>().Charges, volume = flask.GetPart<LiquidVesselPart>().Volume };
            }
            result.Add(JObject.FromObject(new { label, tick = state.TurnManager.TickCount, player = zone.GetEntityPosition(state.Player), data }));
        }
        File.WriteAllText(Work + "saved-graph.json", result.ToString());
    }
}
