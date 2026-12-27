using System;
using System.IO;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>An explicitly offered matching contribution at this desk.
    /// Neither advertising it nor inspecting it makes any reservation.</summary>
    public sealed class WatchPartnerPart : Part
    {
        public Entity Payer, Signer;
        public string GrantID;
        public int Share;
        public bool Withdrawn;

        internal WorkPledge Offer(ShiftWindow window) => Withdrawn || Signer == null || Signer.HasTag("Player")
            || Payer == null || Payer.HasTag("Player") ? null
            : WorkGrantPart.Find(Payer, GrantID)?.Offer(Signer, GuardContractPart.Purpose, window, Share);
    }

    /// <summary>A consenting sponsor can cancel future offers while
    /// leaving existing commitments, service and payments intact.</summary>
    public sealed class WatchRenewalPart : Part
    {
        public Entity Desk, Worker, Partner;
        public string GrantID, Slot, Site;
        public int Revision, Next, Length, Lead, Grace, Rest, Wage, Share;
        public WorkGrantPart Grant => WorkGrantPart.Find(ParentEntity, GrantID);
        internal bool Active => Next >= WorldClock.CurrentTick && Grant is { Revoked: false } grant
            && (long)Next + Length <= grant.Expires;

        internal bool Stop(Entity signer, InventoryTransaction tx)
        {
            var grant = Grant;
            if (!Active || signer != ParentEntity || tx == null || !tx.TryClaim(signer, signer, "StopWatch")) return false;
            tx.Do(() => grant.Revoked = true, () => grant.Revoked = false);
            tx.BeforeCommit(() => grant.Revoked && Grant == grant && signer == ParentEntity && signer.Parts.Contains(this));
            return true;
        }
    }

    /// <summary>Explicitly placed local coordinator. Owns no wages, guard
    /// actions or clock. A vacancy is proposed before anyone signs.</summary>
    public sealed partial class WatchDeskPart : Part, ISaveSerializable
    {
        public override string Name => "WatchDesk";
        public Entity Worker;
        // The custom Save/Load pair owns this nested payload.
        public PatrolArea Area { get; set; }
        public string Slot;
        public int Wage, Lead, Grace, Rest, MaxShifts;
        GuardContractPart Board => ParentEntity?.GetPart<GuardContractPart>();
        ShiftSchedulePart Schedule => ParentEntity?.GetPart<ShiftSchedulePart>();

        internal static string OpeningID(WatchDeskPart desk, int start)
            => $"post|{desk.ParentEntity.ID}|{desk.Slot}|{desk.Area.Revision}|{start}";

        internal sealed class Terms
        {
            internal readonly Entity Sponsor, Worker;
            internal readonly string Slot, ID;
            internal readonly PatrolArea Area;
            internal readonly ShiftWindow Window;
            internal readonly int Wage, Share, Lead, Grace, Rest, Count, Limit, End, Tick;
            internal readonly WorkPledge Partner;
            internal readonly WatchRenewalPart Renewal;
            internal readonly WatchDeskPart Desk;

            internal Terms(WatchDeskPart desk, Entity sponsor, ShiftWindow window, int count,
                WorkPledge partner, WatchRenewalPart renewal)
            {
                Desk = desk;
                Sponsor = sponsor;
                Worker = desk.Worker;
                Area = desk.Area;
                Slot = desk.Slot;
                Window = window;
                Wage = desk.Wage;
                Share = Wage - (partner?.Amount ?? 0);
                Lead = desk.Lead;
                Grace = desk.Grace;
                Rest = desk.Rest;
                Partner = partner;
                Renewal = renewal;
                Count = count;
                Limit = Share * count;
                End = window.End + (count - 1) * WorldClock.DayLengthTicks;
                Tick = WorldClock.CurrentTick;
                ID = OpeningID(desk, window.Start);
            }

            internal bool SameTerms()
            {
                if (Desk.ParentEntity?.GetPart<WatchDeskPart>() != Desk || Desk.Worker != Worker || Desk.Slot != Slot
                    || !Area.SameWalk(Desk.Area) || Desk.Wage != Wage || Desk.Lead != Lead || Desk.Grace != Grace
                    || Desk.Rest != Rest || WorldClock.CurrentTick != Tick || Desk.Schedule == null
                    || !Desk.Schedule.TryOpeningAtOrAfter(Window.Start, out var current) || current.Start != Window.Start
                    || current.End != Window.End || Desk.Schedule.StopBefore < End || Desk.MaxShifts < Count) return false;
                if (Partner == null) return true;
                var partner = Desk.ParentEntity.GetPart<WatchPartnerPart>();
                return partner != null && !partner.Withdrawn && partner.Payer == Partner.Payer && partner.Signer == Partner.Signer
                    && partner.GrantID == Partner.GrantID && partner.Share == Partner.Amount;
            }
        }

        internal Terms Propose(Entity sponsor, bool join, bool recurring, WatchRenewalPart renewal = null)
        {
            int now = WorldClock.CurrentTick;
            var zone = ParentEntity?.SpatialZone;
            if (zone == null || ParentEntity.GetPart<WatchDeskPart>() != this || Board == null || Schedule == null
                || Area == null || string.IsNullOrWhiteSpace(Slot)
                || WorldLocationContext.For(zone)?.CachedZones.ContainsKey(Area.ZoneID) != true
                || sponsor?.SpatialZone != zone || sponsor == Worker || Worker?.SpatialZone != zone
                || Wage <= 0 || MaxShifts < 1 || Lead < 0 || Grace < 0 || Rest < 0
                || (long)now + Lead > int.MaxValue || !Schedule.TryOpeningAtOrAfter(now + Lead, out var window)
                || Grace >= window.End - window.Start || Board.Scheduled(window.Start) != null) return null;

            int count = recurring ? Math.Min(MaxShifts, 1 + (Schedule.StopBefore - window.End) / WorldClock.DayLengthTicks) : 1;
            var partner = join ? ParentEntity.GetPart<WatchPartnerPart>()?.Offer(window) : null;
            if (join && (partner == null || partner.Amount >= Wage || partner.Payer == sponsor || partner.Signer == sponsor)
                || recurring && count < 2 || (long)count * Wage > int.MaxValue) return null;
            var terms = new Terms(this, sponsor, window, count, partner, renewal);
            if (renewal != null && (!renewal.Active || renewal.ParentEntity != sponsor || renewal.Desk != ParentEntity
                || renewal.Worker != Worker || renewal.Slot != Slot || renewal.Wage != Wage || renewal.Share != terms.Share
                || renewal.Next != window.Start || renewal.Length != window.End - window.Start || renewal.Lead != Lead
                || renewal.Grace != Grace || renewal.Rest != Rest || renewal.Partner != partner?.Payer
                || !Area.Matches(renewal.Site, renewal.Revision))) return null;
            return Board.Find(terms.ID) == null && terms.Share <= WorkEscrowPart.Spendable(sponsor) ? terms : null;
        }

        // Sign is called only for an explicit private proposal accepted by its
        // own sponsor. Only a matching standing instruction permits renewal.
        internal bool Sign(Terms terms, Entity signer, InventoryTransaction tx)
        {
            if (tx == null || terms == null || terms.Desk != this || terms.Sponsor != signer || !terms.SameTerms()
                || terms.Partner != null && !terms.Partner.Current || Board?.Find(terms.ID) != null) return false;
            string key = WatchQuote.Key(ParentEntity.ID, terms.ID);
            var standing = terms.Renewal;
            WorkGrantPart grant;
            if (standing == null)
            {
                string id = "approval|" + key;
                if (WorkGrantPart.Find(signer, id) != null) return false;
                grant = new WorkGrantPart { GrantID = id, NamedJob = key, Purpose = GuardContractPart.Purpose,
                    Starts = terms.Tick, Expires = terms.End, PerJob = terms.Share, Limit = terms.Limit };
                tx.Do(() => signer.AddPart(grant), () => signer.RemovePart(grant));
                if (terms.Count > 1)
                {
                    standing = new WatchRenewalPart
                    {
                        Desk = ParentEntity, Worker = Worker, GrantID = grant.GrantID, Slot = Slot, Site = Area.SiteID,
                        Revision = Area.Revision, Wage = Wage, Lead = Lead, Grace = Grace, Rest = Rest, Share = terms.Share,
                        Length = terms.Window.End - terms.Window.Start, Partner = terms.Partner?.Payer
                    };
                    tx.Do(() => signer.AddPart(standing), () => signer.RemovePart(standing));
                }
            }
            else
            {
                var next = Propose(signer, standing.Partner != null, false, standing);
                if (next?.ID != terms.ID) return false;
                grant = standing.Grant;
                string prev = grant.NamedJob;
                tx.Do(() => grant.NamedJob = key, () => grant.NamedJob = prev);
            }
            if (standing != null)
            {
                int previous = standing.Next;
                long next = (long)terms.Window.Start + WorldClock.DayLengthTicks;
                int due = next + standing.Length <= grant.Expires ? (int)next : -1;
                tx.Do(() => standing.Next = due, () => standing.Next = previous);
                tx.BeforeCommit(() => standing.Next == due && standing.Grant == grant && signer.Parts.Contains(standing));
            }
            var pledge = grant.Offer(signer, GuardContractPart.Purpose, terms.Window, terms.Share);
            if (pledge == null) return false;
            var shares = terms.Partner == null ? new[] { pledge } : new[] { pledge, terms.Partner };
            var quote = Board.Quote(terms.ID, Slot, Worker, Area, terms.Window, terms.Window.Start - Lead,
                terms.Window.Start + Grace, Rest, Wage, shares);
            if (quote == null || !Board.TryHire(quote, tx)) return false;
            if (standing != null && standing.Next >= 0 && terms.Renewal == null
                && ParentEntity.GetPart<WatchDispatchPart>() is { } dispatcher
                && !WatchRenewalReviewPart.Schedule(dispatcher, standing, tx)) return false;
            tx.BeforeCommit(terms.SameTerms);
            return true;
        }

        public void Save(SaveWriter w)
        {
            w.Write(1);
            w.WriteEntityReference(Worker);
            w.WriteString(Slot);
            w.Write(Wage); w.Write(Lead); w.Write(Grace); w.Write(Rest); w.Write(MaxShifts);
            w.Write(Area != null);
            Area?.Save(w);
        }

        public void Load(SaveReader r)
        {
            if (r.ReadInt() != 1) throw new InvalidDataException("Unknown watch desk.");
            Worker = r.ReadEntityReference();
            Slot = r.ReadString();
            Wage = r.ReadInt(); Lead = r.ReadInt(); Grace = r.ReadInt(); Rest = r.ReadInt(); MaxShifts = r.ReadInt();
            Area = r.ReadBool() ? PatrolArea.Load(r) : null;
        }
    }
}
