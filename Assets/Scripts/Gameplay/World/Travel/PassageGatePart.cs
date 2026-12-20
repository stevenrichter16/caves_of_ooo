using System;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Optional physical entry terms. A host can sell this guest
    /// one personal right for a named job. No employment or wider oath.</summary>
    public sealed class PassageGatePart : Part, ITravelPassage
    {
        public Entity Host;
        public string Site, ExcludedEmployer, GuestEmployer;
        public int Fee, Until, Revision;
        public bool Closed;

        bool Authoritative(Entity guest, string employer)
        {
            var zone = ParentEntity?.SpatialZone;
            if (Closed || Revision < 1 || string.IsNullOrWhiteSpace(Site) || Fee < 0 || WorldClock.CurrentTick >= Until
                || zone == null || Host?.SpatialZone != zone || Host == guest || Host.HasTag("Player") || guest.HasTag("Player")
                || !WorldResourceActions.Ground(ParentEntity, zone) || ParentEntity.GetPart<PassageGatePart>() != this
                || !WorldResourceActions.ActorCurrent(Host, zone) || SpatialQuery.Distance(zone, Host, ParentEntity) > 1
                || ExcludedEmployer == employer || FactionManager.IsHostile(Host, guest) || FactionManager.IsHostile(guest, Host))
                return false;
            if (Host.GetPart<SpreadTerritoryPart>() is { } role && (!role.Configured || role.Post != ParentEntity
                || role.ZoneID != zone.ZoneID || zone.GetEntityPosition(ParentEntity) != (role.PostX, role.PostY))) return false;
            // A separately required local token still has to belong to the guest.
            return Host.GetPart<LocalPassagePermitPart>()?.Allows(guest, zone) != false;
        }

        internal PassageQuote Quote(Entity guest)
        {
            if (guest?.GetPart<JourneyPart>() is not { Enrolled: true } trip || guest.SpatialZone == null
                || !Authoritative(guest, trip.OwnerID) || TradeSystem.TraderUnableToTrade(Host, out _)
                || TradeSystem.TraderUnableToTrade(guest, out _) || guest.SpatialZone.GetEntityCell(guest) is not { } here)
                return null;
            var zone = ParentEntity.SpatialZone;
            var marker = zone.GetEntityCell(ParentEntity);
            var destination = new TravelPoint(zone.ZoneID, marker.X, marker.Y, marker.Level);
            if (trip.Next is not { } next || !next.Equals(destination)
                || !TravelPlanner.AreNeighbors(new TravelPoint(guest.SpatialZone.ZoneID, here.X, here.Y, here.Level), destination))
                return null;
            if (guest.Parts.Exists(p => p is PassageGrantPart right && right.Accepted && right.Gate == ParentEntity
                && right.Host == Host && right.Site == Site && right.WorkID == trip.WorkID && right.EmployerID == trip.OwnerID
                && right.Revision == Revision && right.GuestID == guest.ID)) return null;
            int price = trip.OwnerID == GuestEmployer ? 0 : Fee;
            var tender = Tender.For(Host);
            if (price > 0 && tender != TenderKind.Drams || WorkEscrowPart.Spendable(guest) < price) return null;
            return new PassageQuote(this, guest, trip, price, tender);
        }

        internal bool TryIssue(PassageQuote terms, Entity applicant, InventoryTransaction tx)
        {
            if (terms == null || tx == null || applicant != terms.Guest || terms.Gate != this
                || !terms.Current() || applicant.Parts.Exists(p => p is PassageGrantPart right && right.Matches(terms))
                || !tx.TryClaim(applicant, applicant, "SeekPassage")) return false;
            var grant = new PassageGrantPart { Gate = ParentEntity, Host = Host, GuestID = applicant.ID, Site = Site,
                WorkID = terms.WorkID, EmployerID = terms.EmployerID, Paid = terms.Price, Until = Until, Revision = Revision };
            tx.Do(() => applicant.AddPart(grant), () => applicant.RemovePart(grant));
            bool Willing(Entity actor)
            {
                var ask = GameEvent.New("BeforePassageAgreement");
                ask.SetParameter("Guest", (object)applicant);
                ask.SetParameter("Host", (object)terms.Host);
                ask.SetParameter("Cost", terms.Price);
                return actor.FireEventAndRelease(ask);
            }
            if (!Willing(applicant) || !Willing(terms.Host)) return false;
            tx.BeforeCommit(() => terms.Current() && grant.Matches(terms) && grant.ParentEntity == applicant && !grant.Revoked);
            if (terms.Price > 0) tx.DeferCurrencyTransfer(applicant, terms.Host, terms.Price);
            tx.ApplyAtCommit(() => grant.Accepted = true, () => grant.Accepted = false);
            return true;
        }

        bool ITravelPassage.Allows(Entity traveler, TravelPoint from, TravelPoint to, Zone destination)
        {
            if (traveler.GetPart<JourneyPart>() is not { Enrolled: true } trip || !Authoritative(traveler, trip.OwnerID)
                || ParentEntity.SpatialZone != destination) return false;
            foreach (var part in traveler.Parts)
                if (part is PassageGrantPart grant && grant.ParentEntity == traveler && grant.Accepted && !grant.Revoked
                    && grant.Host == Host && grant.Gate == ParentEntity && grant.Site == Site && grant.GuestID == traveler.ID
                    && grant.Revision == Revision && grant.WorkID == trip.WorkID && grant.EmployerID == trip.OwnerID
                    && WorldClock.CurrentTick < grant.Until) return true;
            return false;
        }
    }

    internal sealed class PassageQuote
    {
        internal readonly PassageGatePart Gate;
        internal readonly Entity Host, Guest, Post;
        internal readonly int Price, Until, Revision, Tick;
        internal readonly string WorkID, EmployerID, Site, GuestID, HostID;
        readonly TenderKind tender;
        internal PassageQuote(PassageGatePart gate, Entity guest, JourneyPart trip, int price, TenderKind kind)
        {
            Gate = gate;
            Host = gate.Host;
            Guest = guest;
            Post = gate.ParentEntity;
            Site = gate.Site;
            WorkID = trip.WorkID;
            EmployerID = trip.OwnerID;
            GuestID = guest.ID;
            HostID = Host.ID;
            Price = price;
            Until = gate.Until;
            Revision = gate.Revision;
            Tick = WorldClock.CurrentTick;
            tender = kind;
        }

        internal bool Current() => Gate.Quote(Guest) is { } quote && quote.Host == Host && quote.Post == Post
            && quote.Revision == Revision && quote.Site == Site && quote.Until == Until && quote.Price == Price
            && quote.tender == tender && quote.WorkID == WorkID && quote.EmployerID == EmployerID
            && quote.GuestID == GuestID && quote.HostID == HostID && quote.Tick == Tick;
    }

    public sealed class PassageGrantPart : Part
    {
        public Entity Host, Gate;
        public string GuestID, Site, EmployerID, WorkID;
        public int Until, Revision, Paid;
        public bool Revoked, Accepted;

        internal bool Matches(PassageQuote terms) => Gate == terms.Post && Host == terms.Host && Site == terms.Site
            && GuestID == terms.GuestID && EmployerID == terms.EmployerID && WorkID == terms.WorkID
            && Revision == terms.Revision && Until == terms.Until && Paid == terms.Price;
    }

    /// <summary>Optional personal instruction. Negotiating spends one
    /// opportunity. A successful permit never also takes the step.</summary>
    public sealed class SeekPassagePart : Part, IJourneyReaction
    {
        public Entity Post, Host;
        public string WorkID;
        public int Maximum;
        bool IJourneyReaction.TryReact(Entity worker, OverworldZoneManager map, TurnManager turns)
        {
            if (worker != ParentEntity || worker.GetPart<JourneyPart>()?.WorkID != WorkID
                || Post?.GetPart<PassageGatePart>() is not { } gate || gate.Host != Host
                || gate.Quote(worker) is not { } quote || quote.Price > Maximum) return false;
            BusinessAction.Try(tx => gate.TryIssue(quote, worker, tx));
            return true;
        }
    }
}
