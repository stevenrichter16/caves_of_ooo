using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexLoadingVergeAudit
{
    const string Work = "/Users/steven/coo-verification/runs/TradeLoadingVerge20261130";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";

    public static void Verify()
    {
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var labels = new[] { "packed-start", "installed", "survey", "agreement", "booked", "carrying", "carrying-continued", "delivered", "paid", "continued" };
        var snapshots = labels.Where(label => File.Exists(Path.Combine(Work, label, Game, "Quick.sav.gz"))).Select(label =>
        {
            var state = SaveGameService.LoadState(Path.Combine(Work, label, Game, "Quick.sav.gz"), factory);
            var zone = state.ZoneManager.ActiveZone;
            var player = state.Player;
            var buyer = zone.GetReadOnlyEntities().Single(e => e.ID == "33101");
            var box = zone.GetReadOnlyEntities().Concat(player.GetPart<InventoryPart>().Objects).Single(e => e.ID == "33206");
            var order = buyer.GetPart<MerchantPickupPart>();
            var stock = buyer.GetPart<MerchantStockPart>();
            return new {
                label, tick = state.TurnManager.TickCount, zone = zone.ZoneID, at = zone.GetEntityPosition(player).ToString(),
                playerPurse = TradeSystem.GetDrams(player), buyerPurse = TradeSystem.GetDrams(buyer),
                buyerAt = zone.GetEntityPosition(buyer).ToString(), workerPurse = TradeSystem.GetDrams(order.Worker), workerAt = zone.GetEntityPosition(order.Worker).ToString(), workerHP = order.Worker.GetStatValue("Hitpoints"), playerHP = player.GetStatValue("Hitpoints"),
                order.Worker.ID, order.OrderID, phase = order.Phase.ToString(), order.ScheduleId, order.NextCollectionTick, order.NextScheduleCheck,
                order.ScheduleNote, order.DailyReturn, order.ScheduleX, order.ScheduleY, order.SchedulePlacement,
                boxPlacement=box.GetPart<PackableFixturePart>().PlacementSerial, boxHp=box.GetPart<DestructiblePart>().HP,
                boxAt=zone.GetEntityCell(box)==null ? null : zone.GetEntityPosition(box).ToString(),
                boxInPack=player.GetPart<InventoryPart>().Objects.Contains(box), order.Escrow, order.Price, order.Fare, order.Payout, cargo = order.Cargo?.ID,
                boxPiles = box.GetPart<ContainerPart>().Contents.Select(Facts).ToArray(),
                playerMoss = Moss(player), porterMoss = Moss(order.Worker), buyerMoss = Moss(buyer),
                specials = stock?.Specials.Select(Facts).ToArray(), stock?.Generation, stock?.LastSpecialTick
            };
        }).ToArray();
        File.WriteAllText(Path.Combine(Work, "trade-graph.json"), JsonConvert.SerializeObject(snapshots, Formatting.Indented));

        static object[] Moss(Entity owner) => owner.GetPart<InventoryPart>().Objects.Where(e => e.BlueprintName == "FireMoss").Select(Facts).ToArray();
        static object Facts(Entity item) => new { item.ID, item.BlueprintName, display = item.GetDisplayName(), count = item.GetPart<StackerPart>()?.StackCount ?? 1 };
    }
}
