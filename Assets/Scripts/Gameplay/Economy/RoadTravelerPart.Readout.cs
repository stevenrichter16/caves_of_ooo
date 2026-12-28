namespace CavesOfOoo.Core
{
    public sealed partial class RoadTravelerPart : IDescribeQuickWorldState
    {
        internal const string Conversation = "RoadTraveler";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 38;

        public string DescribeState(DescribeContext context)
        {
            if (context.Owner != ParentEntity) return null;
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
            if (trip == null && !NeedsPanel) return AtStall() ? StallNews() : "I need to get back to my stall.";
            if (trip == null && HasGoods()) return $"I've got {ItemName} for my stall. Time to get those books dry.";
            if (outwards && HasGoods()) return $"I found {ItemName} on the way. I'll finish my walk.";
            if (outwards)
                return actor.SpatialZone?.ZoneID == Destination
                    ? $"{Reason} I came to {destination} for {ItemName}. Have you one to sell?"
                    : $"{Reason} I couldn't find {ItemName} at home. I'll try {destination}. Have you one to sell?";
            if (Result is not (VisitResult.Supplied or VisitResult.Bought) && HasGoods())
                return $"I've got {ItemName} now. Just what I needed." + back;
            if (Result == VisitResult.TurnedBack)
                return $"I couldn't get to the counter in {destination}. I turned back." + back;
            if (LastVisit < 0) return $"{Reason} I'm looking for {ItemName}. I might try {destination}.";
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
