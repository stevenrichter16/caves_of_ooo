using System;
using System.Collections;
using System.Linq;
using CavesOfOoo.Core;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        partial void BeginPublicFreightOrder(ref IEnumerator journey) { journey = PublicFreightJourney(); }

        IEnumerator FreightSign()
        {
            var post = FreightOrder.LoadingPost;
            Require(post != null && Zone.GetEntityPosition(post) == (26,15), "original eastern public loading sign");
            foreach (var stance in new[] { (25,14), (26,14), (26,15), (27,15) })
            {
                _westBridgeStop = null;
                yield return WestBridgeWalk(stance.Item1, stance.Item2, "freight-public-sign");
                if (_westBridgeStop != null)
                {
                    FreightObserve("sign stance unavailable");
                    if (Player.GetStatValue("Hitpoints") <= 12) break;
                    continue;
                }
                yield return AllotmentMenu(post);
                var rows = DeliveryRows();
                var handoff = rows.SingleOrDefault(a => !a.IsDisabled && a.Command?.StartsWith("MerchantHandoff|", StringComparison.Ordinal) == true);
                _observations.Add(new {phase = "freight-sign-menu", tick = Tick, at = (At.X, At.Y).ToString(), sign = post.ID,
                    fish = FreightFish?.ID, rows = rows.Select(a => new { a.Display, a.Hint, a.Command, a.DisabledReason }).ToArray()});
                WriteReport();
                if (handoff == null) { yield return CloseNormal(); continue; }
                yield return Capture("freight-sign-offer");
                yield return Paid(MenuAction(handoff.Command), "local", "freight-book-public-loading-sign");
                yield break;
            }
            _westBridgeStop = "The original sign had no reachable, payable quote for the carried perch.";
        }

        IEnumerator FreightBridgeStance()
        {
            var order = FreightOrder;
            bool CanObserveBothLanes(Cell c) => c.X == 25 && Math.Abs(c.Y - 14) <= 1
                && (c.X != order.LandingX || c.Y != order.LandingY);
            yield return WestBridgeWalkTo(CanObserveBothLanes, "freight-stand-clear-of-the-sign-landing");
        }

        IEnumerator FreightSpendBoards()
        {
            yield return WestBridgeCraftBox("freight");
            if (_westBridgeStop != null) yield break;
            bool boxed = BayMatches(true) && Packed("SalvagedTimber") == 0 && WestBridgeCarried(_westBridgeBoxId) != null;
            FreightObserve("four real boards became the new packed camp box");
            Check("freight_timed_box", boxed);
            if (!boxed) _westBridgeStop = "Expected four-board camp box was unavailable after the later lift.";
        }

        IEnumerator PublicFreightJourney()
        {
            string cargo = FreightFish.ID;
            yield return TravelSurface(MorrowfastSceneRuntime.ZoneID);
            var order = FreightOrder;
            Require(order != null && order.Worker?.ID == "morrowfast-owner:west-bank-courier"
                && order.Phase == MerchantPickupPhase.Ready && BayMatches(false) && FreightFish?.ID == cargo,
                "original active town, actual buyer and courier, paid fish and unchanged bridge");
            int buyerCash = TradeSystem.GetDrams(FreightBuyer), workerCash = TradeSystem.GetDrams(order.Worker);
            yield return FreightSign();
            string id = order.OrderID;
            int held = order.Price + order.Fare;
            bool booked = _westBridgeStop == null && !string.IsNullOrEmpty(id) && FreightPending(id, cargo, held)
                && order.Price > 0 && order.Fare > 0 && Packed(FreightItem) == 0
                && TradeSystem.GetDrams(FreightBuyer) == buyerCash - held && TradeSystem.GetDrams(order.Worker) == workerCash;
            FreightObserve("after the actual sign handoff and buyer funding");
            Check("freight_order_reserved", booked);
            if (!booked) yield break;
            yield return FreightBridgeStance();
            if (_westBridgeStop != null) { FreightObserve("booked, bridge approach unavailable"); yield break; }
            Require(FreightPending(id, cargo, held) && PeatNear(BayDeck), "arrived in reach before empty-handed Mira reached the central bay");
            yield return WestBridgeBank("freight-reserved");
            string fork = _cutbankComparisonSave, hash = _checkpointHash, meta = HashFile(HydroMetadataPath(fork));
            int forkTick = Tick, forkX = At.X, forkY = At.Y;
            var workerStart = Zone.GetEntityPosition(order.Worker);
            string water = RiverReceipt();

            yield return BayAction(MorrowfastBridgeBay.LiftCommand, "freight-early-lift");
            int early = Tick, waits = 0, stationary = 0;
            var previous = Zone.GetEntityPosition(order.Worker);
            for (; waits < 24 && FreightPending(id, cargo, held); waits++)
            {
                yield return FreightWait("watch-uncollected-sign-lot");
                var now = Zone.GetEntityPosition(order.Worker);
                stationary = previous == now ? stationary + 1 : 0;
                if (previous != now || waits % 5 == 0) FreightObserve("early opening, wait " + (waits + 1));
                previous = now;
            }
            bool delayed = waits == 24 && Tick > early && stationary >= 4 && BayMatches(true) && RiverReceipt() == water
                && FreightPending(id, cargo, held) && Packed("SalvagedTimber") == 4 && order.Payout == 0
                && order.Note?.IndexOf("clear loading", StringComparison.OrdinalIgnoreCase) >= 0;
            FreightObserve("early opening, waited for pickup with real order still in escrow");
            Check("freight_early_delay", delayed);
            if (!delayed) yield break;
            yield return Capture("freight-early-held");
            yield return WestBridgeBank("freight-open-held");
            string stalled = _cutbankComparisonSave, stalledHash = _checkpointHash, stalledMeta = HashFile(HydroMetadataPath(stalled));
            var stalledAt = Zone.GetEntityPosition(order.Worker);
            int stalledTick = Tick;
            yield return RestoreAcidFork(stalled, stalledHash, stalledMeta);
            bool stillHeld = Tick == stalledTick && BayMatches(true) && Packed("SalvagedTimber") == 4
                && FreightPending(id, cargo, held) && Zone.GetEntityPosition(FreightOrder.Worker) == stalledAt;
            Check("freight_delay_reload", stillHeld);
            if (!stillHeld) yield break;
            yield return BayAction(MorrowfastBridgeBay.RelayCommand, "freight-relay");
            Require(BayMatches(false) && RiverReceipt() == water && Packed("SalvagedTimber") == 1, "three sound boards returned to the same river crossing");
            yield return FreightSettle("relay", id, cargo, buyerCash, workerCash);
            if (_westBridgeStop != null) yield break;

            yield return RestoreAcidFork(fork, hash, meta);
            order = FreightOrder;
            bool replayed = Tick == forkTick && At.X == forkX && At.Y == forkY && BayMatches(false) && RiverReceipt() == water
                && Packed("SalvagedTimber") == 1 && FreightPending(id, cargo, held)
                && Zone.GetEntityPosition(order.Worker) == workerStart && TradeSystem.GetDrams(order.Worker) == workerCash
                && TradeSystem.GetDrams(FreightBuyer) == buyerCash - held;
            FreightObserve("same F5 contract before either lift");
            Check("freight_order_replayed", replayed);
            if (!replayed) yield break;
            int watched = 0;
            while (watched < 80 && order.Phase == MerchantPickupPhase.Collecting)
            {
                yield return FreightWait("watch-mira-cross-for-pickup");
                watched++;
                FreightObserve("intact bridge, wait " + watched);
            }
            bool eastPickup = watched > 0 && order.Phase == MerchantPickupPhase.Carrying && order.OrderID == id && order.Cargo?.ID == cargo
                && Zone.GetEntityPosition(order.Worker).x > 24 && Zone.GetEntityCell(order.Worker)?.IsVisible == true
                && Owns(order.Worker, order.Cargo) && !Owns(order.LoadingPost, order.Cargo) && order.Escrow == held && order.Payout == 0;
            Check("freight_east_pickup", eastPickup);
            if (!eastPickup) yield break;
            yield return BayAction(MorrowfastBridgeBay.LiftCommand, "freight-late-lift");
            Require(BayMatches(true) && RiverReceipt() == water && Packed("SalvagedTimber") == 4, "later lift paid the original three boards");
            yield return FreightSpendBoards();
            if (_westBridgeStop != null) yield break;
            yield return FreightSettle("timed", id, cargo, buyerCash, workerCash);
            if (_westBridgeStop != null) yield break;
            yield return WestBridgeCampReturn("freight");
        }
    }
}
