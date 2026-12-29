using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexSpringTrapAudit
{
    const string Root = "/Users/steven/coo-verification/runs/SpringTrapReader20261201";
    const string Source = "/Users/steven/coo-verification/checkpoints/FrostSpringTrap20261127/ArmedWater";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";

    public static void BuildAndPrepare() => CodexCandidateBuild.Run();

    public static void Verify()
    {
        if (Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets" || !Application.isBatchMode)
            throw new InvalidOperationException("Use the isolated verification editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var snapshots = new[] { Source }.Concat(Directory.GetDirectories(Root))
            .Where(directory => File.Exists(Path.Combine(directory, Game, "Quick.sav.gz")))
            .Select(directory => Snapshot(factory, directory));
        File.WriteAllText(Path.Combine(Root, "native-outcomes.json"), JsonConvert.SerializeObject(snapshots, Formatting.Indented));
    }

    static object Snapshot(EntityFactory factory, string directory)
    {
        var state = SaveGameService.LoadState(Path.Combine(directory, Game, "Quick.sav.gz"), factory);
        var actor = state.Player;
        var zone = state.ZoneManager.ActiveZone;
        var onTile = zone.GetCell(41, 12).Objects;
        var pack = actor.GetPart<InventoryPart>();
        return new { label = Path.GetFileName(directory), zone = zone.ZoneID, turn = state.TurnManager.TickCount,
            hp = actor.GetStatValue("Hitpoints"), position = zone.GetEntityPosition(actor).ToString(),
            laid = onTile.Where(e => e.HasPart<SpringTrapPart>()).Select(e => new {
                e.ID, e.GetPart<SpringTrapPart>().Armed, e.GetPart<SpringTrapPart>().Kind
            }).ToArray(),
            carried = pack.Objects.Where(e => e.HasPart<SpringTrapKitPart>()).Select(e => new {
                e.ID, e.GetPart<SpringTrapKitPart>().Loaded, e.GetPart<SpringTrapKitPart>().Kind
            }).ToArray(),
            pools = onTile.Where(e => e.HasPart<LiquidPoolPart>()).Select(e => new {
                e.ID, e.GetPart<LiquidPoolPart>().LiquidId, e.GetPart<LiquidPoolPart>().Volume
            }).ToArray()
        };
    }
}
