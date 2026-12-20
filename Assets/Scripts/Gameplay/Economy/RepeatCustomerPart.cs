using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // An optional rule for one local job. Only paid work builds credit.
    // A gap ends the run, and a low purse preserves the ordinary price.
    public sealed class RepeatCustomerPart : Part
    {
        public string Use;
        public Entity Client;
        public int Every = 4, MaxGap = 3 * WorldClock.DayLengthTicks, Reserve = 50;
        public int Last = -1, Streak, Discounts, Saved, LastPrice;

        internal bool Applies(PaidCounterWorkPart job) => job?.ParentEntity == ParentEntity
            && Client != null && job.Customer == Client && Use == job.Use && Every >= 2 && MaxGap > 0 && Reserve >= 0;

        int Prior(int now) => Last < 0 || now <= Last || now - Last > MaxGap ? 0 : Streak;
        internal int Price(PaidCounterWorkPart job, int now) =>
            Applies(job) && job.Fee > 1 && Prior(now) == Every - 1
            && WorkEscrowPart.Spendable(ParentEntity) >= Reserve + 1L ? job.Fee - 1 : job.Fee;

        internal void Record(PaidCounterWorkPart job, int price, int now, InventoryTransaction tx)
        {
            var snapshot = (Last, Streak, Discounts, Saved, LastPrice);
            int discount = job.Fee - price, next = (Prior(now) + 1) % Every;
            tx.BeforeCommit(() => Applies(job) && Price(job, now) == price
                && snapshot == (Last, Streak, Discounts, Saved, LastPrice));
            tx.ApplyAtCommit(() =>
            {
                Last = now; Streak = next; LastPrice = price;
                if (discount > 0) { Discounts++; Saved += discount; }
            }, () => (Last, Streak, Discounts, Saved, LastPrice) = snapshot);
        }
    }
}
