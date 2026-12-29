using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexPickupTermsAudit
{
    const string Work = "/Users/steven/coo-verification/runs/PickupTerms20261130";
    const string Merchant = "50e670c30b6d48feb82756df64bd1cbc";
    const string Field = "c6079358f8fc4e4d83fd8416612932e3";

    public static void Verify()
    {
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var labels = new[] { ("merchant-start", Merchant), ("merchant-read", Merchant), ("merchant-booked", Merchant),
            ("merchant-loaded", Merchant), ("merchant-paid", Merchant), ("merchant-paid-continued", Merchant),
            ("field-start", Field), ("field-read", Field), ("field-booked", Field), ("field-ready", Field),
            ("field-paid", Field), ("field-repaired", Field), ("field-continued", Field),
            ("daily-start", Field), ("daily-read", Field) };
        var results = labels.Where(x => File.Exists(Path.Combine(Work, x.Item1, x.Item2, "Quick.sav.gz"))).Select(entry =>
        {
            var (label, game) = entry;
            var state = SaveGameService.LoadState(Path.Combine(Work, label, game, "Quick.sav.gz"), factory);
            var zone = state.ZoneManager.ActiveZone;
            var player = state.Player;
            object detail;
            if (game == Merchant)
            {
                var buyer = MorrowfastSceneRuntime.FindOwner(zone, "southern-food-vendor");
                var order = buyer.GetPart<MerchantPickupPart>();
                var owners = new[] { player, buyer, order.Worker, order.LoadingPost };
                detail = new { buyer = buyer.ID, porter = order.Worker.ID, phase = order.Phase.ToString(),
                    order.OrderID, order.Escrow, order.Fare, order.Price, order.Payout,
                    buyerPurse = TradeSystem.GetDrams(buyer), workerPurse = TradeSystem.GetDrams(order.Worker),
                    workerAt = zone.GetEntityPosition(order.Worker).ToString(), buyerAt = zone.GetEntityPosition(buyer).ToString(),
                    stock = owners.SelectMany(owner => owner.GetPart<InventoryPart>().Objects
                        .Where(e => e.ID == "71588" || e.BlueprintName == "RoastedLakePerch")
                        .Select(e => new { e.ID, e.BlueprintName, owner = owner.ID, actualOwner = e.GetPart<PhysicsPart>().InInventory?.ID })).ToArray()
                };
            }
            else if (label.StartsWith("daily", StringComparison.Ordinal))
            {
                var buyer = zone.GetReadOnlyEntities().Single(e => e.ID == "33101");
                var order = buyer.GetPart<MerchantPickupPart>();
                var box = zone.GetReadOnlyEntities().Single(e => e.ID == "33206");
                detail = new { order.ScheduleId, order.NextCollectionTick, order.Escrow, order.Payout,
                    purse = TradeSystem.GetDrams(buyer), stock = box.GetPart<ContainerPart>().Contents
                        .Select(e => new { e.ID, count = e.GetPart<StackerPart>()?.StackCount ?? 1 }).ToArray() };
            }
            else
            {
                var r = zone.GetReadOnlyEntities().Single(e => e.ID == "15864");
                var buyer = zone.GetReadOnlyEntities().Single(e => e.ID == "17836");
                var order = zone.GetReadOnlyEntities().Select(e => e.GetPart<PeatWorksClayOrderPart>()).SingleOrDefault(p => p != null);
                detail = new { rig = r.ID, buyer = buyer.ID, repaired = r.GetPart<RepairablePart>()?.Repaired,
                    phase = order?.Phase.ToString(), order?.Escrow, order?.Payout, order?.OrderID, cargo = order?.Cargo?.ID,
                    order?.LoadingX, order?.LoadingY, workerAt = zone.GetEntityPosition(buyer).ToString(),
                    boxStock = zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "CampBox")
                        .SelectMany(e => e.GetPart<ContainerPart>().Contents.Where(i => i.ID == "17870")
                            .Select(i => new { i.ID, owner = e.ID, actualOwner = i.GetPart<PhysicsPart>().InInventory?.ID })).ToArray(),
                    buyerStock = buyer.GetPart<InventoryPart>().Objects.Where(e => e.BlueprintName == "FireClay")
                        .Select(e => new { e.ID, actualOwner = e.GetPart<PhysicsPart>().InInventory?.ID }).ToArray()
                };
            }
            return new { label, zone = zone.ZoneID, tick = state.TurnManager.TickCount, player = player.ID,
                at = zone.GetEntityPosition(player).ToString(), purse = TradeSystem.GetDrams(player),
                hp = player.GetStatValue("Hitpoints"), detail };
        }).ToArray();
        File.WriteAllText(Path.Combine(Work, "pickup-graph.json"), JsonConvert.SerializeObject(results, Formatting.Indented));
    }
}
