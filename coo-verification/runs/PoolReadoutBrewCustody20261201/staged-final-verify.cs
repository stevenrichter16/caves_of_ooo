using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexPoolReadoutBrewAudit
{
    const string Root = "/Users/steven/coo-verification/runs/PoolReadoutBrewCustody20261201";
    const string Game = "c864550dcaa84202befdb13ec862055d";
    const string Original = "/Users/steven/coo-verification/runs/RecipeRequirements20261130/mac-prepared-bed";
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
        if (zone.ZoneID != "Overworld.17.8.0" || zone.GetEntityPosition(state.Player) != (42, 12))
            throw new InvalidOperationException("The expected Sodden arrival is unavailable.");
        state.Player.GetStat("Hitpoints").Penalty += 12;
        var pack = state.Player.GetPart<InventoryPart>();
        var flask = factory.CreateEntity("LiquidFlask");
        var cup = factory.CreateEntity("GreybladderCup");
        var cupContents = cup.GetPart<LiquidVesselPart>();
        cupContents.Volume = 2;
        cupContents.LiquidId = "oil";
        if (!pack.AddObject(flask) || !pack.AddObject(cup) || !pack.AddObject(factory.CreateEntity("MendleafSprig")))
            throw new InvalidOperationException("Cannot carry the supplied vessels.");
        foreach (var x in new[] { 41, 42 })
        {
            var cell = zone.GetCell(x, 13);
            if (!cell.Objects.Any(e => e.BlueprintName == "Grass") || cell.Objects.Any(e => e.HasPart<LiquidPoolPart>()))
                throw new InvalidOperationException("An expected dry grass cell is unavailable.");
        }
        var pool = factory.CreateEntity("BrinePool");
        pool.GetPart<LiquidPoolPart>().Volume = 20;
        pool.GetPart<ThermalPart>().Temperature = -45;
        if (!zone.AddEntity(pool, 41, 13) || !zone.AddEntity(factory.CreateEntity("AlchemyStill"), 42, 13))
            throw new InvalidOperationException("Cannot place the supplied pool and still.");
        var slot = Slot("pool-and-still");
        Directory.CreateDirectory(slot);
        File.Copy(Path.Combine(source, "Quick.json"), Path.Combine(slot, "Quick.json"));
        using (var file = File.Create(Path.Combine(slot, "Quick.sav.gz")))
        using (var stream = new GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
            state.Save(new SaveWriter(stream));
        CodexCandidateBuild.Run();
    }

    public static void PrepareWoundedReplay()
    {
        var source = Slot("brewed");
        var state = SaveGameService.LoadState(Path.Combine(source, "Quick.sav.gz"), Factory());
        var hp = state.Player.GetStat("Hitpoints");
        if (hp.Value != 28 || hp.BaseValue != 40 || hp.Penalty != 12)
            throw new InvalidOperationException("The playtest HP fixture changed.");
        hp.Penalty -= 12;
        hp.BaseValue -= 12;
        if (hp.Value != 28) throw new InvalidOperationException("The wound has the wrong effective HP.");
        var slot = Slot("wounded-replay");
        Directory.CreateDirectory(slot);
        File.Copy(Path.Combine(source, "Quick.json"), Path.Combine(slot, "Quick.json"));
        using (var file = File.Create(Path.Combine(slot, "Quick.sav.gz")))
        using (var stream = new GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
            state.Save(new SaveWriter(stream));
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
        return new { label, turn = state.TurnManager.TickCount, hp = state.Player.GetStatValue("Hitpoints"), baseHp = state.Player.GetStat("Hitpoints").BaseValue, hpPenalty = state.Player.GetStat("Hitpoints").Penalty,
            position = zone.GetEntityPosition(state.Player).ToString(),
            vessels = pack.Objects.Where(e => e.HasPart<LiquidVesselPart>()).Select(e => {
                var part = e.GetPart<LiquidVesselPart>();
                return new { e.ID, e.BlueprintName, part.LiquidId, part.Volume, part.Capacity };
            }).ToArray(),
            brew = pack.Objects.Where(e => e.BlueprintName is "MendleafSprig" or "HealingTonic" or "BrewedTonic" || e.HasPart<BrewItemPart>()).Select(e => new {
                e.ID, e.BlueprintName, display = e.GetDisplayName(), form = e.GetPart<BrewItemPart>()?.Form, effects = e.GetPart<BrewItemPart>()?.EffectsRaw,
                quantity = e.GetPart<StackerPart>()?.StackCount ?? 1
            }).ToArray(),
            pools = new[] { 41, 42 }.SelectMany(x => zone.GetCell(x, 13).Objects.Where(e => e.HasPart<LiquidPoolPart>())
                .Select(e => {
                    var part = e.GetPart<LiquidPoolPart>();
                    return new { x, y = 13, e.ID, e.BlueprintName, part.LiquidId, part.Volume, temperature = e.GetPart<ThermalPart>()?.Temperature };
                })).ToArray() };
    }
}
