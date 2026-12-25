using System.Linq;

namespace CavesOfOoo.Core
{
    public sealed partial class RoadTravelerPart : IDescribeQuickWorldState
    {
        internal const string Conversation = "RoadTraveler";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 38;

        public string DescribeState(DescribeContext context)
        {
            // Gleaners already have the porter's road readout.
            if (context.Owner != ParentEntity || ParentEntity.HasPart<LocalPorterPart>()) return null;
            return RoadReadout.Inspect(context.Viewer, ParentEntity, context.Cell);
        }

        internal string Account(JourneyPart trip, string home, string destination)
        {
            var actor = ParentEntity;
            if (home == null || destination == null ||
                (trip == null ? !string.IsNullOrEmpty(WorkID) || actor.SpatialZone?.ZoneID != Home : !MyTrip(trip)))
                return null;
            bool there = trip?.PendingVisit >= 0;
            bool outwards = trip != null && Result == VisitResult.Outward;
            string back = trip != null && !there && !outwards ? $" I'm heading home to {home}." : "";
            if (Kind == RoadPurpose.Visit)
            {
                if (outwards || LastVisit < 0) return $"I'm off to {destination}. {Reason}";
                if (Result == VisitResult.Absent) return $"I missed my friend in {destination}." + back;
                if (there) return "Just catching up. We don't see each other much.";
                return $"I saw my friend in {destination}." + back;
            }
            if (Kind == RoadPurpose.Market)
            {
                string goods = TradeSystem.GetTraderStock(actor).FirstOrDefault(i => LooseStock.IsFree(i))?.GetDisplayName();
                string where = there ? $"I'm here for the {destination} market."
                    : back.Length > 0 ? back.TrimStart() : $"I carry goods from {home} to {destination}.";
                return where + (goods == null ? " Nothing spare today." : $" Need anything? I've got {goods}.");
            }
            if (outwards && HasGoods()) return "I found what I needed on the way. I'll finish my walk.";
            if (outwards) return $"{Reason} I couldn't find {ItemName} at home. I'll try {destination}. Have you one to sell?";
            if (Result == VisitResult.TurnedBack)
                return HasGoods() ? "I found what I needed along the way." + back
                    : $"I couldn't get to the counter in {destination}. I turned back." + back;
            if (LastVisit < 0) return HasGoods() ? "Found what I needed. Saved me a long walk."
                : $"{Reason} I'm looking for {ItemName}.";
            string news = Result switch
            {
                VisitResult.Supplied => $"I found {ItemName} before I got to the counter.",
                VisitResult.Bought => $"I bought {ItemName} in {destination} for {LastPrice} dram{(LastPrice == 1 ? "" : "s")}.",
                VisitResult.TooDear => $"I couldn't afford {ItemName} in {destination}.",
                VisitResult.Absent => $"I missed the seller in {destination}.",
                VisitResult.Unavailable => $"I went to {destination} for {ItemName}. None to spare.",
                _ => $"I couldn't strike a deal for {ItemName} in {destination}."
            };
            return news + back;
        }
    }
}
