using System;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;

namespace CavesOfOoo.Core
{
    // The order never mints a replacement. A rescuer's assignment is only
    // evidence of custody while they still hold the exact physical lot.
    public sealed partial class CommercialOrderPart
    {
        public int CustodyRevision;
        public Entity RecoveryAgent, RecoverySponsor;
        public Entity RecoveredBy => RecoveryAgent != null && HoldsLot(RecoveryAgent) ? RecoveryAgent : null;
        public Entity StoredAt => RecoverySponsor != null && RecoveredBy == RecoverySponsor ? RecoverySponsor : null;

        internal bool HoldsLot(Entity actor) => actor != null && Phase == CommercialPhase.InTransit && Intact(actor);

        internal bool LooseBeside(Entity actor) => Phase == CommercialPhase.InTransit
            && Cargo != null && Cargo.ID == LotID && !string.IsNullOrEmpty(LotID)
            && Cargo.GetPart<CommercialLotPart>() is { } mark && mark.ParentEntity == Cargo
            && mark.OrderID == OrderID && BarterDeal.Units(Cargo) == Units && Units > 0
            && Cargo.GetStatValue("Hitpoints", 1) > 0 && CommercialExchange.Beside(actor, Cargo)
            && WorldResourceActions.Nearby(actor, Cargo, actor.SpatialZone);

        static bool Able(Entity actor) => WorldResourceActions.ActorCurrent(actor, actor?.SpatialZone)
            && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true;

        bool CanCarry(Entity actor, bool carried) =>
            LocalPorterPart.FitsWeight(actor, Cargo, InventoryPart.GetItemWeight(Cargo), carried, out _);

        bool BeginCustody(Entity actor, InventoryTransaction tx)
        {
            if (transitioning || Phase != CommercialPhase.InTransit || tx == null || tx.ActionCommitted
                || !Able(actor) || CustodyRevision == int.MaxValue || !tx.TryClaim(Cargo, actor, "RecoverLot")
                || !tx.TryClaim(actor, actor, "RecoverLot")) return false;
            tx.Do(() => transitioning = true, () => transitioning = false);
            return true;
        }

        bool StageCustody(InventoryTransaction tx, Entity agent, Entity sponsor, Func<bool> current)
        {
            var parcel = Cargo;
            var mark = parcel.GetPart<CommercialLotPart>();
            var previous = RecoveryAgent;
            var employer = RecoverySponsor;
            int revision = CustodyRevision;
            bool Valid() => transitioning && Phase == CommercialPhase.InTransit && CustodyRevision == revision
                && RecoveryAgent == previous && RecoverySponsor == employer && Cargo == parcel
                && mark != null && parcel.GetPart<CommercialLotPart>() == mark && current();
            if (!Valid()) return false;
            tx.BeforeCommit(Valid);
            tx.ApplyAtCommit(() =>
            {
                RecoveryAgent = agent;
                RecoverySponsor = sponsor;
                CustodyRevision = revision + 1;
                transitioning = false;
            }, () =>
            {
                transitioning = true;
                CustodyRevision = revision;
                RecoverySponsor = employer;
                RecoveryAgent = previous;
            });
            return true;
        }

        internal bool TryDrop(Entity holder, InventoryTransaction tx)
        {
            if (!HoldsLot(holder) || !WorldResourceActions.Carried(holder, Cargo, false)
                || !BeginCustody(holder, tx)) return false;
            var context = new InventoryContext(holder, holder.SpatialZone);
            var cell = context.Zone.GetEntityCell(holder);
            var drop = new DropCommand(Cargo);
            using var quiet = MessageLog.CanObserve(holder) ? null : MessageLog.WithoutObserver();
            return drop.Validate(context).IsValid && drop.Execute(context, tx).Success
                && StageCustody(tx, null, null, () => LooseBeside(holder)
                    && context.Zone.GetEntityCell(Cargo) == cell && !context.Inventory.Objects.Contains(Cargo));
        }

        internal bool TryRecover(Entity recoverer, Entity sponsor, InventoryTransaction tx,
            string dutyID = null, string employerID = null)
        {
            bool Available() => Able(recoverer) && (sponsor == Seller || sponsor == Buyer)
                && CommercialExchange.Willing(recoverer, sponsor)
                && (dutyID == null ? employerID == null && !WorkerCalendarPart.Booked(recoverer)
                    && !WorkerCalendarPart.OtherWork(recoverer)
                    : WorkerCalendarPart.MayWork(recoverer, dutyID, employerID, true));

            if (!LooseBeside(recoverer) || !Available() || !CanCarry(recoverer, false)
                || !BeginCustody(recoverer, tx) || dutyID != null
                    && !WorkerCalendarPart.TryUseClaim(recoverer, dutyID, employerID, tx)) return false;
            var context = new InventoryContext(recoverer, recoverer.SpatialZone);
            var cell = context.Zone.GetEntityCell(Cargo);
            var parcel = Cargo;
            bool Current() => transitioning && Cargo == parcel && LooseBeside(recoverer)
                && context.Zone.GetEntityCell(parcel) == cell && Available() && CanCarry(recoverer, false);
            var pickup = PickupCommand.ForMarkedLot(parcel, Current);
            using var quiet = MessageLog.CanObserve(recoverer) ? null : MessageLog.WithoutObserver();
            return pickup.Validate(context).IsValid && pickup.Execute(context, tx).Success && parcel == Cargo
                && StageCustody(tx, recoverer, sponsor, () => Available() && HoldsLot(recoverer)
                    && CanCarry(recoverer, true) && parcel.SpatialZone == null);
        }

        internal bool TryReturnToWorker(Entity recoverer, InventoryTransaction tx) =>
            ExternalBox == null && TryReturn(recoverer, Worker, false, tx);

        // Deposit for safekeeping at the commissioning counter. The original
        // reservation and its escrow remain outstanding, even if the carrier died.
        internal bool TryReturnToCounter(Entity recoverer, Entity sponsor, InventoryTransaction tx) =>
            sponsor != null && sponsor == RecoverySponsor && (sponsor == Seller || sponsor == Buyer)
            && TryReturn(recoverer, sponsor, true, tx);

        bool TryReturn(Entity recoverer, Entity recipient, bool counter, InventoryTransaction tx)
        {
            bool Ready(bool received) => Able(recoverer) && Able(recipient)
                && CommercialExchange.Beside(recoverer, recipient) && CommercialExchange.Willing(recoverer, recipient)
                && (counter ? MerchantStockService.CounterAvailable(recipient) && recipient == RecoverySponsor
                    : recipient == Worker && WorkerCalendarPart.MayWork(Worker, DutyID, EmployerID, true))
                && CanCarry(recipient, received);
            return recoverer != null && RecoveredBy == recoverer && Ready(false)
                && BeginCustody(recoverer, tx) && tx.TryClaim(recipient, recoverer, "ReturnLot")
                && CommercialExchange.MoveExact(recoverer, recipient, Cargo, tx)
                && StageCustody(tx, counter ? recipient : null, counter ? recipient : null,
                    () => Ready(true) && HoldsLot(recipient) && !recoverer.GetPart<InventoryPart>().Objects.Contains(Cargo));
        }
    }
}
