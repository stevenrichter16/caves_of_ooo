using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

public static class CodexPickupWeightAudit
{
    const string Run = "/Users/steven/coo-verification/runs/PickupWeight20261201";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";
    const string Baseline = "/Users/steven/coo-verification/runs/CinderholdScreenedStock20261201/spike-by-hand/" + Game + "/Quick.sav.gz";
    static bool Tracked(Entity item) => item.BlueprintName is "IronSpikeComponent" or "DryClaySpoil" or "FireClay" or "HandSieve";
    static object Item(Entity item) => new {
        item.ID, item.BlueprintName, count = item.GetPart<StackerPart>()?.StackCount ?? 1,
        custody = item.GetPart<PhysicsPart>()?.InInventory?.ID, weight = InventoryPart.GetItemWeight(item)
    };

    public static void Probe()
    {
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Isolated verification only");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        TraderRestockSystem.Factory = factory;
        TraderPart.Factory = factory;
        LootTableRegistry.Initialize(Resources.Load<TextAsset>("Content/Data/Loot/LootTables").text);
        var inputs = Directory.GetDirectories(Run).Select(path => (label: Path.GetFileName(path), file: Path.Combine(path, Game, "Quick.sav.gz")))
            .Where(input => File.Exists(input.file)).Append((label:"baseline", file:Baseline));
        var result = inputs.Select(input => {
            var state = SaveGameService.LoadState(input.file, factory);
            var zone = state.ZoneManager.ActiveZone;
            var player = state.Player;
            var pack = player.GetPart<InventoryPart>();
            var cell = zone.GetEntityCell(player);
            var crate = zone.GetReadOnlyEntities().Single(e => e.ID == "18295");
            var container = crate.GetPart<ContainerPart>();
            return new {
                input.label, state.WorldSeed, tick = state.TurnManager.TickCount, zone = zone.ZoneID,
                at = new[] { cell.X, cell.Y }, hp = player.GetStatValue("Hitpoints"), packWeight = pack.GetCarriedWeight(),
                hardLimit = pack.MaxWeight, strengthLimit = pack.GetMaxCarryWeight(),
                pack = pack.Objects.Where(Tracked).Select(Item), crate = crate.ID,
                contents = container.Contents.Select(Item), underfoot = cell.Objects.Where(Tracked).Select(Item)
            };
        }).ToArray();
        File.WriteAllText(Path.Combine(Run,"probe.json"), JsonConvert.SerializeObject(result, Formatting.Indented));
    }
}
