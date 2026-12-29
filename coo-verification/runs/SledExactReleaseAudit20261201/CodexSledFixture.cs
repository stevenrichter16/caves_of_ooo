using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using UnityEditor;
using UnityEngine;

internal static class CodexSledFixture
{
    public static void Run()
    {
        const string source = "/Users/steven/coo-verification/runs/PeatWorksLockerHaul20261128/archives/NewLockerPulled/c6079358f8fc4e4d83fd8416612932e3";
        const string output = "/Users/steven/coo-verification/runs/SledExactReleaseAudit20261201/locker-sled-seed/c6079358f8fc4e4d83fd8416612932e3";
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets"
            || Directory.Exists(output))
            throw new InvalidOperationException("Expected the isolated staging project and a fresh destination.");

        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        LiquidRegistry.InitializeFromJsonSources(Directory.GetFiles(Path.Combine(Application.dataPath,
            "Resources/Content/Data/LiquidDefinitions"), "*.json").Select(File.ReadAllText));
        var state = SaveGameService.LoadState(Path.Combine(source, "Quick.sav.gz"), factory);
        var actor = state.Player;
        var zone = state.ZoneManager.ActiveZone ?? state.ZoneManager.CachedZones.Values.Single(z => z.ZoneID == state.ActiveZoneID);
        var locker = zone.GetReadOnlyEntities().Single(entity => entity.ID == "13286");
        var stored = locker.GetPart<ContainerPart>().Contents.ToArray();
        var pack = actor.GetPart<InventoryPart>();
        var oldPack = pack.Objects.ToArray();
        var playerCell = zone.GetEntityPosition(actor);
        var lockerCell = zone.GetEntityPosition(locker);
        if (actor.ID != "2699" || playerCell != (61,8) || lockerCell != (61,7)
            || state.TurnManager.TickCount != 3064 || stored.Length != 6)
            throw new InvalidOperationException("The expected earned locker checkpoint changed.");

        var sled = factory.CreateEntity("CargoSled");
        sled.ID = "91c3ae47b322453a9284bc27322a327eb";
        if (!pack.AddObject(sled) || !pack.Objects.Where(entity => entity != sled).SequenceEqual(oldPack)
            || !locker.GetPart<ContainerPart>().Contents.SequenceEqual(stored))
            throw new InvalidOperationException("The supplied sled changed unrelated custody.");

        Directory.CreateDirectory(output);
        File.Copy(Path.Combine(source, "Quick.json"), Path.Combine(output, "Quick.json"));
        using (var file = File.Create(Path.Combine(output, "Quick.sav.gz")))
        using (var gzip = new GZipStream(file, System.IO.Compression.CompressionLevel.Optimal))
            state.Save(new SaveWriter(gzip));
        File.WriteAllLines(Path.Combine(output, "fixture-sled.txt"), new[] {
            $"source {source}", $"only supplied item {sled.BlueprintName} {sled.ID}",
            $"tick {state.TurnManager.TickCount} player {actor.ID} {playerCell} locker {locker.ID} {lockerCell}",
            $"original objects {string.Join(" ", stored.Select(entity => entity.ID))}",
            $"grip {DragSystem.GetDragged(actor)?.ID ?? "none"} speed {actor.GetStatValue("Speed")}"
        });
        EditorApplication.Exit(0);
    }
}
