using System;
using System.Collections.Generic;
using System.IO;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>A frozen set of willing signers, before any reservation.
    /// The owner of a job supplies the exact wage and intended beneficiaries.</summary>
    internal sealed class WorkBid
    {
        internal readonly IReadOnlyList<WorkPledge> Shares;
        internal readonly int Wage;
        readonly Entity proposedWorker;
        readonly string workerID;

        WorkBid(Entity worker, WorkPledge[] shares, int wage)
        {
            proposedWorker = worker;
            workerID = worker.ID;
            Shares = Array.AsReadOnly(shares);
            Wage = wage;
        }

        internal static WorkBid Propose(Entity worker, string purpose, ShiftWindow window, int wage, params WorkPledge[] shares)
        {
            if (string.IsNullOrWhiteSpace(worker?.ID) || wage <= 0 || shares == null || shares.Length < 1 || shares.Length > 64)
                return null;
            var purses = new HashSet<string>(StringComparer.Ordinal);
            var signers = new HashSet<string>(StringComparer.Ordinal);
            int remainder = wage;
            foreach (var share in shares)
            {
                if (share == null || share.Purpose != purpose || share.Window.Start != window.Start
                    || share.Window.End != window.End || !share.Current
                    || worker.ID == share.PayerID || worker.ID == share.SignerID
                    || !purses.Add(share.PayerID) || !signers.Add(share.SignerID) || share.Amount > remainder) return null;
                remainder -= share.Amount;
            }
            if (remainder != 0) return null;
            var sorted = (WorkPledge[])shares.Clone();
            Array.Sort(sorted, (a, b) => string.CompareOrdinal(a.PayerID, b.PayerID));
            return new WorkBid(worker, sorted, wage);
        }

        internal bool Current()
        {
            foreach (var share in Shares) if (!share.Current) return false;
            return true;
        }

        internal WorkReceipt TryReserve(Entity agreement, string key, Entity worker, InventoryTransaction tx)
        {
            if (tx == null || string.IsNullOrWhiteSpace(agreement?.ID) || string.IsNullOrWhiteSpace(key)
                || worker != proposedWorker || worker.ID != workerID || !Current() || SharedFundingPart.Find(agreement, key) != null) return null;
            foreach (var share in Shares)
            {
                if (worker.ID == share.SignerID || worker.ID == share.PayerID || !share.TryHold(key, tx)) return null;
                tx.BeforeCommit(() => WorkEscrowPart.Find(share.Payer, key)?.Amount == share.Amount
                    && worker.ID == workerID);
            }
            if (Shares.Count == 1) return new WorkReceipt(key, worker, Shares[0]);
            var pool = new SharedFundingPart();
            pool.Begin(key, Shares);
            tx.Do(() => agreement.AddPart(pool), () => agreement.RemovePart(pool));
            tx.BeforeCommit(() => SharedFundingPart.Find(agreement, key) == pool);
            return new WorkReceipt(key, worker, agreement);
        }
    }

    /// <summary>The only list of contributors for a pooled obligation.
    /// Actual refundable money stays attached to each payer. No shadow pot.</summary>
    public sealed class SharedFundingPart : Part, ISaveSerializable
    {
        public override string Name => "SharedFunding";
        internal string Key { get; private set; }
        readonly List<WorkContribution> sources = new List<WorkContribution>();
        internal int Total
        {
            get
            {
                int total = 0;
                foreach (var source in sources) total = checked(total + source.Amount);
                return total;
            }
        }

        internal static SharedFundingPart Find(Entity agreement, string key)
        {
            if (agreement == null) return null;
            SharedFundingPart match = null;
            foreach (var part in agreement.Parts)
                if (part is SharedFundingPart pool && pool.Key == key && pool.ParentEntity == agreement)
                {
                    if (match != null) return null;
                    match = pool;
                }
            return match;
        }

        internal void Begin(string key, IReadOnlyList<WorkPledge> sorted)
        {
            if (Key != null) throw new InvalidOperationException("A pool is already funded.");
            Key = key;
            foreach (var share in sorted) sources.Add(new WorkContribution(share));
        }

        internal WorkContribution FindSource(Entity payer) => sources.Find(source => source.Payer == payer);

        // Apportion the one rounded wage with largest remainders. Payer ID
        // breaks ties independently of callback and proposal order.
        internal bool Settle(Entity worker, int earned, DeferredShare defer, InventoryTransaction tx)
        {
            int total = Total, remaining = earned;
            var costs = new int[sources.Count];
            var order = new int[sources.Count];
            var remainders = new long[sources.Count];
            for (int i = 0; i < sources.Count; i++)
            {
                long product = (long)sources[i].Amount * earned;
                costs[i] = (int)(product / total);
                remainders[i] = product % total;
                remaining -= costs[i];
                order[i] = i;
            }
            Array.Sort(order, (i, j) => remainders[i] != remainders[j]
                ? remainders[j].CompareTo(remainders[i]) : string.CompareOrdinal(sources[i].PayerID, sources[j].PayerID));
            for (int i = 0; i < remaining; i++) costs[order[i]]++;
            for (int i = 0; i < sources.Count; i++)
                if (!sources[i].Settle(Key, worker, costs[i], defer, tx)) return false;
            return true;
        }

        public void Save(SaveWriter writer)
        {
            writer.Write(1);
            writer.WriteString(Key);
            writer.Write(sources.Count);
            foreach (var source in sources) source.Save(writer);
        }

        public void Load(SaveReader reader)
        {
            if (reader.ReadInt() != 1) throw new InvalidDataException("Unknown pool format.");
            Key = reader.ReadString();
            int count = reader.ReadInt();
            if (string.IsNullOrWhiteSpace(Key) || count < 2 || count > 64) throw new InvalidDataException("Invalid funding pool.");
            sources.Clear();
            long total = 0;
            string prior = null;
            for (int i = 0; i < count; i++)
            {
                var source = new WorkContribution(reader, 5, out _);
                total += source.Amount;
                if (string.CompareOrdinal(prior, source.PayerID) >= 0 || total > int.MaxValue)
                    throw new InvalidDataException("Invalid pool contribution.");
                sources.Add(source);
                prior = source.PayerID;
            }
        }
    }
}
