using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>The payer's own demand. Compare a published arrival with
    /// authorized hours and local evidence. A budget is never a wage by itself.</summary>
    public sealed class WatchSupportPart : Part
    {
        public Entity Desk, Signer;
        public string GrantID, Concern;
        public int Expected, Frequency, KnownUntil, Maximum, Keep, NextBest;
        public bool Paused;

        internal bool Interested(Entity issuer, ShiftWindow window)
        {
            if (Paused || issuer != Desk || Signer == null || Signer.HasTag("Player") || ParentEntity.HasTag("Player")
                || Signer.SpatialZone != issuer.SpatialZone || Expected < 0 || Frequency < 0
                || Keep < 0 || Maximum <= 0 || NextBest <= 0 || window.End > KnownUntil) return false;
            if (!string.IsNullOrEmpty(Concern) && Signer.GetPart<WayReportsPart>()?.Latest(WayFinding.Seen, Concern)
                is not { Fresh: true }) return false;
            long eta = Expected;
            if (eta < window.Start && Frequency > 0)
                eta += ((window.Start - eta + Frequency - 1) / Frequency) * Frequency;
            return eta >= window.Start && eta < window.End;
        }

        internal WorkPledge Offer(ShiftWindow window, int remaining)
        {
            if (!Interested(Desk, window) || WorkGrantPart.Find(ParentEntity, GrantID) is not { } grant) return null;
            int budget = Math.Min(WorkEscrowPart.Spendable(ParentEntity) - Keep, grant.Remaining);
            int share = Math.Min(Math.Min(remaining, grant.PerJob), Math.Min(Maximum, Math.Min(NextBest, budget)));
            return grant.Offer(Signer, GuardContractPart.Purpose, window, share);
        }
    }

    public enum WatchDecision { Open, Booked, Taken, NoDemand, Shortfall, Unavailable, Declined, Stopped }

    /// <summary>One saved review per opening. A refused or unaffordable bid
    /// cannot hold a slot. Private signers offer first, then a public account
    /// may cover only the shortfall under its own terms.</summary>
    public sealed class WatchCommissionPart : Part, IWorldAppointment
    {
        public string ID, LastHire;
        public Entity Desk;
        public List<Entity> Roster = new List<Entity>();
        public int Next = -1, Reviews, Bookings, LastReview = -1, Shortfall;
        public WatchDecision Decision;
        public bool Paused;
        string IWorldAppointment.AppointmentID => "watch-review|" + ID;
        int IWorldAppointment.Due => Next;
        void IWorldAppointment.Review(int tick) => Review(tick);

        internal void Review(int tick)
        {
            if (tick != WorldClock.CurrentTick || tick <= LastReview || Next < 0 || tick < Next
                || ParentEntity == null || TurnManager.World != ParentEntity) return;
            LastReview = tick;
            Reviews++;
            Decide(tick);
            FreightTrace.Watch(this);
        }

        void Decide(int tick)
        {
            Next = -1;
            Shortfall = 0;
            Decision = WatchDecision.Stopped;
            if (Desk?.GetPart<WatchDeskPart>() is not { } desk || Desk.SpatialZone == null
                || Desk.GetPart<GuardContractPart>() is not { } board
                || Desk.GetPart<ShiftSchedulePart>() is not { } schedule || desk.Lead < 0
                || desk.Grace < 0 || desk.Wage <= 0 || desk.Area == null || (long)tick + desk.Lead > int.MaxValue
                || !schedule.TryOpeningAtOrAfter(tick + desk.Lead, out var window)) return;
            if (schedule.TryOpeningAtOrAfter(window.End, out var next)) Next = next.Start - desk.Lead;
            if (Paused || ParentEntity.GetPart<JourneySchedulePart>()?.StopNewDepartures != false
                || Desk.GetPart<WatchDispatchPart>()?.Calendar != ParentEntity || CombatSystem.IsDeathHandled(Desk)) return;
            if (board.Scheduled(window.Start) != null) { Decision = WatchDecision.Taken; return; }

            var offers = new List<WorkPledge>();
            var interested = new List<WatchSupportPart>();
            foreach (var actor in Desk.SpatialZone.GetReadOnlyEntitiesWithPart<WatchSupportPart>())
                foreach (var part in actor.Parts)
                    if (part is WatchSupportPart support && support.Interested(Desk, window)) interested.Add(support);
            if (interested.Count == 0) { Decision = WatchDecision.NoDemand; return; }
            var purses = new HashSet<string>(StringComparer.Ordinal);
            int wanted = desk.Wage;
            foreach (var party in interested.OrderBy(p => p.ParentEntity.HasPart<TownAccountPart>())
                .ThenBy(p => p.ParentEntity.ID, StringComparer.Ordinal)
                .ThenBy(p => p.GrantID, StringComparer.Ordinal))
            {
                if (purses.Contains(party.ParentEntity.ID) || party.Offer(window, wanted) is not { } share) continue;
                purses.Add(share.PayerID);
                offers.Add(share);
                wanted -= share.Amount;
                if (wanted == 0) break;
            }
            if (wanted > 0)
            {
                Shortfall = wanted;
                Decision = WatchDecision.Shortfall;
                return;
            }
            var shares = offers.ToArray();
            var proposals = new List<WatchQuote>();
            string assignment = WatchDeskPart.OpeningID(desk, window.Start);
            foreach (var worker in Roster)
            {
                if (worker == null || worker.SpatialZone != Desk.SpatialZone || worker.HasTag("Player")) continue;
                var proposal = board.Quote(assignment, desk.Slot, worker, desk.Area, window, window.Start - desk.Lead,
                    window.Start + desk.Grace, desk.Rest, desk.Wage, shares);
                if (proposal != null) proposals.Add(proposal);
            }
            Decision = proposals.Count == 0 ? WatchDecision.Unavailable : WatchDecision.Declined;
            foreach (var bid in proposals.OrderBy(p => p.Route.Checkpoint).ThenBy(p => p.WorkerID, StringComparer.Ordinal))
            {
                bool Terms() => !Paused && desk.ParentEntity == Desk && Roster.Contains(bid.Worker)
                    && desk.Slot == bid.Slot && desk.Area.SameWalk(bid.Area) && desk.Wage == bid.Bid.Wage
                    && schedule.TryOpeningAtOrAfter(window.Start, out var current)
                    && current.Start == window.Start && current.End == window.End
                    && shares.All(s => interested.Exists(p => p.ParentEntity == s.Payer && p.Signer == s.Signer
                        && p.GrantID == s.GrantID && p.Maximum >= s.Amount && p.NextBest >= s.Amount
                        && p.Interested(Desk, window) && WorkEscrowPart.Spendable(s.Payer) >= p.Keep));
                if (!BusinessAction.Try(tx =>
                {
                    if (!board.TryHire(bid, tx)) return false;
                    tx.BeforeCommit(Terms);
                    return true;
                })) continue;
                Bookings++;
                LastHire = bid.ID;
                desk.Worker = bid.Worker;
                Decision = WatchDecision.Booked;
                return;
            }
        }
    }
}
