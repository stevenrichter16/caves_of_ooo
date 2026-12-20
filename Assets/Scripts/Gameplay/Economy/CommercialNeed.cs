using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    internal interface ICommercialNeed
    {
        string Purpose { get; }
        int OpenUnits(Entity sample, int tick);
    }

    // One reference can appear in both the booking record and the carrier's
    // handoff. Both must describe the same quantity. Released orders contribute zero.
    internal interface IInboundStock
    {
        string Allocation { get; }
        string Purpose { get; }
        int Outstanding { get; }
    }

    internal static class CommercialNeed
    {
        internal static int Inbound(Entity recipient, string purpose, string except = null)
        {
            Dictionary<string, int> seen = null;
            long total = 0;
            foreach (var part in recipient.Parts)
            {
                if (part is not IInboundStock leg || part.ParentEntity != recipient || leg.Purpose != purpose)
                    continue;
                int outstanding = leg.Outstanding;
                if (outstanding == 0) continue;
                if (string.IsNullOrEmpty(leg.Allocation) || outstanding < 0) return int.MaxValue;
                if (leg.Allocation == except) continue;
                seen ??= new Dictionary<string, int>(StringComparer.Ordinal);
                if (seen.TryGetValue(leg.Allocation, out int units))
                {
                    if (units != outstanding) return int.MaxValue;
                    continue;
                }
                seen.Add(leg.Allocation, outstanding);
                total += outstanding;
            }
            return (int)Math.Min(total, int.MaxValue);
        }

        internal static int Room(Entity recipient, string purpose, Entity sample, int tick, string except = null)
        {
            if (sample == null || tick < 0 || string.IsNullOrEmpty(purpose)
                || !MerchantStockService.CounterAvailable(recipient)) return 0;
            ICommercialNeed job = null;
            foreach (var part in recipient.Parts)
            {
                if (part.ParentEntity != recipient || part is not ICommercialNeed candidate
                    || candidate.Purpose != purpose) continue;
                if (job != null) return 0;
                job = candidate;
            }
            if (job == null) return 0;
            return (int)Math.Max(0L, (long)job.OpenUnits(sample, tick) - Inbound(recipient, purpose, except));
        }
    }
}
