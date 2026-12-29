using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Skills;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexSkillGrantAudit
{
    const string Root = "/Users/steven/coo-verification/runs/SkillGrantReader20261201";
    const string Game = "c864550dcaa84202befdb13ec862055d";
    const string Original = "/Users/steven/coo-verification/runs/RecipeRequirements20261130/mac-prepared-bed";
    static string Slot(string label) => Path.Combine(Root, label, Game);

    static EntityFactory Factory()
    {
        if (Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets" || !Application.isBatchMode)
            throw new InvalidOperationException("Use the isolated verification editor.");
        SkillRegistry.EnsureInitialized();
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        return factory;
    }

    public static void BuildAndPrepare()
    {
        var factory = Factory();
        var source = Path.Combine(Original, Game);
        var state = SaveGameService.LoadState(Path.Combine(source, "Quick.sav.gz"), factory);
        var actor = state.Player;
        var zone = state.ZoneManager.ActiveZone;
        if (zone.ZoneID != "Overworld.17.8.0" || zone.GetEntityPosition(actor) != (42, 12) ||
            actor.GetPart<SkillsPart>().GetRank(nameof(HydromancySkill)) != 0)
            throw new InvalidOperationException("The untrained Sodden archive is unavailable.");
        var pack = actor.GetPart<InventoryPart>();
        var bead = factory.CreateEntity("RainwardBeadTrinket");
        if (!pack.AddObject(bead)) throw new InvalidOperationException("Cannot carry the supplied bead.");
        actor.GetStat("SP").BaseValue = 2;
        var slot = Slot("bead-in-pack");
        Directory.CreateDirectory(slot);
        File.Copy(Path.Combine(source, "Quick.json"), Path.Combine(slot, "Quick.json"));
        using (var file = File.Create(Path.Combine(slot, "Quick.sav.gz")))
        using (var stream = new GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
            state.Save(new SaveWriter(stream));
        CodexCandidateBuild.Run();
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
        var actor = state.Player;
        var pack = actor.GetPart<InventoryPart>();
        var skills = actor.GetPart<SkillsPart>();
        var equipped = pack.GetAllEquipped().ToArray();
        var bead = pack.Objects.Concat(equipped).Distinct().Single(item => item.BlueprintName == "RainwardBeadTrinket");
        var zone = state.ZoneManager.ActiveZone;
        return new { label, turn = state.TurnManager.TickCount, sp = actor.GetStat("SP").BaseValue,
            hp = actor.GetStatValue("Hitpoints"), position = zone.GetEntityPosition(actor).ToString(),
            bead = new { bead.ID, equipped = equipped.Contains(bead) },
            ranks = new[] { nameof(HydromancySkill), nameof(Hydromancy_Quench), nameof(Hydromancy_JetBlast) }
                .Select(name => new { name, learned = skills.GetLearnedRank(name), effective = skills.GetRank(name) }).ToArray() };
    }
}
