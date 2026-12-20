using System;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>One explicit authorization on an actual purse. Counts
    /// proposed, held and spent shares until a real unused refund returns.
    /// A grant supplies spending permission, never money of its own.</summary>
    public sealed class WorkGrantPart : Part
    {
        public override string Name => "WorkGrant";
        public string GrantID;
        public string Purpose;
        // When scoped to one appointment, no other job may draw on this authority.
        public string NamedJob;
        public int Starts, Expires, PerJob, Limit, Used, Keep;
        public bool Revoked;
        int refundPending;
        public int Remaining => Revoked || Used < 0 || Limit < Used ? 0 : Limit - Used;

        internal static WorkGrantPart Find(Entity payer, string id)
        {
            WorkGrantPart match = null;
            if (payer == null || string.IsNullOrWhiteSpace(id)) return null;
            foreach (var part in payer.Parts)
                if (part is WorkGrantPart grant && grant.GrantID == id && grant.ParentEntity == payer)
                {
                    if (match != null) return null;
                    match = grant;
                }
            return match;
        }

        internal bool Authorizes(Entity signer, string purpose, ShiftWindow window, int amount)
        {
            int now = WorldClock.CurrentTick;
            return !Revoked && !string.IsNullOrWhiteSpace(purpose) && Purpose == purpose
                && !string.IsNullOrWhiteSpace(ParentEntity?.ID) && Find(ParentEntity, GrantID) == this
                && !string.IsNullOrWhiteSpace(signer?.ID) && signer.SpatialZone != null && !CombatSystem.IsDeathHandled(signer)
                && ParentEntity.SpatialZone == signer.SpatialZone && !CombatSystem.IsDeathHandled(ParentEntity)
                && (ParentEntity.HasPart<TownAccountPart>()
                    ? TownAccountPart.Authority(this, signer) != null : signer == ParentEntity)
                && !TradeSystem.TraderUnableToTrade(signer, out _) && amount > 0 && amount <= PerJob
                && Starts >= 0 && now >= Starts && now < Expires && window.Valid && now <= window.Start
                && window.End <= Expires && PerJob > 0 && Limit >= PerJob && Used >= 0 && Used <= Limit && Keep >= 0;
        }

        internal WorkPledge Offer(Entity signer, string purpose, ShiftWindow window, int amount)
            => Authorizes(signer, purpose, window, amount) && amount <= Remaining
                && amount <= WorkEscrowPart.Spendable(ParentEntity) - Keep
                    ? new WorkPledge(this, signer, purpose, window, amount) : null;

        internal bool Refund(int returned, InventoryTransaction tx)
        {
            if (returned <= 0 || refundPending > Used - returned) return false;
            tx.Do(() => refundPending += returned, () => refundPending -= returned);
            tx.BeforeCommit(() => Used >= refundPending);
            tx.ApplyAtCommit(() => { Used -= returned; refundPending -= returned; },
                () => { Used += returned; refundPending += returned; });
            return true;
        }
    }

    /// <summary>A read-only proposal. Stale terms or a changed signer
    /// invalidate it before issuing any payment.</summary>
    internal sealed class WorkPledge
    {
        readonly WorkGrantPart grant;
        readonly string namedJob;
        readonly TownSignerPart delegation;
        readonly TownAccountPart account;
        readonly string town;
        readonly int perJob, limit, expiry, starts, keep;
        internal readonly Entity Payer, Signer;
        internal readonly string GrantID, PayerID, SignerID, Purpose;
        internal readonly ShiftWindow Window;
        internal readonly int Amount;

        internal WorkPledge(WorkGrantPart grant, Entity signer, string purpose, ShiftWindow window, int amount)
        {
            this.grant = grant;
            namedJob = grant.NamedJob;
            Payer = grant.ParentEntity;
            PayerID = Payer.ID;
            delegation = TownAccountPart.Authority(grant, signer);
            account = Payer.GetPart<TownAccountPart>();
            town = account?.TownID;
            GrantID = grant.GrantID;
            Signer = signer;
            SignerID = signer.ID;
            Purpose = purpose;
            Window = window;
            Amount = amount;
            perJob = grant.PerJob;
            limit = grant.Limit;
            starts = grant.Starts;
            keep = grant.Keep;
            expiry = grant.Expires;
        }

        bool Authorized() => Payer.ID == PayerID && Signer.ID == SignerID && grant.ParentEntity == Payer
            && grant.GrantID == GrantID && namedJob == grant.NamedJob && perJob == grant.PerJob && limit == grant.Limit
            && expiry == grant.Expires && keep == grant.Keep && starts == grant.Starts && grant.Authorizes(Signer, Purpose, Window, Amount)
            && account == Payer.GetPart<TownAccountPart>() && town == account?.TownID
            && delegation == TownAccountPart.Authority(grant, Signer);

        internal bool Current => Authorized() && grant.Remaining >= Amount && WorkEscrowPart.Spendable(Payer) - keep >= Amount;

        internal bool TryHold(string obligation, InventoryTransaction tx)
        {
            if ((!string.IsNullOrEmpty(namedJob) && namedJob != obligation)
                || !Current || !WorkEscrowPart.TryHold(Payer, obligation, Amount, tx)) return false;
            tx.Do(() => grant.Used += Amount, () => grant.Used -= Amount);
            tx.BeforeCommit(() => Authorized() && grant.Used >= Amount && WorkEscrowPart.Spendable(Payer) >= keep);
            return true;
        }
    }

    /// <summary>A designated public purse with its own physical balance.
    /// Ordinary settlement members have no authority by location or faction.</summary>
    public sealed class TownAccountPart : Part
    {
        public string TownID;
        public bool Suspended;

        internal static TownSignerPart Authority(WorkGrantPart grant, Entity signer)
        {
            var account = grant.ParentEntity?.GetPart<TownAccountPart>();
            if (account == null || account.Suspended || string.IsNullOrWhiteSpace(account.TownID)
                || signer == null || signer == grant.ParentEntity || signer.ID == grant.ParentEntity.ID) return null;
            TownSignerPart match = null;
            foreach (var part in grant.ParentEntity.Parts)
            {
                if (part is TownAccountPart && part != account) return null;
                if (part is not TownSignerPart signerPart || signerPart.GrantID != grant.GrantID
                    || signerPart.Signer != signer || signerPart.ParentEntity != grant.ParentEntity) continue;
                if (match != null || signerPart.Revoked) return null;
                match = signerPart;
            }
            return match;
        }
    }

    public sealed class TownSignerPart : Part
    {
        public Entity Signer;
        public string GrantID;
        public bool Revoked;
    }
}
