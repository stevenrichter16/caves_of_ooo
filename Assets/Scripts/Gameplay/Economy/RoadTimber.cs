using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // Sill's porter can bring a pair back for resale. The request travels with
    // the worker. No remote shelf or purse lookup when passing a player's box.
    internal static class RoadTimber
    {
        const string Timber = "SalvagedTimber";
        const string Request = "RoadTimber.Request", Lot = "RoadTimber.Lot", Last = "RoadTimber.Received";
        const string Asked = "RoadTimber.Asked";
        const int CounterPrice = 3;

        static bool EmptyShelf(Entity buyer) => buyer?.SpatialZone?.ZoneID == TradeFounding.Sill
            && buyer.BlueprintName == "Provisioner" && MerchantStockService.CounterAvailable(buyer)
            && WorkEscrowPart.Spendable(buyer) >= CounterPrice
            && !buyer.GetPart<InventoryPart>().Objects.Any(i => i.BlueprintName == Timber);

        internal static void Order(TradeServicePart line)
        {
            var worker = line.Worker;
            if (line.ServiceID != TradeFounding.FirstRoad || !line.AllowDiversion
                || worker?.GetPart<FreightStopsPart>() is not { } stops || stops.Home != line.Home
                || stops.DutyID != line.LastOrderID || !CommercialExchange.Beside(worker, line.Home)) return;
            // A prior load blocks a fresh purchase. In particular, an old
            // save can contain personal boards with no supplier receipt.
            bool loaded = worker.GetPart<InventoryPart>().Objects.Any(i => i.BlueprintName == Timber);
            bool asked = !loaded && EmptyShelf(line.Home);
            worker.Properties[Request] = asked ? stops.DutyID : "";
            // The shop can speak about its last instruction, never about a
            // worker's whereabouts or an unseen purchase out on the road.
            line.Home.SetIntProperty(Asked, loaded ? 2 : asked ? 1 : 0);
        }

        internal static bool Requested(Entity worker, FreightStopsPart stops) =>
            stops != null && !string.IsNullOrEmpty(stops.DutyID) && worker.GetProperty(Request) == stops.DutyID;

        internal static bool Interested(Entity worker, FreightStopsPart stops) =>
            stops == null || !stops.AllowDiversion || stops.ReturnUse != TradeFounding.Records
            || !worker.Properties.ContainsKey(Request) || Requested(worker, stops);

        internal static string OnRoad(Entity worker, FreightStopsPart stops)
        {
            if (!worker.Properties.ContainsKey(Request) || worker.GetPart<InventoryPart>() is not { } pack) return "";
            if (worker.GetProperty(Lot) is { Length: > 0 } id
                && pack.Objects.Any(i => i.ID == id && i.BlueprintName == Timber && BarterDeal.Units(i) == 2))
                return " Hauling timber for Sill.";
            return Requested(worker, stops) && !pack.Objects.Any(i => i.BlueprintName == Timber)
                ? " Looking for two sound lengths of timber for Sill." : "";
        }

        internal static void Remember(Entity worker, Entity lot, InventoryTransaction tx)
        {
            if (Requested(worker, worker.GetPart<FreightStopsPart>()))
                tx.AfterCommit(() => worker.Properties[Lot] = lot.ID);
        }

        // Settle separately, after the freight release. A veto or a stocked
        // shop leaves the boards in the worker's pack for a later visit.
        internal static bool Unload(Entity worker, Entity shop)
        {
            if (worker?.GetProperty(Lot) is not { Length: > 0 } id
                || worker.GetPart<InventoryPart>() is not { } pack || !EmptyShelf(shop)) return false;
            var boards = pack.Objects.FirstOrDefault(i => i.ID == id);
            var shelf = shop.GetPart<InventoryPart>();
            bool Here() => worker.GetProperty(Lot) == id && worker.GetPart<InventoryPart>() == pack
                && shop.GetPart<InventoryPart>() == shelf && CommercialExchange.Beside(worker, shop)
                && CommercialExchange.Willing(worker, shop) && !worker.HasPart<JourneyPart>()
                && MerchantStockService.CounterAvailable(shop) && WorkEscrowPart.Spendable(shop) >= CounterPrice
                && boards?.ID == id && boards.BlueprintName == Timber && BarterDeal.Units(boards) == 2
                && !boards.HasEffect<FrozenEffect>() && PreparationRecipeService.SoundTimberReady(boards)
                && LooseStock.IsFree(boards) && !boards.HasPart<CommercialLotPart>() && !boards.HasPart<CargoPermitPart>();
            bool Ready() => Here() && EmptyShelf(shop) && WorldResourceActions.Carried(worker, boards, false)
                && pack.Objects.Count(o => o.ID == id) == 1;
            return Ready() && BusinessAction.Try(tx =>
            {
                if (!tx.TryClaim(boards, shop, "TimberCounter")
                    || !CommercialExchange.Consent(worker, shop, boards, CounterPrice) || !Ready()
                    || !CommercialExchange.MoveExact(worker, shop, boards, tx)) return false;
                tx.DeferCurrencyTransfer(shop, worker, CounterPrice);
                tx.BeforeCommit(() => Here() && LocalLabor.Fits(shelf) && !pack.Objects.Contains(boards)
                    && shelf.Objects.Count(o => o.BlueprintName == Timber) == 1
                    && CommercialStock.Read(shop, Timber).Offers(boards, 2));
                tx.AfterCommit(() =>
                {
                    worker.Properties.Remove(Lot);
                    shop.SetIntProperty(Last, WorldClock.CurrentTick);
                });
                return true;
            });
        }

        internal static string AtCounter(Entity shop)
        {
            if (shop?.SpatialZone?.ZoneID != TradeFounding.Sill || shop.BlueprintName != "Provisioner") return null;
            var line = TurnManager.World?.Parts.OfType<TradeServicePart>().FirstOrDefault(p =>
                p.Home == shop && p.ServiceID == TradeFounding.FirstRoad && p.AllowDiversion);
            if (line?.Worker == null) return "I haven't a porter on the Quillhold road.";
            int tick = shop.GetIntProperty(Last, -1);
            string receipt = tick >= 0 && tick <= WorldClock.CurrentTick
                ? $"{RoadReadout.ReceiptTime(tick, TradeFounding.Sill)}. I bought two lengths from a roadside box on the Quillhold run. " : "";
            if (line.Paused || line.NextTick < 0)
                return receipt + "That run's on hold.";
            if (shop.GetPart<InventoryPart>().Objects.Any(i => i.BlueprintName == Timber))
                return receipt + "I've wood on hand. I'll ask for more when it's gone.";
            if (WorkEscrowPart.Spendable(shop) < CounterPrice)
                return receipt + "I'm short of coin. I can't pay for timber today.";
            if (shop.GetIntProperty(Asked, -1) == 2 && tick < line.LastTick)
                return receipt + "The porter already had wood last time. I didn't ask for more.";
            string request = shop.GetIntProperty(Asked, -1) switch
            {
                1 when tick < line.LastTick && line.Hold == ServiceHold.None => "I asked for two sound lengths of timber on the last run.",
                0 when line.Hold == ServiceHold.None => "I didn't ask for timber last time. I'll ask for two lengths if I'm still short.",
                _ => "When I'm short, I ask for two sound lengths of timber on the next run."
            };
            return receipt + request + " Look for boot marks east toward Quillhold.";
        }
    }
}
