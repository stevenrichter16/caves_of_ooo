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

        // A successful arrival remains in the journal even if we are
        // separated later. Only describe a visit in progress while together.
        internal bool Together(Entity guest, Entity counter)
        {
            if (Kind != RoadPurpose.Visit || Result != VisitResult.Met || guest != ParentEntity || Host != counter
                || guest?.SpatialZone is not { } zone || zone.ZoneID != Destination
                || WorldClock.CurrentTick >= LeaveAt || guest.GetPart<JourneyPart>() is not { PendingVisit: >= 0 } trip
                || !MyTrip(trip) || trip.Current.ZoneID != Destination) return false;
            return CommercialExchange.Beside(guest, counter) && CommercialExchange.Willing(guest, counter)
                && WorldResourceActions.DisclosedGroundOccupant(guest, zone, zone.GetEntityCell(guest))
                && WorldResourceActions.DisclosedGroundOccupant(counter, zone, zone.GetEntityCell(counter));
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
                if (outwards || LastVisit < 0)
                {
                    if (actor.SpatialZone?.ZoneID != Destination) return $"I'm off to {destination}. {Reason}";
                    return RoadID == TradeFounding.SaltRoad ? "I've come to see a friend about a new song." : Reason;
                }
                if (Result == VisitResult.Absent) return $"I missed my friend in {destination}." + back;
                if (there && Together(actor, Host))
                {
                    if (RoadID == TradeFounding.SaltRoad)
                        return $"I'm learning a new song. I'll be singing it all the way back to {home}.";
                    if (RoadID == TradeFounding.IntakeRoad)
                        return "I can ask about reeds in a letter. Hard to hear a friend laugh that way.";
                    return "Just catching up. We don't see each other much.";
                }
                return $"I saw my friend in {destination}." + back;
            }
            if (Kind == RoadPurpose.Market)
            {
                string goods = TradeSystem.GetTraderStock(actor).FirstOrDefault(i => LooseStock.IsFree(i))?.GetDisplayName();
                string where = there ? $"I'm here for the {destination} market."
                    : back.Length > 0 ? back.TrimStart() : $"I carry goods from {home} to {destination}.";
                return where + (goods == null ? " Nothing spare today." : $" Need anything? I've got {goods}.");
            }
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
