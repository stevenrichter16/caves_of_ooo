using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Read-only proposed terms for one slot and named appointment.
    /// Creating this snapshot fires no optional consent events or claims.</summary>
    internal sealed class WatchQuote
    {
        internal readonly string ID, Slot, WorkerID, Obligation;
        internal readonly Entity Worker;
        internal readonly GuardContractPart Contract;
        internal readonly PatrolArea Area;
        internal readonly ShiftWindow Window;
        internal readonly int CheckInBy, QuotedAt;
        internal readonly WatchJourney Route;
        internal readonly WorkBid Bid;

        internal WatchQuote(GuardContractPart contract, string id, string slot, Entity worker,
            PatrolArea area, ShiftWindow window, int checkInBy, WatchJourney route, WorkBid bid)
        {
            Contract = contract;
            ID = id;
            Slot = slot;
            Worker = worker;
            WorkerID = worker.ID;
            Area = area;
            Window = window;
            CheckInBy = checkInBy;
            Route = route;
            Bid = bid;
            QuotedAt = WorldClock.CurrentTick;
            Obligation = Key(route.OwnerID, id);
        }

        internal static string Key(string ownerID, string id) => $"Watch|{ownerID.Length}|{ownerID}|{id}";

        internal bool Willing()
        {
            if (Worker.ID != WorkerID || Worker.SpatialZone == null || Worker.SpatialZone != Contract.ParentEntity?.SpatialZone
                || Worker.GetPart<GuardDutyPart>() == null || Worker.GetPart<BrainPart>()?.Target != null
                || Worker == Contract.ParentEntity || WorldClock.CurrentTick != QuotedAt) return false;
            foreach (var share in Bid.Shares)
                if (share.Signer.SpatialZone != Worker.SpatialZone || Worker == share.Payer || Worker == share.Signer
                    || FactionManager.GetFeelingUnfloored(Worker, share.Signer) <= FactionManager.HOSTILE_THRESHOLD
                    || FactionManager.GetFeelingUnfloored(share.Signer, Worker) <= FactionManager.HOSTILE_THRESHOLD) return false;
            return true;
        }
    }

    public sealed partial class GuardContractPart
    {
        internal const string Purpose = "RoadWatch";

        internal WatchQuote Quote(string id, string slot, Entity worker, PatrolArea area, ShiftWindow window,
            int departure, int deadline, int rest, WorkPledge pledge)
            => Quote(id, slot, worker, area, window, departure, deadline, rest, pledge?.Amount ?? 0, pledge);

        internal WatchQuote Quote(string id, string slot, Entity worker, PatrolArea area, ShiftWindow window,
            int departure, int deadline, int rest, int wage, params WorkPledge[] shares)
        {
            var bid = WorkBid.Propose(worker, Purpose, window, wage, shares);
            if (bid == null) return null;
            var route = WatchJourney.Plan(ParentEntity?.ID, worker, worker.SpatialZone, area, window, departure, deadline, rest);
            if (!CanAppoint(id, slot, area, worker, window, route)) return null;
            var quote = new WatchQuote(this, id, slot, worker, area, window, deadline, route, bid);
            return quote.Willing() ? quote : null;
        }

        // All four claims are visible before either party's optional veto.
        // Any false result aborts the caller's whole inventory transaction.
        internal bool TryHire(WatchQuote quote, InventoryTransaction tx)
        {
            if (quote == null || quote.Contract != this || tx == null || !quote.Willing() || !quote.Bid.Current()
                || !TryAppoint(quote.ID, quote.Slot, quote.Area, quote.Worker, quote.Window,
                    quote.CheckInBy, quote.Route, tx)) return false;
            var a = Find(quote.ID);
            a.Funding = quote.Bid.TryReserve(ParentEntity, quote.Obligation, quote.Worker, tx);
            if (a.Funding == null) return false;
            if (ParentEntity.GetPart<WatchDispatchPart>() is { } dispatch && !dispatch.Schedule(a, tx)) return false;
            bool Consent(Entity participant, WorkPledge share)
            {
                var before = GameEvent.New("BeforeWatchHire");
                before.SetParameter("Worker", (object)quote.Worker);
                before.SetParameter("Commissioner", (object)share.Signer);
                before.SetParameter("Contribution", share.Amount);
                before.SetParameter("Opening", (object)ParentEntity);
                before.SetParameter("Assignment", quote.ID);
                before.SetParameter("Wage", quote.Bid.Wage);
                return participant.FireEventAndRelease(before);
            }
            foreach (var share in quote.Bid.Shares)
                if (!Consent(quote.Worker, share) || !quote.Willing() || !Consent(share.Signer, share)) return false;
            tx.BeforeCommit(() => quote.Willing() && Find(quote.ID) == a && a.Funding.Wage == quote.Bid.Wage);
            if (ParentEntity.GetPart<WatchSectionPart>() is { } section)
                tx.AfterCommit(() => section.Publish(this, a));
            return true;
        }
    }

}
