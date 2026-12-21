using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>A spot purchase for a missed freight window. The first seller
    /// to hand over a usable unit earns the delivered price. No reservation
    /// or deposit competes with the next regular departure.</summary>
    public sealed class CounterBidPart : Part, IDescribeQuickWorldState, IMenuStatus, IInventoryActionReceiptOwner
    {
        public string Service, Use, UnitName, WorkName;
        public int Missed = -1, Filled = -1, Purchases, Spent;
        const string Prefix = "CounterBid|";

        internal void Review(TradeServicePart line)
        {
            if (line.Away != ParentEntity || line.Use != Use || line.ServiceID != Service
                || line.Hold is ServiceHold.None or ServiceHold.NoDemand || line.LastTick <= Missed
                || TurnManager.World?.GetPart<JourneySchedulePart>()?.StopNewDepartures != false
                || ForwardStockPart.HasOutstanding(ParentEntity, Use) || CommercialNeed.Inbound(ParentEntity, Use) != 0)
                return;
            Missed = line.LastTick;
            if (!Quote(out var offer)) return;
            if (MessageLog.CanObserve(ParentEntity)) MessageLog.Add(Notice(offer.Price));
            SupplyVisitPart.Seek(offer);
        }

        internal readonly struct Offer
        {
            internal readonly CounterBidPart Bid;
            internal readonly ShopSupplyPart Job;
            internal readonly Entity Buyer;
            internal readonly string Goods, Key;
            internal readonly int Price, Due, Window;
            internal Offer(CounterBidPart bid, ShopSupplyPart job, int price, int due)
            {
                Bid = bid; Job = job; Buyer = bid.ParentEntity; Goods = job.Goods;
                Price = price; Due = due; Window = bid.Missed;
                Key = bid.Key(Window);
            }

            internal bool Current() => Bid.Quote(out var live) && Buyer == live.Buyer && Job == live.Job
                && Key == live.Key && Price == live.Price && Due == live.Due && Goods == live.Goods;
        }

        string Key(int window) => $"counter.{Service}.{window}";

        // A direct input adds a batch outside the usual exchange. Check the
        // actual orders along its return route. An intermediary that passed
        // the lot on has a free shelf even when the final buyer is still full.
        static bool OutletOpen(TradeServicePart route, string purpose)
        {
            var world = route.ParentEntity;
            var visited = new HashSet<TradeServicePart>();
            while (route != null && route.ReturnUse == purpose && visited.Add(route))
            {
                var customer = route.Home;
                if (ShopSupplyPart.Find(customer, purpose) is not { Dedicated: true, ProtectDelivery: true }
                    || ForwardStockPart.HasOutstanding(customer, purpose)
                    || CommercialNeed.Inbound(customer, purpose) != 0) return false;
                var sale = customer.GetPart<ConsignmentPart>();
                if (sale == null || sale.Incoming != purpose) return true;
                purpose = sale.Outgoing;
                route = world.Parts.OfType<TradeServicePart>().FirstOrDefault(r =>
                    r.Away == customer && r.ReturnUse == purpose);
            }
            return false;
        }

        // Re-read the appointment, both purses and the single input and
        // output spaces. Keep enough in the till to purchase the finished lot.
        internal bool Quote(out Offer offer)
        {
            offer = default;
            var buyer = ParentEntity;
            var world = TurnManager.World;
            int now = WorldClock.CurrentTick;
            if (Missed < 0 || Filled >= Missed || now < Missed || buyer?.GetPart<CounterBidPart>() != this
                || world?.GetPart<JourneySchedulePart>()?.StopNewDepartures != false
                || ShopSupplyPart.Find(buyer, Use) is not { Dedicated: true, ProtectDelivery: true } job
                || job.Target != 1 || job.ContractPrice <= 0 || buyer.SpatialZone?.ZoneID != job.Site
                || !MerchantStockService.CounterAvailable(buyer) || Tender.For(buyer) != TenderKind.Drams
                || WorkerCalendarPart.Booked(buyer) || ForwardStockPart.HasOutstanding(buyer, Use)
                || CommercialNeed.Inbound(buyer, Use) != 0 || Purchases == int.MaxValue) return false;

            TradeServicePart line = null;
            GatheringShiftPart shift = null;
            foreach (var part in world.Parts)
            {
                if (part is TradeServicePart road && road.ServiceID == Service)
                {
                    if (line != null) return false;
                    line = road;
                }
                if (part is GatheringShiftPart work && work.Market == buyer && work.Delivery == Use)
                {
                    if (shift != null) return false;
                    shift = work;
                }
            }
            if (line == null || line.Away != buyer || line.Use != Use || line.LastTick != Missed
                || line.Hold is ServiceHold.None or ServiceHold.NoDemand || line.NextTick <= now || line.Wage <= 0
                || shift == null || !shift.HasOutputRoom() || shift.NextTick < 0
                || shift.Crop is not { Closed: false } || !LocalLabor.Sound(shift.Source)
                || shift.Source.SpatialZone != buyer.SpatialZone || !OutletOpen(line, shift.Export)
                || buyer.GetPart<PaidCounterWorkPart>() is not { } workOrder || workOrder.Use != Use
                || workOrder.Customer != shift.Worker || workOrder.Fee <= 0
                || !LocalLabor.AtStation(shift.Worker, shift.Workplace)
                || !LocalLabor.CanTrade(shift.Worker, buyer)
                || WorkEscrowPart.Spendable(shift.Worker) < workOrder.Fee) return false;

            long price = Math.Min(job.LandedLimit, (long)job.ContractPrice + line.Wage);
            if (price < job.ContractPrice || price + workOrder.Fee > WorkEscrowPart.Spendable(buyer)
                || price + Spent > int.MaxValue) return false;
            offer = new Offer(this, job, (int)price, line.NextTick);
            return true;
        }

        internal static bool CanSupply(Offer offer, Entity seller, Entity item)
        {
            if (!CommercialExchange.OfferedUnit(seller, offer.Buyer, item, offer.Goods)
                || CommercialNeed.Room(offer.Buyer, offer.Job.Use, item, WorldClock.CurrentTick) < 1) return false;
            if (seller.HasTag("Player")) return true;
            int ask = CommercialExchange.Price(seller, item, 1);
            return ask > 0 && ask <= offer.Price && Tender.For(seller) == TenderKind.Drams
                && CommercialStock.Read(seller, offer.Goods).Offers(item, 1)
                && ShopSupplyPart.Permitted(seller, item, offer.Job.Use);
        }

        internal bool Buy(Offer offer, Entity seller, Entity item, InventoryTransaction tx)
        {
            if (offer.Bid != this || tx == null || item == null || seller == null) return false;
            var buyer = offer.Buyer;
            int now = WorldClock.CurrentTick;
            string identity = MerchantStockService.Key(seller, item), source = item.ID, provider = seller.ID;
            int count = BarterDeal.Units(item);
            bool player = seller.HasTag("Player");
            bool Here() => now == WorldClock.CurrentTick && seller.ID == provider && seller.HasTag("Player") == player
                && CommercialExchange.Beside(seller, buyer) && CommercialExchange.CanMeet(seller, buyer)
                && offer.Current();
            bool Ready() => Here() && CanSupply(offer, seller, item) && item.ID == source
                && BarterDeal.Units(item) == count && MerchantStockService.Key(seller, item) == identity;
            if (string.IsNullOrEmpty(provider) || !Ready()
                || !tx.TryClaim(buyer, seller, "CounterBid") || !tx.TryClaim(seller, seller, "CounterBid")
                || !tx.TryClaim(item, seller, "CounterBid")) return false;
            int before = CommercialStock.Read(buyer, offer.Goods).Ordinary;
            bool consent = player ? TradeSystem.FireStartTradeEvent(seller, buyer)
                && TradeSystem.CanBeTraded(item, seller, buyer, "Sell")
                : CommercialExchange.Consent(seller, buyer, item, offer.Price);
            if (!consent || !Ready()
                || !CommercialLotPart.TryIsolate(seller, item, identity, offer.Key, 1, tx, out var piece)
                || !CommercialLotPart.TryRelease(piece, offer.Key, tx)
                || !CommercialExchange.MoveExact(seller, buyer, piece, tx)) return false;

            // The normal dedicated-input consumer needs the exact receipt.
            // No carrier, wage, arrival meal or road credit for an over-the-counter sale.
            var receipt = new PurchaseReceiptPart
            {
                OrderID = offer.Key, Purpose = Use, BuyerID = buyer.ID, SellerID = provider, Seller = seller,
                Cargo = piece, LotID = piece.ID, Units = 1, Signature = identity, Price = offer.Price,
                ReceivedAt = now
            };
            var previous = buyer.Parts.OfType<PurchaseReceiptPart>().FirstOrDefault(o => o is not CommercialOrderPart
                && o.OrderID == Key(Filled) && o.Purpose == Use && o.Accepted && o.UsedAt >= o.ReceivedAt);
            var old = (Filled, Purchases, Spent);
            tx.DeferCurrencyTransfer(buyer, seller, offer.Price);
            tx.BeforeCommit(() => Here() && (Filled, Purchases, Spent) == old && buyer.ID == receipt.BuyerID
                && piece.ID == receipt.LotID && BarterDeal.Units(piece) == 1
                && MerchantStockService.Key(buyer, piece) == identity && MerchantStockService.ValidFreshPayload(piece)
                && !seller.GetPart<InventoryPart>().Objects.Contains(piece)
                && Received());
            bool Received()
            {
                var stock = CommercialStock.Read(buyer, offer.Goods);
                return stock.Ordinary == before + 1 && stock.Offers(piece, 1)
                    && LocalLabor.Fits(buyer.GetPart<InventoryPart>());
            }
            tx.ApplyAtCommit(() =>
            {
                if (previous != null) buyer.RemovePart(previous);
                buyer.AddPart(receipt);
                Filled = offer.Window; Purchases++; Spent += offer.Price;
            }, () =>
            {
                (Filled, Purchases, Spent) = old;
                buyer.RemovePart(receipt);
                if (previous != null) buyer.AddPart(previous);
            });
            tx.AfterCommit(() =>
            {
                if (player) MessageLog.Add($"You deliver one measure of {UnitName} for the {WorkName} and receive {offer.Price} drams.");
                else if (MessageLog.CanObserve(seller) && MessageLog.CanObserve(buyer))
                    MessageLog.Add($"{seller.GetDisplayName()} delivers {UnitName} for the {WorkName}.");
            });
            return true;
        }

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 26;
        internal string Notice(int price, string destination = "here") =>
            $"The {WorkName} needs {UnitName}. Bring one measure {destination} for {price} drams.";
        public string DescribeState(DescribeContext context) => context.Owner == ParentEntity && Quote(out var offer)
            ? Notice(offer.Price) : null;

        public void AppendMenuStatus(DescribeContext context, List<string> lines)
        {
            if (DescribeState(context) is string note) lines.Add(note);
        }

        IEnumerable<RouteWorkMenu.Entry> Choices(Entity actor, Zone zone)
        {
            if (actor?.HasTag("Player") != true || zone == null || actor.SpatialZone != zone
                || actor.GetPart<InventoryPart>() is not { } pack || !Quote(out var offer)) yield break;
            var buyer = offer.Buyer;
            var cell = zone.GetEntityCell(buyer);
            var origin = zone.GetEntityCell(actor);
            string provider = actor.ID, counter = buyer.ID;
            bool Here() => actor.ID == provider && buyer.ID == counter && actor.HasTag("Player")
                && RouteWorkMenu.ActorReady(actor, zone) && CommercialExchange.Beside(actor, buyer)
                && CommercialExchange.CanMeet(actor, buyer) && zone.GetEntityCell(actor) == origin
                && WorldResourceActions.DisclosedGroundOccupant(buyer, zone, cell) && offer.Current();
            foreach (var item in pack.Objects)
            {
                if (!CanSupply(offer, actor, item)) continue;
                string id = item.ID, signature = MerchantStockService.Key(actor, item);
                int count = BarterDeal.Units(item);
                yield return new RouteWorkMenu.Entry
                {
                    Actor = actor, Zone = zone, Cell = cell, Key = Prefix + offer.Key + "|" + id,
                    Label = $"Deliver {UnitName} for the {WorkName} ({offer.Price} drams)",
                    Hint = "Sell one measure now. The request closes when filled or at the next departure window.",
                    Claims = new[] { item }, Before = () => Here() && item.ID == id && CanSupply(offer, actor, item)
                        && BarterDeal.Units(item) == count && MerchantStockService.Key(actor, item) == signature,
                    Apply = tx => Buy(offer, actor, item, tx), After = Here
                };
            }
        }

        public bool OwnsInventoryReceipt(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true
            && ParentEntity?.GetPart<CounterBidPart>() == this;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var actor = e.GetParameter<Entity>("Actor");
                var zone = PreparationActions.ZoneFor(e, actor);
                RouteWorkMenu.Rows(ParentEntity, actor, zone, e.GetParameter<InventoryActionList>("Actions"),
                    Choices(actor, zone), true, producer: this);
            }
            if (e.ID == "InventoryAction" && OwnsInventoryReceipt(e.GetStringParameter("Command"))
                && RouteWorkMenu.Act(ParentEntity, e, producer: this))
            {
                e.Handled = true;
                return false;
            }
            return true;
        }
    }
}
