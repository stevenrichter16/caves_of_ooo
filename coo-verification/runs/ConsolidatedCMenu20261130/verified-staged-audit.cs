using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexCMenuAudit
{
    public static void Run()
    {
        const string work = "/Users/steven/coo-verification/runs/ConsolidatedCMenu20261130";
        const string staging = "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets";
        if (!Application.isBatchMode || Application.dataPath != staging)
            throw new InvalidOperationException("Use the isolated batch editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var snapshots = new List<object>();
        foreach (var label in new[] { "field-ready", "browsed", "box-baked", "one-poured", "continued" })
        {
            string path = Path.Combine(work, label, "c6079358f8fc4e4d83fd8416612932e3", "Quick.sav.gz");
            if (!File.Exists(path)) throw new InvalidOperationException("Missing native checkpoint " + label);
            var game = SaveGameService.LoadState(path, factory);
            var zone = game.ZoneManager.ActiveZone;
            var pack = game.Player.GetPart<InventoryPart>();
            var still = zone.GetReadOnlyEntities().Single(e => e.ID == "15138");
            var box = zone.GetReadOnlyEntities().Single(e => e.ID == "15190");
            var flask = pack.Objects.Single(e => e.ID == "9873").GetPart<LiquidVesselPart>();
            var fuel = zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "Torch" &&
                e.GetPart<ThermalPart>()?.IsAflame == true).Select(e => e.GetPart<FuelPart>().FuelMass).ToArray();
            var stock = box.GetPart<ContainerPart>().Contents.Where(e => e.BlueprintName == "FireClay").Select(e => e.ID).ToArray();
            snapshots.Add(new {
                label, tick = game.TurnManager.TickCount, position = zone.GetEntityPosition(game.Player).ToString(), still = still.ID,
                box = box.ID, linked = still.GetPart<FieldPickupPlanPart>()?.Storage == box, stock, fuel, mire = flask.Volume,
                flasks = pack.Objects.Where(e => e.HasPart<LiquidVesselPart>()).Select(e => new {
                    e.ID, Liquid = e.GetPart<LiquidVesselPart>().LiquidId, e.GetPart<LiquidVesselPart>().Volume
                }).ToArray(),
                packClay = pack.Objects.Count(e => e.BlueprintName == "FireClay")
            });
        }
        File.WriteAllText(Path.Combine(work, "save-graph.json"), JsonConvert.SerializeObject(snapshots, Formatting.Indented));
    }
}
