using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

public static class CodexSecondBowlHandoffAudit
{
    const string Work = "/Users/steven/coo-verification/runs/SecondBowlBridgeHandoff20261130";
    const string Game = "50e670c30b6d48feb82756df64bd1cbc";
    const string Fish = "71588";

    static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    public static void Verify()
    {
        Check(Application.isBatchMode && Application.dataPath == "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets", "Not the isolated project");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var evidence = new List<object>();
        foreach (string label in new[] { "fixture", "booked", "bridge", "passed-lane", "carrying", "continued", "received", "paid" })
        {
            string path = Path.Combine(Work, label, Game, "Quick.sav.gz");
            if (!File.Exists(path)) continue;
            var state = SaveGameService.LoadState(path, factory);
            var zone = state.ZoneManager.ActiveZone;
            var buyer = MorrowfastSceneRuntime.FindOwner(zone, "southern-food-vendor");
            var post = zone.GetReadOnlyEntities().SingleOrDefault(e => e.ID == "morrowfast-west-bridge-loading-point");
            var mira = zone.GetReadOnlyEntities().Single(e => e.ID == WestBankProduceCourierPart.CourierId);
            var pellCounter = zone.GetReadOnlyEntities().Single(e => e.ID == WestBankProduceOrderPart.PostID);
            var ledger = buyer.GetPart<MerchantPickupPart>();
            var found = new[] { state.Player, buyer, post, mira, pellCounter }.Where(e => e != null && e.HasPart<InventoryPart>())
                .SelectMany(owner => owner.GetPart<InventoryPart>().Objects
                    .Where(item => item.ID == Fish).Select(item => (owner, item))).ToArray();
            Check(found.Length <= 1, "Duplicate fish");
            var carrier = found.FirstOrDefault().owner;
            var exact = found.FirstOrDefault().item;
            var perch = state.ZoneManager.CachedZones["Overworld.2.5.0"].GetReadOnlyEntities().Single(e => e.ID == "58374").GetPart<FishStockPart>();
            var stock = buyer.GetPart<InventoryPart>();
            int roasted = stock.Objects.Count(item => item.BlueprintName == "RoastedLakePerch");
            int drams = TradeSystem.GetDrams(state.Player);
            Check(perch.Available == 6 && perch.Capacity == 7, "Original finite fish supply changed");
            if (exact != null)
                Check(exact.GetPart<PhysicsPart>().InInventory == carrier && exact.GetPart<StackerPart>().StackCount == 1, "Inconsistent original fish custody");
            if (label == "fixture") Check(carrier == state.Player && drams == 15, "Wrong earned fish or starting purse");
            else
            {
                Check(ledger?.Worker == mira && ledger.LoadingPost == post && post != null, "Morrowfast delivery owners changed");
                if (label is "booked" or "bridge" or "passed-lane")
                {
                    Check(carrier == post && exact == ledger.Cargo && ledger.Phase == MerchantPickupPhase.Collecting, "Fish must wait at its original sign");
                    Check(ledger.Payout == 0 && ledger.Escrow == ledger.Price + ledger.Fare && drams == 15, "Premature payout or missing escrow");
                }
                else if (label is "carrying" or "continued")
                {
                    Check(carrier == mira && exact == ledger.Cargo && ledger.Phase == MerchantPickupPhase.Carrying, "Exact fish must remain in Mira's pack");
                    Check(ledger.Payout == 0 && ledger.Escrow == ledger.Price + ledger.Fare && drams == 15, "Carriage must preserve escrow");
                }
                else if (label == "received")
                {
                    Check(ledger.Phase == MerchantPickupPhase.Delivered && ledger.Escrow == 0 && ledger.Payout == 1 && drams == 15, "Receipt must authorize the actual price");
                    Check(carrier == buyer && roasted == 0 || carrier == null && roasted == 1, "Receipt and cooking do not preserve the single serving total");
                }
                else if (label == "paid")
                    Check(ledger.Phase == MerchantPickupPhase.Delivered && ledger.Payout == 0 && ledger.Escrow == 0 && drams == 16 && roasted == 1, "Payment or cooked stock is wrong");
                Check(pellCounter.GetPart<WestBankProduceOrderPart>().PendingCrop == null, "Fish contaminated Pell's other order");
            }
            var (x, y) = zone.GetEntityPosition(state.Player);
            var (mx, my) = zone.GetEntityPosition(mira);
            if (label == "passed-lane") Check((x, y) == (24, 14) && (mx, my) == (24, 13), "The two actors must occupy the two distinct bridge lanes");
            evidence.Add(new { label, tick = state.TurnManager.TickCount, x, y, mx, my, drams, shelfFish = roasted, fish = exact?.ID,
                custodian = carrier?.GetDisplayName(), mark = exact?.GetPart<LocalPorterReservationPart>()?.OrderID,
                orderID = ledger?.OrderID, phase = ledger?.Phase.ToString(), payout = ledger?.Payout, escrow = ledger?.Escrow, price = ledger?.Price, fare = ledger?.Fare,
                miraPurse = TradeSystem.GetDrams(mira), sellaPurse = TradeSystem.GetDrams(buyer),
                note = ledger?.Note, perch.Available, perch.Capacity });
        }
        File.WriteAllText(Path.Combine(Work, "save-graph.json"), JsonConvert.SerializeObject(evidence, Formatting.Indented));
    }
}
