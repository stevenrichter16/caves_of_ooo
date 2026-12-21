using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>A worker or fixture can point a visitor to a live bid.
    /// Only the buyer can inspect and pay for the goods.</summary>
    public sealed class CounterBidNoticePart : Part, IDescribeQuickWorldState, IMenuStatus
    {
        public Entity Counter;
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 26;

        public string DescribeState(DescribeContext context)
        {
            if (context.Owner != ParentEntity || Counter?.GetPart<CounterBidPart>() is not { } bid
                || Counter.SpatialZone != ParentEntity.SpatialZone || !bid.Quote(out var offer)) return null;
            return bid.Notice(offer.Price, "to " + Counter.GetDisplayName());
        }

        public void AppendMenuStatus(DescribeContext context, List<string> lines)
        {
            if (DescribeState(context) is string note) lines.Add(note);
        }
    }
}
