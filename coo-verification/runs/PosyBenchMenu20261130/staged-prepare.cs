using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexPosyMenuAudit
{
    const string Work = "/Users/steven/coo-verification/runs/PosyBenchMenu20261130";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";
    static string Slot(string label) => Path.Combine(Work, label, Game);
    static EntityFactory Factory()
    {
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        return factory;
    }
    static GameSessionState Load(string label, EntityFactory factory) =>
        SaveGameService.LoadState(Path.Combine(Slot(label), "Quick.sav.gz"), factory);

    static void Check(bool value, string error)
    {
        if (!value) throw new InvalidOperationException(error);
    }

    public static void Prepare()
    {
        var factory = Factory();
        var state = Load("bench-ready", factory);
        var zone = state.ZoneManager.ActiveZone;
        var actor = state.Player;
        var pack = actor.GetPart<InventoryPart>();
        var bench = zone.GetReadOnlyEntities().Single(e => e.ID == "14514" && e.BlueprintName == "SettingBench");
        var quartz = pack.Objects.Single(e => e.BlueprintName == "GlowQuartz");
        Check(zone.ZoneID == "Overworld.5.9.0" && zone.GetEntityPosition(actor) == (39, 14)
            && zone.GetEntityPosition(bench) == (39, 15) && PlayerReputation.Get("BowerFolk") == 8
            && (quartz.GetPart<StackerPart>()?.StackCount ?? 1) == 1 && !pack.Objects.Any(e => e.BlueprintName == "PitchpodResin"),
            "Unexpected position, gear or actual regard");
        var resin = factory.CreateEntity("PitchpodResin");
        Check(pack.AddObject(resin), "Could not carry one supplied resin");
        Directory.CreateDirectory(Slot("working"));
        File.Copy(Path.Combine(Slot("bench-ready"), "Quick.json"), Path.Combine(Slot("working"), "Quick.json"));
        using (var file = File.Create(Path.Combine(Slot("working"), "Quick.sav.gz")))
        using (var gzip = new GZipStream(file, CompressionMode.Compress))
            state.Save(new SaveWriter(gzip));
        File.WriteAllText(Path.Combine(Work, "fixture.json"),
            JsonConvert.SerializeObject(new { bench = bench.ID, player = actor.ID, quartz = quartz.ID, resin = resin.ID }, Formatting.Indented));
    }

    public static void Verify()
    {
        var factory = Factory();
        var labels = new[] { "start", "bench-stranger", "concern-complete", "quartz-earned", "bench-ready", "working", "browsed", "lacquered", "signed", "continued", "refused" };
        var snapshots = labels.Select(label =>
        {
            var state = Load(label, factory);
            var zone = state.ZoneManager.ActiveZone;
            var pack = state.Player.GetPart<InventoryPart>();
            var worn = pack.EquippedItems.Values.Distinct().Where(e => e.BlueprintName is "Cloak" or "Buckler" or "Dagger").Select(e => new {
                e.ID, e.BlueprintName, armor = e.GetPart<ArmorPart>()?.AV, dodge = e.GetPart<ArmorPart>()?.DV,
                lacquer = e.GetPart<EnhancementLacquered>()?.Tier, sign = e.GetPart<EnhancementEngraved>()?.Faction
            }).ToArray();
            var minerals = pack.Objects.Where(e => e.BlueprintName is "GlowQuartz" or "PitchpodResin").Select(e => new {
                e.ID, e.BlueprintName, count = e.GetPart<StackerPart>()?.StackCount ?? 1
            }).ToArray();
            var glade = state.ZoneManager.CachedZones["Overworld.11.10.0"];
            return new {
                label, tick = state.TurnManager.TickCount, zone = zone.ZoneID, at = zone.GetEntityPosition(state.Player).ToString(),
                hp = state.Player.GetStatValue("Hitpoints"), money = TradeSystem.GetDrams(state.Player), regard = PlayerReputation.Get("BowerFolk"),
                worn, minerals, quartzVein = glade.GetReadOnlyEntities().Any(e => e.ID == "2059")
            };
        }).ToArray();
        File.WriteAllText(Path.Combine(Work, "save-graph.json"), JsonConvert.SerializeObject(snapshots, Formatting.Indented));
    }
}
