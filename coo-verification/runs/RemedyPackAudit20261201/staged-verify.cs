using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexRemedyPackAudit
{
    const string Root = "/Users/steven/coo-verification/runs/RemedyPackAudit20261201";
    const string Source = "/Users/steven/coo-verification/checkpoints/GasSourceContinue20261127/LongPoisoned7160";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";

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
        var parts = actor.GetPart<StatusEffectsPart>();
        var gas = parts?.GetAllEffects().OfType<PoisonedByGasEffect>().SingleOrDefault();
        var inventory = actor.GetPart<InventoryPart>();
        return new { label = Path.GetFileName(directory), turn = state.TurnManager.TickCount, hp = actor.GetStatValue("Hitpoints"),
            zone = zone.ZoneID, position = zone.GetEntityPosition(actor).ToString(),
            gas = gas == null ? null : new { gas.Duration, gas.GasTypeKey, gas.DamagePerTurn, source = gas.DamageSource?.ID },
            effects = parts?.GetAllEffects().Select(effect => effect.GetType().Name).ToArray(),
            activeTools = inventory.Objects.Concat(inventory.EquippedItems.Values).Distinct()
                .Where(item => item.BlueprintName is "SumpsievePad" or "Torch" or "SumpsieveSeed")
                .Select(item => new { item.ID, item.BlueprintName, quantity = item.GetPart<StackerPart>()?.StackCount ?? 1,
                    lit = item.GetPart<LightSourcePart>()?.Enabled }).ToArray() };
    }
}
