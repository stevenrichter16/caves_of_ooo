using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // Terms are supplied by the purchasing job. Freeze the exact unit, business,
    // hire and deadline. Reading them spends neither stock, money nor work time.
    internal sealed class CommercialQuote
    {
        internal readonly string OrderID, Purpose, Signature, SellerID, BuyerID, WorkerID, SourceID;
        internal readonly Entity Seller, Buyer, Worker, Source;
        internal readonly CargoBooking Carrier;
        internal readonly int Units, SourceCount, Retain, Price, Wage, Deadline, ForgeUntil;
        internal int Cost => Price + Wage;

        internal CommercialQuote(string id, string purpose, Entity seller, Entity buyer, Entity worker,
            Entity source, int units, int retain, int price, int wage, int deadline, int forgeUntil = -1,
            CargoBooking carrier = null)
        {
            OrderID = id; Purpose = purpose; Seller = seller; Buyer = buyer; Worker = worker;
            Source = source; Units = units; Retain = retain; Price = price; Wage = wage; Deadline = deadline;
            SellerID = seller?.ID; BuyerID = buyer?.ID; WorkerID = worker?.ID; SourceID = source?.ID;
            Signature = MerchantStockService.Key(seller, source);
            SourceCount = BarterDeal.Units(source);
            ForgeUntil = forgeUntil;
            Carrier = carrier;
        }

        internal bool Current(int now, JourneyPart shared = null)
        {
            if (string.IsNullOrWhiteSpace(OrderID) || string.IsNullOrWhiteSpace(Purpose)
                || string.IsNullOrEmpty(BuyerID) || string.IsNullOrEmpty(SellerID)
                || string.IsNullOrEmpty(SourceID) || string.IsNullOrEmpty(WorkerID)
                || Buyer.ID != BuyerID || Seller.ID != SellerID || Worker.ID != WorkerID
                || BuyerID == SellerID || WorkerID == BuyerID || WorkerID == SellerID
                || Units <= 0 || Price <= 0 || Wage <= 0 || (long)Price + Wage > int.MaxValue || Retain < 0
                || ForgeUntil != -1 && (Purpose != WorkshopQuenchStock.Purpose || Units != 1 || ForgeUntil <= now)
                || now < 0 || now >= Deadline || WorkEscrowPart.Spendable(Buyer) < Cost
                || Tender.For(Seller) != TenderKind.Drams || Tender.For(Buyer) != TenderKind.Drams
                || !CommercialExchange.Willing(Seller, Buyer) || !CommercialExchange.Willing(Worker, Buyer)
                || !CommercialExchange.Willing(Worker, Seller)
                || Buyer.Parts.Any(p => p is CommercialOrderPart order && order.OrderID == OrderID
                    || p is CommercialHistoryPart history && history.Closed(OrderID))
                || (Carrier != null ? shared != null || !Carrier.Available(this, now)
                    : shared == null ? !WorkerCalendarPart.Available(Worker, OrderID, BuyerID, now, Deadline)
                    : !shared.Enrolled || shared.ParentEntity != Worker || shared.PendingVisit < 0
                        || Worker.GetPart<FreightStopsPart>()?.Authorizes(this, shared) != true
                        || !WorkerCalendarPart.MayWork(Worker, shared.WorkID, shared.OwnerID, true))
                || !CommercialOrderPart.FitForHire(Worker, Source, Units, Carrier != null)
                || !ShopSupplyPart.Permitted(Seller, Source, Purpose)
                || Source.ID != SourceID || SourceCount != BarterDeal.Units(Source)
                || Signature == null || MerchantStockService.Key(Seller, Source) != Signature
                || !CommercialStock.Read(Seller, Source.BlueprintName, Retain).Offers(Source, Units)) return false;
            return CommercialNeed.Room(Buyer, Purpose, Source, now) >= Units;
        }
    }

    public enum CommercialPhase { Proposed, Reserved, InTransit, Accepted, Canceled }

    /// <summary>One paid purchase. This buyer-owned record is also the source
    /// of truth for incoming units. A walk and the worker's calendar are separate.</summary>
    public sealed partial class CommercialOrderPart : Part, IInboundStock
    {
        public Entity Seller, Worker, Cargo;
        public Entity ExternalBox;
        public string OrderID, Purpose, SellerID, WorkerID, BuyerID, LotID, Signature;
        public string DutyID, EmployerID;
        public int Units, Price, Wage, Deadline, Retain;
        public CommercialPhase Phase;
        private bool transitioning;
        string IInboundStock.Allocation => OrderID;
        string IInboundStock.Purpose => Purpose;
        int IInboundStock.Outstanding => Phase is CommercialPhase.Proposed or CommercialPhase.Reserved
            or CommercialPhase.InTransit ? Units : 0;
        internal Entity Buyer => ParentEntity;
        internal int Cost => Price + Wage;

        internal static bool FitForHire(Entity worker, Entity cargo, int units, bool external = false)
        {
            if (worker?.SpatialZone == null || !worker.HasTag("Creature") || worker.HasTag("Player")
                || worker.GetPart<BrainPart>() is not { PartyLeader: null, Target: null }
                || worker.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || TradeSystem.TraderUnableToTrade(worker, out _) || CombatSystem.IsDeathHandled(worker)
                || worker.SpatialZone.GetEntityCell(worker) == null || cargo == null || units < 1) return false;
            long weight = (long)HandlingService.GetWeight(cargo) * units;
            return weight > 0 && weight <= int.MaxValue
                && (external ? HandlingService.CanLift(worker, cargo, out _)
                    : LocalPorterPart.FitsWeight(worker, cargo, (int)weight, false, out _));
        }

        // The caller owns this short inventory transaction. A false result
        // aborts the whole command, including any enclosing work.
        internal static bool TryBook(CommercialQuote q, InventoryTransaction tx, out CommercialOrderPart booking,
            JourneyPart shared = null)
        {
            booking = null;
            int now = WorldClock.CurrentTick;
            if (q == null || tx == null || !q.Current(now, shared)
                || !tx.TryClaim(q.Source, q.Buyer, "BookDelivery")
                || q.Carrier == null && !(shared == null
                    ? WorkerCalendarPart.TryReserve(q.Worker, q.OrderID, q.BuyerID, now, q.Deadline, tx)
                    : WorkerCalendarPart.TryUseClaim(q.Worker, shared.WorkID, shared.OwnerID, tx))
                || !WorkEscrowPart.TryHold(q.Buyer, q.OrderID, q.Cost, tx)) return false;
            var claim = new CommercialOrderPart
            {
                OrderID = q.OrderID, Purpose = q.Purpose, Seller = q.Seller, Worker = q.Worker,
                DutyID = shared?.WorkID ?? q.OrderID, EmployerID = shared?.OwnerID ?? q.BuyerID,
                SellerID = q.SellerID, WorkerID = q.WorkerID, BuyerID = q.BuyerID, Signature = q.Signature,
                Units = q.Units, Price = q.Price, Wage = q.Wage, Retain = q.Retain, Deadline = q.Deadline, ForgeUntil = q.ForgeUntil
            };
            tx.Do(() => q.Buyer.AddPart(claim), () => q.Buyer.RemovePart(claim));
            if (q.Carrier != null && !q.Carrier.Reserve(q, claim, tx)) return false;
            if (!CommercialExchange.Consent(q.Seller, q.Buyer, q.Source, q.Price)
                || q.Source.ID != q.SourceID || BarterDeal.Units(q.Source) != q.SourceCount
                || !CommercialStock.Read(q.Seller, q.Source.BlueprintName, q.Retain).Offers(q.Source, q.Units)
                || !CommercialLotPart.TryIsolate(q.Seller, q.Source, q.Signature, q.OrderID, q.Units, tx, out claim.Cargo))
                return false;
            claim.LotID = claim.Cargo.ID;
            tx.BeforeCommit(() => claim.Phase == CommercialPhase.Proposed && claim.Buyer == q.Buyer
                && claim.Seller == q.Seller && claim.Worker == q.Worker && claim.Units == q.Units
                && claim.Price == q.Price && claim.Wage == q.Wage && claim.Signature == q.Signature
                && claim.Purpose == q.Purpose && claim.OrderID == q.OrderID && claim.Deadline == q.Deadline
                && claim.Retain == q.Retain && claim.ForgeUntil == q.ForgeUntil && claim.Bookable());
            tx.ApplyAtCommit(() => claim.Phase = CommercialPhase.Reserved,
                () => claim.Phase = CommercialPhase.Proposed);
            FreightTrace.Sale(tx, claim, CommercialPhase.Proposed);
            booking = claim;
            return true;
        }

        private bool Bookable()
        {
            int tick = WorldClock.CurrentTick;
            if (tick >= Deadline || !Intact(Seller) || !FitForHire(Worker, Cargo, Units, ExternalBox != null)
                || ExternalBox != null && !CargoAssignmentPart.Ready(this, true)
                || !CommercialExchange.Willing(Seller, Buyer) || !CommercialExchange.Willing(Worker, Buyer)
                || !CommercialExchange.Willing(Worker, Seller) || !TradeSystem.AllowsTraderItem(Buyer, Cargo, false)
                || CommercialNeed.Room(Buyer, Purpose, Cargo, tick, OrderID) < Units) return false;
            var remaining = CommercialStock.Read(Seller, Cargo.BlueprintName, Retain);
            return remaining.Owner == Seller && remaining.Ordinary >= remaining.Retained;
        }

        private bool Intact(Entity holder) => Buyer?.ID == BuyerID && Seller?.ID == SellerID
            && Worker?.ID == WorkerID && Cargo?.ID == LotID && Units > 0 && Price > 0 && Wage > 0
            && (long)Price + Wage <= int.MaxValue && !string.IsNullOrEmpty(OrderID)
            && WorkEscrowPart.Find(Buyer, OrderID)?.Amount == Cost
            && CommercialLotPart.Matches(holder, Cargo, Signature, OrderID, Units);

        internal bool TryCancel(InventoryTransaction tx, bool expiredOnly = true)
        {
            if (tx == null || transitioning || Phase != CommercialPhase.Reserved
                || expiredOnly && WorldClock.CurrentTick < Deadline || !Intact(Seller)
                || !tx.TryClaim(Cargo, Buyer, "CancelDelivery")) return false;
            var lot = Cargo;
            var mark = lot.GetPart<CommercialLotPart>();
            tx.Do(() => transitioning = true, () => transitioning = false);
            if (!CargoSpacePart.Close(this, tx) || !WorkerCalendarPart.Retained(Worker, DutyID, EmployerID)
                && !WorkerCalendarPart.TryRelease(Worker, DutyID, EmployerID, tx)
                || !WorkEscrowPart.Find(Buyer, OrderID).TryClose(Cost, null, 0, null, 0, tx)) return false;
            tx.BeforeCommit(() => Phase == CommercialPhase.Reserved && transitioning
                && Cargo == lot && lot.GetPart<CommercialLotPart>() == mark && Intact(Seller));
            tx.ApplyAtCommit(() => { Phase = CommercialPhase.Canceled; transitioning = false; },
                () => { Phase = CommercialPhase.Reserved; transitioning = true; });
            tx.AfterCommit(() => lot.RemovePart(mark));
            FreightTrace.Sale(tx, this, CommercialPhase.Reserved);
            return true;
        }
    }
}
