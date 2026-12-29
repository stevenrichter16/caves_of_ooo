using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexInkDeskAudit
{
    const string Work = "/Users/steven/coo-verification/runs/MarrowstyeInkPreview20261130";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";

    public static void Verify()
    {
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var labels = new[] { "marrow-arrival", "at-desk-empty", "at-gallery", "got-bill", "ready", "browsed", "prepared", "refused", "used", "continued" };
        var snapshots = labels.Select(label =>
        {
            var state = SaveGameService.LoadState(Path.Combine(Work, label, Game, "Quick.sav.gz"), factory);
            var zone = state.ZoneManager.ActiveZone;
            var player = state.Player;
            var pack = player.GetPart<InventoryPart>();
            var desk = zone.GetReadOnlyEntities().Single(e => e.ID == "14180");
            var worker = desk.GetPart<BotanicalInkDeskPart>().Worker;
            var owner = zone.GetReadOnlyEntities().Single(e => e.ID == "14175");
            var gate = zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "CurationGalleryGate");
            var stock = owner.GetPart<ContainerPart>().Contents.Select(Facts).ToArray();
            var payment = pack.Objects.Where(e => e.BlueprintName is "SootrootPulp" or "PitchpodResin" or "InkVial").Select(Facts).ToArray();
            return new {
                label, tick = state.TurnManager.TickCount, zone = zone.ZoneID,
                at = zone.GetEntityPosition(player).ToString(), hp = player.GetStatValue("Hitpoints"),
                purse = TradeSystem.GetDrams(player), ink = RentalSystem.GetInk(player), worker = worker.ID,
                workerPurse = TradeSystem.GetDrams(worker), desk = desk.ID, source = owner.ID,
                gateClosed = gate.GetPart<DoorPart>().IsClosed, stock, payment
            };
        }).ToArray();
        File.WriteAllText(Path.Combine(Work, "save-graph.json"), JsonConvert.SerializeObject(snapshots, Formatting.Indented));

        static object Facts(Entity item) => new {
            item.ID, item.BlueprintName, count = item.GetPart<StackerPart>()?.StackCount ?? 1,
            ink = item.GetPart<InkVialPart>()?.InkAmount };
    }
}
