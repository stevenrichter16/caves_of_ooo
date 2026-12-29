using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexLeatherPatchAudit
{
    const string Work = "/Users/steven/coo-verification/runs/LeatherPatch20261130";
    const string SaveId = "c6079358f8fc4e4d83fd8416612932e3";
    const string Armor = "controlled-torn-leather-armor";
    const string Cart = "12336";

    static EntityFactory Factory()
    {
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Require the isolated project");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        return factory;
    }

    static string Save(string label) => Path.Combine(Work, label, SaveId, "Quick.sav.gz");

    public static void PrepareAndBuild()
    {
        var factory = Factory();
        var game = SaveGameService.LoadState(Save("fixture"), factory);
        var zone = game.ZoneManager.ActiveZone;
        var pack = game.Player.GetPart<InventoryPart>();
        if (zone.ZoneID != "Overworld.10.11.0" || zone.GetEntityPosition(game.Player) != (61,2)
            || game.TurnManager.TickCount != 2470 || pack.Objects.Any(item => item.BlueprintName is "LeatherArmor" or "CuredLeatherOffcut" or "LeatherBindingComponent")
            || !zone.GetReadOnlyEntities().Any(item => item.ID == Cart))
            throw new InvalidOperationException("Wrong earned cart branch");
        var gear = factory.CreateEntity("LeatherArmor");
        gear.ID = Armor;
        if (!pack.AddObject(gear) || !gear.ApplyEffect(new BrokenEffect(), null, zone)
            || gear.GetPart<ArmorPart>().AV != 2)
            throw new InvalidOperationException("Could not add and damage the comparison armor");
        string folder = Path.GetDirectoryName(Save("prepared"));
        if (Directory.Exists(folder)) throw new InvalidOperationException("Preserve prior comparison");
        Directory.CreateDirectory(folder);
        foreach (var name in new[] { "Quick.json", "Quick.json.bak", "Quick.sav.gz.bak" })
            File.Copy(Path.Combine(Path.GetDirectoryName(Save("fixture")), name), Path.Combine(folder, name));
        using (var output = File.Create(Save("prepared")))
        using (var stream = new GZipStream(output, System.IO.Compression.CompressionLevel.Fastest))
            game.Save(new SaveWriter(stream));
        CodexCandidateBuild.Run();
    }

    public static void Verify()
    {
        var factory = Factory();
        var labels = new[] { "prepared", "cut", "sill-cut", "direct", "direct-continued", "binding-made", "binding-repair", "binding-continued" };
        var results = labels.Select(label =>
        {
            if (!File.Exists(Save(label))) throw new InvalidOperationException("Missing evidence checkpoint " + label);
            var game = SaveGameService.LoadState(Save(label), factory);
            var zone = game.ZoneManager.ActiveZone;
            var pack = game.Player.GetPart<InventoryPart>();
            var gear = pack.Objects.Concat(pack.EquippedItems.Values).First(item => item.ID == Armor);
            var cart = game.ZoneManager.CachedZones["Overworld.10.11.0"].GetReadOnlyEntities().Single(item => item.ID == Cart);
            var harness = cart.GetPart<CartHarnessPart>();
            return new {
                label, gear = gear.ID, zone = zone.ZoneID, tick = game.TurnManager.TickCount, armorValue = gear.GetPart<ArmorPart>().AV,
                broken = gear.HasEffect<BrokenEffect>(), held = pack.Objects.Contains(gear), wearer = gear.GetPart<PhysicsPart>().Equipped?.ID,
                repairAuthor = gear.GetPart<RepairablePart>().RepairedBy?.ID, drams = TradeSystem.GetDrams(game.Player),
                health = game.Player.GetStatValue("Hitpoints"), cart = cart.ID, harnessCut = harness.Cut, harnessCharred = harness.Charred,
                starterDaggerStillWorn = pack.EquippedItems.Values.Any(item => item.ID == "2703" && item.BlueprintName == "Dagger"),
                leather = pack.Objects.Where(item => item.BlueprintName is "CuredLeatherOffcut" or "LeatherBindingComponent")
                    .Select(item => new { item.ID, item.BlueprintName }).ToArray()
            };
        }).ToArray();
        File.WriteAllText(Path.Combine(Work, "save-graph.json"), JsonConvert.SerializeObject(results, Formatting.Indented));
    }
}
