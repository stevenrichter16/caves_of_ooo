using System.IO;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>One named source of funds. Amount is the agreed maximum.
    /// Outstanding principal remains solely in the payer's actual hold.</summary>
    internal sealed class WorkContribution
    {
        internal readonly Entity Payer;
        internal readonly string PayerID, GrantID;
        internal readonly int Amount;
        internal int Cost { get; private set; }
        internal bool RefundDue { get; private set; }

        internal WorkContribution(WorkPledge pledge)
        {
            Payer = pledge.Payer;
            PayerID = pledge.PayerID;
            GrantID = pledge.GrantID;
            Amount = pledge.Amount;
        }

        internal WorkContribution(SaveReader r, int version, out Entity worker)
        {
            PayerID = r.ReadString();
            GrantID = r.ReadString();
            Payer = r.ReadEntityReference();
            worker = version < 5 ? r.ReadEntityReference() : null;
            Amount = r.ReadInt();
            if (version >= 4) { Cost = r.ReadInt(); RefundDue = r.ReadBool(); }
            if (string.IsNullOrWhiteSpace(PayerID) || string.IsNullOrWhiteSpace(GrantID)
                || Amount <= 0 || Cost < 0 || Cost > Amount || (RefundDue && Cost == Amount))
                throw new InvalidDataException("Invalid work contribution.");
        }

        internal void Save(SaveWriter w)
        {
            w.WriteString(PayerID);
            w.WriteString(GrantID);
            w.WriteEntityReference(Payer);
            w.Write(Amount);
            w.Write(Cost);
            w.Write(RefundDue);
        }

        bool MayReturn(int amount, InventoryTransaction tx)
        {
            var grant = WorkGrantPart.Find(Payer, GrantID);
            bool Valid() => Payer?.ID == PayerID && WorkReceipt.CanCredit(Payer, amount)
                && grant != null && grant.Used >= amount && WorkGrantPart.Find(Payer, GrantID) == grant;
            if (!Valid()) return false;
            tx.BeforeCommit(Valid);
            return grant.Refund(amount, tx);
        }

        internal bool Settle(string key, Entity worker, int earned, DeferredShare defer, InventoryTransaction tx)
        {
            int refund = Amount - earned;
            bool due = refund > 0 && !MayReturn(refund, tx);
            if (due) defer |= DeferredShare.Refund;
            if (Payer?.ID != PayerID || WorkEscrowPart.Find(Payer, key)?.TrySettleShares(Amount, worker, earned, defer, tx) != true)
                return false;
            tx.ApplyAtCommit(() => { Cost = earned; RefundDue = due; }, () => { Cost = 0; RefundDue = false; });
            return true;
        }

        internal bool TryReturn(string key, InventoryTransaction tx)
        {
            int amount = Amount - Cost;
            if (!RefundDue || !MayReturn(amount, tx)
                || WorkEscrowPart.Find(Payer, key)?.TryClose(amount, null, 0, null, 0, tx) != true) return false;
            tx.ApplyAtCommit(() => RefundDue = false, () => RefundDue = true);
            return true;
        }
    }

    /// <summary>An accepted job's settlement key, exact participants and
    /// durable payment receipt. Never retries a spent amount.</summary>
    internal sealed class WorkReceipt
    {
        internal readonly string Key;
        internal readonly Entity Worker;
        internal readonly WorkContribution Source;
        readonly Entity poolOwner;
        internal SharedFundingPart Pool => SharedFundingPart.Find(poolOwner, Key);
        internal Entity Payer => Source?.Payer;
        internal int Wage => Source?.Amount ?? Pool?.Total ?? 0;
        internal bool Closed { get; private set; }
        internal int Earned { get; private set; }
        internal int WageDue { get; private set; }
        bool pending;

        internal WorkReceipt(string key, Entity worker, WorkPledge pledge)
        {
            Key = key;
            Worker = worker;
            Source = new WorkContribution(pledge);
        }

        internal WorkReceipt(string key, Entity worker, Entity owner)
        {
            Key = key;
            Worker = worker;
            poolOwner = owner;
        }

        internal static bool CanCredit(Entity party, int amount) => party?.SpatialZone != null
            && !CombatSystem.IsDeathHandled(party) && TradeSystem.GetDrams(party) <= int.MaxValue - amount;

        bool Lock(InventoryTransaction tx)
        {
            if (tx == null || pending) return false;
            tx.Do(() => pending = true, () => pending = false);
            tx.ApplyAtCommit(() => pending = false, () => pending = true);
            return true;
        }

        internal bool TrySettle(int earned, InventoryTransaction tx)
        {
            if (Closed || earned < 0 || Wage <= 0 || earned > Wage || !Lock(tx)) return false;
            bool unpaid = earned > 0 && !CanCredit(Worker, earned);
            if (earned > 0 && !unpaid) tx.BeforeCommit(() => CanCredit(Worker, earned));
            var defer = unpaid ? DeferredShare.Wage : DeferredShare.None;
            if (Source != null)
            {
                if (!Source.Settle(Key, Worker, earned, defer, tx)) return false;
            }
            else
            {
                var pool = Pool;
                if (!pool.Settle(Worker, earned, defer, tx)) return false;
                tx.BeforeCommit(() => Pool == pool);
            }
            tx.ApplyAtCommit(() => { Closed = true; Earned = earned; WageDue = unpaid ? earned : 0; },
                () => { Closed = false; Earned = WageDue = 0; });
            return true;
        }

        internal bool TryCollect(Entity beneficiary, InventoryTransaction tx)
        {
            if (!Closed || beneficiary == null) return false;
            if (beneficiary != Worker)
            {
                var source = Source ?? Pool?.FindSource(beneficiary);
                if (source?.Payer != beneficiary || !source.RefundDue || !Lock(tx)) return false;
                tx.BeforeCommit(() => (Source ?? Pool?.FindSource(beneficiary)) == source);
                return source.TryReturn(Key, tx);
            }
            int unpaid = WageDue;
            if (unpaid <= 0 || !CanCredit(Worker, unpaid) || !Lock(tx)) return false;
            tx.BeforeCommit(() => WageDue == unpaid && CanCredit(Worker, unpaid));
            WorkEscrowPart.CreditWorker(Worker, unpaid, tx);
            tx.ApplyAtCommit(() => WageDue = 0, () => WageDue = unpaid);
            return true;
        }

        internal void Save(SaveWriter w)
        {
            if (pending) throw new System.InvalidOperationException("Pending wage settlement.");
            w.WriteString(Key);
            w.WriteEntityReference(Worker);
            w.Write(Source != null);
            if (Source != null) Source.Save(w);
            else w.WriteEntityReference(poolOwner);
            w.Write(Closed);
            w.Write(Earned);
            w.Write(WageDue);
        }

        internal WorkReceipt(SaveReader r, int version)
        {
            Key = r.ReadString();
            if (version < 5) Source = new WorkContribution(r, version, out Worker);
            else
            {
                Worker = r.ReadEntityReference();
                if (r.ReadBool()) Source = new WorkContribution(r, version, out _);
                else poolOwner = r.ReadEntityReference();
            }
            if (version >= 4) { Closed = r.ReadBool(); Earned = r.ReadInt(); WageDue = r.ReadInt(); }
            if (string.IsNullOrWhiteSpace(Key) || Source != null && Earned != Source.Cost || WageDue < 0 || WageDue > Earned
                || Source == null && poolOwner == null || !Closed && (Earned > 0 || Source?.RefundDue == true))
                throw new InvalidDataException("Invalid payment receipt.");
        }
    }
}
