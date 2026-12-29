using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexMenuChoicesAudit
{
    const string Work = "/Users/steven/coo-verification/runs/CMenuChoices20261130";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";
    public static void Run()
    {
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var labels = new[] { "still", "final-still-browsed", "final-still-oil", "final-still-returned", "hearth", "final-hearth-browsed", "final-hearth-loaded", "final-hearth-returned" };
        var snapshots = labels.Select(label =>
        {
            var game = SaveGameService.LoadState(Path.Combine(Work, label, Game, "Quick.sav.gz"), factory);
            var zone = game.ZoneManager.ActiveZone;
            var pack = game.Player.GetPart<InventoryPart>();
            var fires = zone.GetReadOnlyEntities().Where(e => e.ID == "9886" ||
                e.BlueprintName == "Torch" && e.GetPart<ThermalPart>()?.IsAflame == true);
            return new
            {
                label, tick = game.TurnManager.TickCount, position = zone.GetEntityPosition(game.Player).ToString(),
                fires = fires.Select(e => new { e.ID, fuel = e.GetPart<FuelPart>().FuelMass,
                    heat = e.GetPart<ThermalPart>().Temperature }).ToArray(),
                pack = pack.Objects.Where(e => e.BlueprintName is "SalvagedTimber" or "LiquidFlask")
                    .Select(e => new { e.ID, e.BlueprintName, count = e.GetPart<StackerPart>()?.StackCount ?? 1,
                        liquid = e.GetPart<LiquidVesselPart>()?.LiquidId,
                        volume = e.GetPart<LiquidVesselPart>()?.Volume }).ToArray()
            };
        }).ToArray();
        File.WriteAllText(Path.Combine(Work, "final-save-graph.json"), JsonConvert.SerializeObject(snapshots, Formatting.Indented));
    }
}
