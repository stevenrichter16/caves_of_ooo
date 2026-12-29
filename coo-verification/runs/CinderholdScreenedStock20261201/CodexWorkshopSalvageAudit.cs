using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

public static class CodexWorkshopSalvageAudit
{
    const string Run = "/Users/steven/coo-verification/runs/CinderholdScreenedStock20261201";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";
    const string Original = "/Users/steven/coo-verification/checkpoints/MorrowfastHandSieve20261127/QuietBell3900/" + Game + "/Quick.sav.gz";
    const string Town = "Overworld.6.6.0";
    static int[] At(Zone zone, Entity owner) => owner != null && zone?.GetEntityCell(owner) is Cell cell ? new[]{cell.X,cell.Y} : null;
    static bool Relevant(Entity entity) => entity.BlueprintName is "FireClay" or "CoarseGrit" or "IronSpikeComponent" or "DryClaySpoil" or "HandSieve" or "HearthNozzle";
    static object Item(Entity item) => new {
        item.ID, item.BlueprintName, count = item.GetPart<StackerPart>()?.StackCount ?? 1,
        custody = item.GetPart<PhysicsPart>()?.InInventory?.ID,
        manifest = item.GetPart<SiftableStockPart>()?.Contents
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
            .Where(input => File.Exists(input.file)).Append((label:"earned-start",file:Original));
        var rows = new List<object>();
        foreach(var input in inputs)
        {
            var state = SaveGameService.LoadState(input.file,factory);
            var zone = state.ZoneManager.ActiveZone;
            var player = state.Player;
            var pack = player.GetPart<InventoryPart>();
            state.ZoneManager.CachedZones.TryGetValue(Town, out var town);
            var crate = town?.GetReadOnlyEntities().SingleOrDefault(e => e.BlueprintName == "Crate" && At(town,e) is int[] p && p[0] == 65 && p[1] == 7);
            var smith = town?.GetReadOnlyEntities().FirstOrDefault(e => e.BlueprintName == "Weaponsmith");
            var forge = town?.GetReadOnlyEntities().FirstOrDefault(e => e.BlueprintName == "TinkersForge");
            var playerCell = zone.GetEntityCell(player);
            rows.Add(new {
                input.label, state.WorldSeed, tick = state.TurnManager.TickCount, zone = zone.ZoneID,
                at = At(zone,player), hp = player.GetStatValue("Hitpoints"), townCached = town != null,
                pack = pack.Objects.Where(Relevant).Select(Item),
                crate = crate?.ID, crateName = crate?.GetPart<RenderPart>()?.DisplayName,
                crateAt = At(town,crate), crateContents = crate?.GetPart<ContainerPart>()?.Contents.Select(Item),
                forge = forge?.ID, forgeAt = At(town,forge),
                tradeSpikes = smith?.GetPart<InventoryPart>()?.Objects.Where(e => e.BlueprintName == "IronSpikeComponent").Select(Item),
                ground = zone.GetReadOnlyEntities().Where(Relevant).Select(item => new { item = Item(item), at = At(zone,item) }),
                footing = playerCell == null ? null : zone.TileState.Get(playerCell.X, playerCell.Y)?.Residues.Select(c => new { c.Id, c.Turns })
            });
        }
        File.WriteAllText(Path.Combine(Run,"probe.json"), JsonConvert.SerializeObject(rows, Formatting.Indented));
    }
}
