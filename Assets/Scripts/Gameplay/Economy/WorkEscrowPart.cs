using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    [Flags]
    internal enum DeferredShare { None = 0, Wage = 1, Refund = 2 }

    /// <summary>One payer's refundable contribution to one obligation. A hold
    /// is attached to its actual purse so retail upkeep sees the liability.
    /// The caller retains the final receipt and owns the obligation ID.</summary>
    public sealed class WorkEscrowPart : Part
    {
        public string Obligation;
        public int Amount;
        private bool pending, closing;
        internal const string Earnings = "WorkPayReceived";

        internal static int Spendable(Entity payer)
        {
            long free = TradeSystem.GetDrams(payer);
            if (payer != null)
                foreach (var part in payer.Parts)
                    if (part is WorkEscrowPart hold && hold.ParentEntity == payer && hold.pending)
                        free -= hold.Amount;
            return (int)Math.Max(0L, free);
        }

        // Pending amounts still appear in the wallet. Committed amounts do not.
        internal static int RetailBalance(Entity payer)
        {
            long total = TradeSystem.GetDrams(payer);
            foreach (var part in payer.Parts)
                if (part is WorkEscrowPart hold && hold.ParentEntity == payer && !hold.pending)
                    total += Math.Max(0, hold.Amount);
            return (int)Math.Min(total, int.MaxValue);
        }

        internal static WorkEscrowPart Find(Entity payer, string key)
        {
            if (payer == null || string.IsNullOrEmpty(key)) return null;
            WorkEscrowPart found = null;
            foreach (var part in payer.Parts)
                if (part is WorkEscrowPart entry && entry.ParentEntity == payer && entry.Obligation == key)
                {
                    if (found != null) return null;
                    found = entry;
                }
            return found;
        }

        internal static bool TryHold(Entity payer, string key, int amount, InventoryTransaction tx)
        {
            if (tx == null || payer == null || string.IsNullOrEmpty(key) || amount <= 0
                || amount > Spendable(payer)
                || payer.Parts.Any(p => p is WorkEscrowPart entry && entry.Obligation == key)) return false;
            var hold = new WorkEscrowPart { Obligation = key, Amount = amount, pending = true };
            tx.Do(() => payer.AddPart(hold), () => payer.RemovePart(hold));
            tx.DeferCurrencyDebit(payer, amount);
            tx.BeforeCommit(() => Find(payer, key) == hold && hold.pending && hold.Amount == amount);
            tx.ApplyAtCommit(() => hold.pending = false, () => hold.pending = true);
            return true;
        }

        // One terminal settlement. Pay the actual worker and provider, returning
        // the unearned balance to this payer. No credit becomes usable early.
        internal bool TryClose(int expected, Entity provider, int price, Entity worker, int wage, InventoryTransaction tx)
            => Settle(expected, provider, price, worker, wage, DeferredShare.None, tx);

        // A named receipt on the agreement owns uncollected worker pay.
        // Refundable principal stays on this exact purse until returned.
        internal bool TrySettleShares(int expected, Entity worker, int earned, DeferredShare deferred, InventoryTransaction tx)
            => Settle(expected, null, 0, worker, earned, deferred, tx);

        bool Settle(int expected, Entity provider, int price, Entity worker, int wage, DeferredShare deferred, InventoryTransaction tx)
        {
            var payer = ParentEntity;
            string key = Obligation;
            if (tx == null || pending || closing || payer == null || expected <= 0 || Amount != expected
                || price < 0 || wage < 0 || (long)price + wage > expected
                || price > 0 && provider == null || wage > 0 && worker == null || Find(payer, key) != this
                || (deferred & ~(DeferredShare.Wage | DeferredShare.Refund)) != 0)
                return false;

            tx.Do(() => closing = true, () => closing = false);
            tx.BeforeCommit(() => closing && Find(payer, key) == this && Amount == expected && !pending);
            if (price > 0) tx.DeferCurrencyCredit(provider, price);
            if (wage > 0 && (deferred & DeferredShare.Wage) == 0) CreditWorker(worker, wage, tx);
            int refund = expected - price - wage;
            int retained = (deferred & DeferredShare.Refund) == 0 ? 0 : refund;
            if (refund > retained) tx.DeferCurrencyCredit(payer, refund);
            tx.ApplyAtCommit(() => { Amount = retained; closing = false; }, () => { Amount = expected; closing = true; });
            if (retained == 0) tx.AfterCommit(() => payer.RemovePart(this));
            return true;
        }

        internal static void CreditWorker(Entity worker, int wage, InventoryTransaction tx)
        {
            tx.DeferCurrencyCredit(worker, wage);
            bool had = worker.IntProperties.TryGetValue(Earnings, out int previous);
            tx.ApplyAtCommit(() => worker.IntProperties[Earnings] = 1,
                () => { if (had) worker.IntProperties[Earnings] = previous; else worker.IntProperties.Remove(Earnings); });
        }
    }
}
