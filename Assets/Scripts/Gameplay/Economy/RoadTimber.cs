using System.Collections.Generic;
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

        // Describe the published crossings, never a worker's live itinerary.
        // Read both walks from Sill so an arrival names the edge it comes through.
        static string Crossing(IReadOnlyList<TravelPoint> walk, bool home)
        {
            int step = home ? -1 : 1, i = home ? walk.Count - 1 : 0;
            int end = home ? 0 : walk.Count - 1;
            if (walk.Count < 2 || walk[i].ZoneID != TradeFounding.Sill || walk[end].ZoneID != TradeFounding.Quillhold)
                return null;
            while (walk[i + step].ZoneID == TradeFounding.Sill) i += step;
            var at = walk[i];
            // A corner tile can lead out in either of two directions.
            if (!TravelPlanner.TryDirection(at, walk[i + step], out var edge)) return null;
            bool across = edge is GroundExits.North or GroundExits.South;
            int position = across ? at.X : at.Y, length = across ? Zone.Width : Zone.Height;
            int offset = position - length / 2;
            string side = edge.ToString().ToLowerInvariant() + " edge";
            if (offset == 0) return "middle of the " + side;
            string toward = across ? (offset < 0 ? "west" : "east") : (offset < 0 ? "north" : "south");
            int corner = System.Math.Min(position, length - 1 - position);
            if (corner == 0) return $"{side}, at its {toward} end";
            int steps = System.Math.Min(corner, System.Math.Abs(offset));
            string count = steps == 1 ? "one step" : steps + " steps";
            return steps == corner ? $"{side}, {count} from its {toward} end" : $"{side}, {count} {toward} of center";
        }

        internal static string Directions(EstablishedRoad road)
        {
            string outward = Crossing(road.Outward, false), home = Crossing(road.Home, true);
            if (outward == null || home == null) return null;
            return outward == home
                ? $"Our Quillhold porter usually crosses both ways at the {outward}."
                : $"We usually leave for Quillhold by the {outward}. Back by the {home}.";
        }

        internal static string AtCounter(Entity shop)
        {
            if (shop?.SpatialZone?.ZoneID != TradeFounding.Sill || shop.BlueprintName != "Provisioner") return null;
            var world = TurnManager.World;
            var line = world?.Parts.OfType<TradeServicePart>().FirstOrDefault(p =>
                p.Home == shop && p.ServiceID == TradeFounding.FirstRoad && p.AllowDiversion);
            if (line?.Worker == null)
                return world?.GetProperty("RoadHold:" + TradeFounding.FirstRoad) == nameof(RoadHold.Danger)
                    ? "We couldn't find a safe way to Quillhold. I have no porter on that road."
                    : "I haven't a porter on the Quillhold road.";

            int now = WorldClock.CurrentTick, tick = shop.GetIntProperty(Last, -1);
            string receipt = tick >= 0 && tick <= now
                ? $"{RoadReadout.ReceiptTime(tick, TradeFounding.Sill)}. I bought two lengths from a roadside box on the Quillhold run. " : "";
            if (line.Paused || line.NextTick < 0 || line.Interval <= 0
                || world.GetPart<JourneySchedulePart>() is not { StopNewDepartures: false }
                || line.RoadID != TradeFounding.FirstRoad || world.GetPart<EstablishedRoadPart>() is not { } roads
                || !roads.TryGet(line.RoadID, out var road) || road.WorldSeed != WorldLocationContext.For(shop.SpatialZone)?.WorldSeed
                || road.PolicyVersion != WalkPlan.PolicyVersion || Directions(road) is not { } directions)
                return receipt + "The Quillhold run's on hold.";
            if (line.Hold != ServiceHold.None)
                return receipt + (line.Hold is ServiceHold.Passage or ServiceHold.MissingRoad
                    ? "We couldn't find a way through to Quillhold last time. Best wait for word."
                    : "We missed the last Quillhold run. I can't promise a porter.");
            if (shop.GetPart<InventoryPart>().Objects.Any(i => i.BlueprintName == Timber))
                return receipt + "I've wood on hand. I'll ask for more when it's gone.";
            if (WorkEscrowPart.Spendable(shop) < CounterPrice)
                return receipt + "I'm short of coin. I can't pay for timber today.";

            bool booked = line.LastTick >= 0 && line.LastTick <= now && !string.IsNullOrEmpty(line.LastOrderID);
            int asked = booked && tick < line.LastTick ? shop.GetIntProperty(Asked, -1) : -1;
            if (asked == 2) return receipt + "The porter already had wood last time. I didn't ask for more.";
            string request = asked switch
            {
                1 => $"{RoadReadout.ReceiptTime(line.LastTick, TradeFounding.Sill)}. I asked for two sound lengths of timber on that run.",
                0 => "I didn't ask for timber last time. I'll ask for two lengths if I'm still short.",
                _ => "When I'm short, I ask for two sound lengths of timber on the next run."
            };
            if (booked && line.NextTick > now)
                request += $" Next chance to leave is {RoadReadout.ReceiptTime(line.NextTick, TradeFounding.Sill)}.";
            if (world.GetPart<RoadWearPart>() is { Disabled: false }) directions += " Look for boot marks.";
            return receipt + request + "\n" + directions;
        }
    }
}
