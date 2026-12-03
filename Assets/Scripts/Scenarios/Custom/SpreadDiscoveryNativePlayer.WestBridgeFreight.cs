using System;
using System.Collections;
using System.Linq;
using CavesOfOoo.Core;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        bool _bridgeFreight, _freightSupplyOnly;
        string _freightDirectory, _freightSave, _freightMeta;
        const string FreightItem = "LakePerch";
        const string BridgeFreightIntent = "Buy one raw perch in Tine. At Morrowfast's loading sign, compare lifting before Mira picks up the order with letting her cross before taking the boards for camp.";
        const string BridgeFreightLimits = "Guided local and atlas walking, Tine stock scouted in this save, and a replay of the same signed order. The perch stays at the east-side sign until Mira collects it. The comparison measures paid turns and records exact custody.";
        string BridgeFreightMode => _freightSupplyOnly ? "ordinary-bridge-freight-supply" :
            _freightSave != null ? "ordinary-bridge-freight-resume" : "ordinary-bridge-freight";
        string[] BridgeFreightChecks
        {
            get
            {
                var start = _freightSave == null ? new[] { "ordinary_start", "freight_original", "freight_bought", "freight_packed_reload" }
                    : new[] { "ordinary_start", "freight_packed_reload" };
                if (_freightSupplyOnly) return start;
                return start.Concat(new[] { "freight_order_reserved", "freight_early_delay", "freight_delay_reload",
                    "freight_relay_received", "freight_relay_paid", "freight_order_replayed", "freight_east_pickup",
                    "freight_timed_box", "freight_timed_received", "freight_timed_paid", "west_bridge_freight_camp_return" }).ToArray();
            }
        }
        bool BridgeFreightEvidence => (_freightSave != null || new[] { "freight-fish-quote", "freight-fish-packed" }.All(HasYardCapture))
            && (_freightSupplyOnly || new[] { "freight-sign-offer", "freight-early-lift", "freight-early-held", "freight-relay",
                "freight-relay-pay", "freight-late-lift", "freight-timed-pay", "west-bridge-freight-camp-return" }.All(HasYardCapture));

        public void InitializeBridgeFreight(ScenarioContext context, bool supplyOnly = false)
        {
            _bridgeFreight = true;
            _freightSupplyOnly = supplyOnly;
            InitializeWestBridge(context);
        }

        public void InitializeBridgeFreightFromPacked(ScenarioContext context, string directory, string binarySha, string metadataSha)
        {
            _freightDirectory = directory;
            _freightSave = binarySha;
            _freightMeta = metadataSha;
            InitializeBridgeFreight(context);
        }

        Entity FreightBuyer => MorrowfastSceneRuntime.FindOwner(Zone, "southern-food-vendor");
        MerchantPickupPart FreightOrder => FreightBuyer?.GetPart<MerchantPickupPart>();
        static int FreightUnits(Entity owner, string blueprint) => owner.GetPart<InventoryPart>().Objects
            .Where(i => i.BlueprintName == blueprint && Owns(owner, i)).Sum(Units);
        Entity FreightFish => Player.GetPart<InventoryPart>().Objects.SingleOrDefault(i => i.BlueprintName == FreightItem && Owns(Player, i));
        bool FreightPacked() => Zone.ZoneID == TineCompositionPlan.ZoneID && Packed(FreightItem) == 1
            && Packed("SalvagedTimber") == 1 && WestBridgeCarried("10179") != null;

        void FreightObserve(string stage)
        {
            var order = FreightOrder;
            var pack = Player.GetPart<InventoryPart>();
            var worker = order?.Worker;
            var fish = order?.Cargo;
            _observations.Add(new { phase = "west-bridge-public-freight", stage, tick = Tick, world = WorldClock.CurrentTick,
                mapInputs = _mapSteps, localInputs = _localInputs, zone = Zone.ZoneID, at = (At.X,At.Y).ToString(),
                hp = Player.GetStatValue("Hitpoints"), player = Player.ID, playerPurse = TradeSystem.GetDrams(Player),
                fishPacked = Packed(FreightItem), timber = Packed("SalvagedTimber"), boxes = Packed("CampBox"), weight = pack.GetCarriedWeight(),
                id = order?.OrderID, orderPhase = order?.Phase.ToString(), sign = order?.LoadingPost?.ID,
                landing = order == null ? null : (order.LandingX, order.LandingY).ToString(), worker = worker?.ID,
                workerAt = worker == null ? null : Zone.GetEntityPosition(worker).ToString(), workerVisible = worker != null && Zone.GetEntityCell(worker)?.IsVisible == true,
                workerPurse = worker == null ? (int?)null : TradeSystem.GetDrams(worker), buyer = FreightBuyer?.ID,
                buyerAt = FreightBuyer == null ? null : Zone.GetEntityPosition(FreightBuyer).ToString(),
                buyerPurse = FreightBuyer == null ? (int?)null : TradeSystem.GetDrams(FreightBuyer), cargo = fish?.ID,
                owner = fish?.GetPart<PhysicsPart>()?.InInventory?.ID, price = order?.Price, fare = order?.Fare,
                held = order?.Escrow, availablePay = order?.Payout, note = order?.Note, stop = _westBridgeStop,
                lifted = BayDeck?.GetPart<MorrowfastPropPart>()?.MiddleBayLifted });
            WriteReport();
        }

        IEnumerator FreightPurchase()
        {
            yield return TravelSurface(TineCompositionPlan.ZoneID);
            var sellers = Zone.GetReadOnlyEntities().Where(e => (e.ID == "31041" || e.ID == "31180")
                    && e.HasPart<TraderPart>() && e.HasPart<ConversationPart>() && e.GetStatValue("Hitpoints") > 0)
                .OrderBy(e => SpatialQuery.Distance(Zone, Player, e)).ToArray();
            foreach (var seller in sellers)
            {
                var lot = TradeSystem.GetTraderStock(seller).FirstOrDefault(i => i.BlueprintName == FreightItem && Owns(seller, i));
                if (lot == null) continue;
                _westBridgeStop = null;
                yield return WestBridgeApproach(seller, "freight-tine-seller");
                if (_westBridgeStop != null) { FreightObserve("seller approach interrupted"); continue; }
                yield return Chat(seller);
                yield return Choice(c => c.Actions?.Any(a => a.Key == "StartTrade") == true);
                var ui = _input.TradeUI;
                Require(State == "TradeOpen" && ReferenceEquals(Field(ui, "_trader"), seller), "opened this actual fish seller");
                if (!ui.IsDealMode) yield return Tap(Key.D);
                Require(ui.IsDealMode, "native splitting and barter screen");
                int shelf = FreightUnits(seller, FreightItem), cash = TradeSystem.GetDrams(Player), till = TradeSystem.GetDrams(seller);
                yield return WestBridgeMarkTradeRow(lot, true, 1);
                Entity payment = null;
                if (_westBridgeStop == null && ui.Deal.Refusal() != null)
                {
                    // Ordinary owned trade goods; leave the bridge board and original hatchet intact.
                    foreach (string bp in new[] { "ChoirIron", "PeatMalletHeadComponent" })
                    {
                        var good = Player.GetPart<InventoryPart>().Objects.FirstOrDefault(i => i.BlueprintName == bp && Owns(Player, i));
                        if (good == null || !TradeSystem.CanBeTraded(good, Player, seller, "Sell")) continue;
                        int credit = TradeSystem.GetSellPrice(good, TradeSystem.GetTradePerformance(Player), seller, 1);
                        if (ui.Deal.TakeValue - credit > (ui.Deal.Tender == TenderKind.Drams ? cash : 0)) continue;
                        payment = good;
                        yield return WestBridgeMarkTradeRow(good, false, 1);
                        break;
                    }
                }
                int oldGoods = payment == null ? 0 : FreightUnits(Player, payment.BlueprintName);
                int shelfGoods = payment == null ? 0 : FreightUnits(seller, payment.BlueprintName);
                int debit = ui.Deal.DramsFromPlayer - ui.Deal.DramsToPlayer;
                string refusal = ui.Deal.Refusal();
                _observations.Add(new { phase = "freight-native-price", tick = Tick, seller = seller.ID, at = Zone.GetEntityPosition(seller).ToString(),
                    wholeStack = lot.ID, shelf, quantity = ui.Deal.Taking(lot), chosenGood = payment?.ID, good = payment?.BlueprintName,
                    tender = ui.Deal.Tender.ToString(), asking = ui.Deal.TakeValue, credit = ui.Deal.GiveValue, debit, cash, till, refusal, stop = _westBridgeStop });
                WriteReport();
                if (_westBridgeStop != null || refusal != null) { yield return CloseNormal(); continue; }
                yield return Tap(Key.O);
                Require((bool)Field(ui, "_confirmDeal") && (bool)Field(ui, "_confirmActive"), "real fish purchase confirmation");
                yield return Capture("freight-fish-quote");
                yield return Tap(Key.Y);
                bool purchased = FreightPacked() && FreightUnits(seller, FreightItem) == shelf - 1 && TradeSystem.GetDrams(Player) == cash - debit
                    && TradeSystem.GetDrams(seller) == till + debit && (payment == null || FreightUnits(Player, payment.BlueprintName) == oldGoods - 1
                        && FreightUnits(seller, payment.BlueprintName) == shelfGoods + 1);
                _observations.Add(new { phase = "freight-native-purchase", tick = Tick, seller = seller.ID, newFish = FreightFish?.ID,
                    shelfAfter = FreightUnits(seller, FreightItem), playerAfter = TradeSystem.GetDrams(Player), merchantAfter = TradeSystem.GetDrams(seller),
                    paidUnits = payment == null ? 0 : oldGoods - FreightUnits(Player, payment.BlueprintName), actualStatus = ui.StatusMessage, purchased });
                yield return CloseNormal();
                Check("freight_bought", purchased);
                if (!purchased) { _westBridgeStop = "The native trade did not conserve the goods and drams."; yield break; }
                yield return Capture("freight-fish-packed");
                yield return WestBridgeBank("freight-packed-fish");
                yield break;
            }
            _westBridgeStop = "Neither scouted Tine merchant offered an affordable, reachable raw perch.";
            FreightObserve("purchase unavailable");
            Check("freight_bought", false);
        }

        IEnumerator FreightWait(string label)
        {
            yield return Paid(Tap(Key.Period), "local", "freight-" + label);
        }

        bool FreightPending(string id, string cargo, int escrow) => FreightOrder?.OrderID == id
            && FreightOrder.Phase == MerchantPickupPhase.Collecting && FreightOrder.Cargo?.ID == cargo && FreightOrder.Seller == Player
            && FreightOrder.Box == FreightOrder.LoadingPost && Owns(FreightOrder.LoadingPost, FreightOrder.Cargo)
            && FreightOrder.Escrow == escrow && FreightOrder.Payout == 0 && Zone.GetEntityPosition(FreightOrder.Worker).x < 24;

        IEnumerator FreightSettle(string arm, string id, string cargo, int buyerCash, int workerCash)
        {
            var order = FreightOrder;
            int start = Tick;
            for (int n = 0; n < 110 && order.Phase is MerchantPickupPhase.Collecting or MerchantPickupPhase.Carrying; n++)
            {
                if (n % 8 == 0) FreightObserve(arm + " watching for receipt");
                yield return FreightWait(arm + "-wait-for-sella");
            }
            bool received = order.OrderID == id && order.Cargo?.ID == cargo && order.Phase == MerchantPickupPhase.Delivered
                && Owns(FreightBuyer, order.Cargo) && !Owns(order.Worker, order.Cargo) && !Owns(order.LoadingPost, order.Cargo)
                && order.Payout == order.Price && order.Escrow == 0 && TradeSystem.GetDrams(order.Worker) == workerCash + order.Fare
                && TradeSystem.GetDrams(FreightBuyer) == buyerCash - order.Price - order.Fare;
            FreightObserve(arm + " first observed receipt after " + (Tick - start) + " ticks");
            Check("freight_" + arm + "_received", received);
            if (!received) { _westBridgeStop = "Receipt, actual buyer custody or paid fare could not be verified."; yield break; }
            yield return WestBridgeApproach(FreightBuyer, "freight-" + arm + "-collect");
            if (_westBridgeStop != null) yield break;
            yield return AllotmentMenu(FreightBuyer);
            var row = DeliveryRows().SingleOrDefault(a => a.Command?.StartsWith("MerchantPickupPay|", StringComparison.Ordinal) == true && !a.IsDisabled);
            Require(row != null, "Sella's actual payment row after delivery");
            int before = TradeSystem.GetDrams(Player), pay = order.Payout;
            _observations.Add(new { phase = "freight-player-pay-offer", arm, tick = Tick, row.Display, row.Hint, amount = pay, before });
            yield return Capture("freight-" + arm + "-pay");
            yield return MenuAction(row.Command);
            yield return CloseNormal();
            bool paid = TradeSystem.GetDrams(Player) == before + pay && pay > 0 && order.Payout == 0 && order.Escrow == 0;
            yield return AllotmentMenu(FreightBuyer);
            paid &= !DeliveryRows().Any(a => a.Command?.StartsWith("MerchantPickupPay|", StringComparison.Ordinal) == true && !a.IsDisabled);
            yield return CloseNormal();
            FreightObserve(arm + " after taking wages");
            Check("freight_" + arm + "_paid", paid);
            if (!paid) { _westBridgeStop = "The merchant settlement did not pay once."; yield break; }
            yield return WestBridgeBank("freight-" + arm + "-paid");
        }

        partial void BeginPublicFreightOrder(ref IEnumerator journey);

        IEnumerator BridgeFreightJourney()
        {
            if (_freightSave == null)
            {
                yield return LoadArchivedCampaignSave("Docs/DesignLab/evidence/2026-12-03-west-bridge/bay-source", "Quick", HydroGame,
                    "19e398513552fb00dea24024c30ee5a5c712629904cd287af61b656f5abf22ae", "01a09ac3bf6b9bd828149e04e4b6b8212015d3122da69599d28ea520af963738");
                bool source = Tick == 8900 && Zone.ZoneID == MorrowfastSceneRuntime.ZoneID && At.X == 21 && At.Y == 14
                    && BayMatches(false) && Packed(FreightItem) == 0 && Packed("SalvagedTimber") == 1
                    && WestBridgeCarried("10179") != null && TradeSystem.GetDrams(Player) == 5 && FreightOrder.Phase == MerchantPickupPhase.Ready;
                Check("freight_original", source);
                if (!source) yield break;
                yield return FreightPurchase();
                if (_westBridgeStop != null) yield break;
                string packed = _cutbankComparisonSave, fish = FreightFish.ID;
                yield return RestoreAcidFork(packed, _checkpointHash, HashFile(HydroMetadataPath(packed)));
                bool retained = FreightPacked() && FreightFish.ID == fish;
                FreightObserve("authenticated F6 with the newly purchased fish");
                Check("freight_packed_reload", retained);
                if (!retained || _freightSupplyOnly) yield break;
            }
            else
            {
                yield return LoadArchivedCampaignSave(_freightDirectory, "campaign-west-bridge-freight-packed-fish", HydroGame, _freightSave, _freightMeta);
                bool packed = Manager.WorldSeed == 65 && Tick > 8900 && FreightPacked();
                _observations.Add(new { phase = "freight-resume-provenance", directory = _freightDirectory, binarySha = _freightSave,
                    metadataSha = _freightMeta, game = HydroGame, packedFishId = FreightFish?.ID, tick = Tick });
                FreightObserve("resumed from archived paid purchase");
                Check("freight_packed_reload", packed);
                if (!packed) yield break;
            }
            IEnumerator order = null;
            BeginPublicFreightOrder(ref order);
            Require(order != null, "the complete native freight comparison is installed");
            yield return order;
        }
    }
}
