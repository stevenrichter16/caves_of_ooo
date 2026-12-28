namespace CavesOfOoo.Core
{
    /// <summary>Only a present, visible neighbor can give directions or
    /// show a counter receipt. These queries never generate a place.</summary>
    internal static class RoadReadout
    {
        internal static string ReceiptTime(int tick, string zoneID) =>
            $"Day {WorldClock.DayIndex(tick) + 1}, {WorldClock.BandName(WorldClock.GetBand(tick), WorldMap.GetDepth(zoneID))}";

        internal static string Inspect(Entity player, Entity subject, Cell cell)
        {
            if (player?.HasTag("Player") != true || subject == null || subject == player
                || cell == null || !cell.IsVisible || !cell.Explored || subject.SpatialZone != cell.ParentZone
                || subject.SpatialZone?.GetEntityCell(subject) != cell || !cell.Occupants.Contains(subject)
                || subject.GetPart<RenderPart>()?.Visible != true || !CommercialExchange.Beside(player, subject)
                || TradeSystem.TraderUnableToTrade(subject, out _)
                || FactionManager.GetFeelingUnfloored(subject, player) <= FactionManager.HOSTILE_THRESHOLD) return null;

            var trip = subject.GetPart<JourneyPart>();
            if (subject.GetPart<RoadTravelerPart>() is { } person && person.ParentEntity == subject)
                return person.Account(trip, Place(cell.ParentZone, person.Home), Place(cell.ParentZone, person.Destination));
            if (subject.GetPart<FreightStopsPart>() is { } work)
            {
                if (work.ParentEntity != subject || trip?.Enrolled != true || trip.WorkID != work.DutyID
                    || (uint)work.Counter >= (uint)trip.Steps.Count) return null;
                if (((IJourneyCustody)work).Interrupted(trip)) return "The delivery is on hold.";
                var order = work.Load;
                if (order != null && (order.EmployerID != trip.OwnerID || !order.HoldsLot(order.ExternalBox ?? subject))) return null;
                bool back = work.Stage is FreightStopStage.Empty or FreightStopStage.Returning or FreightStopStage.Finished;
                var leg = Leg(trip, cell, work.Counter, back, order is { ExternalBox: null } ? order.Cargo : null);
                return leg + RoadTimber.OnRoad(subject, work);
            }

            if (subject.GetPart<ExchangeDutyPart>() is { } exchange)
            {
                if (exchange.ParentEntity != subject || trip?.Enrolled != true || trip.WorkID != exchange.ID
                    || trip.OwnerID != exchange.Home?.ID || (uint)exchange.Counter >= (uint)trip.Steps.Count) return null;
                bool back = exchange.Stage == ExchangeStage.Swapped;
                var load = back ? exchange.Taken : exchange.Stage == ExchangeStage.Loaded ? exchange.Given : null;
                if (load != null && (!WorldResourceActions.Carried(subject, load)
                    || !CommercialLotPart.Matches(subject, load, back ? exchange.TakeKey : exchange.GiveKey, exchange.ID, 1))) return null;
                return Leg(trip, cell, exchange.Counter, back, load);
            }
            if (subject.GetPart<BarterDemandPart>() is { ReceivedAt: >= 0 } swap && swap.ReceivedAt <= WorldClock.CurrentTick)
                return $"{ReceiptTime(swap.ReceivedAt, cell.ParentZone.ZoneID)} · Traded salt for a ration from Tally.";

            PurchaseReceiptPart latest = null;
            foreach (var p in subject.Parts)
                if (p is PurchaseReceiptPart receipt && receipt.ParentEntity == subject
                    && receipt.Accepted && receipt.ReceivedAt >= 0
                    && receipt.ReceivedAt <= WorldClock.CurrentTick && (latest == null || receipt.ReceivedAt > latest.ReceivedAt)
                    && ShopSupplyPart.Find(subject, receipt.Purpose) is { } job && job.Site == cell.ParentZone.ZoneID)
                    latest = receipt;
            if (latest == null) return trip == null ? LastVisit(subject, cell.ParentZone) : null;
            string name = latest.Cargo?.GetPart<RenderPart>()?.DisplayName ?? "goods";
            var note = $"{ReceiptTime(latest.ReceivedAt, cell.ParentZone.ZoneID)} · Received {latest.Units} {name}." +
                (latest.UsedAt >= 0 ? " Used here." : "");
            if (subject.GetPart<RepeatCustomerPart>() is { Discounts: > 0 } regular)
                note += $" The regular client saved {regular.Saved} drams on repeat work.";
            return note;
        }

        static string LastVisit(Entity worker, Zone zone)
        {
            if (worker.GetPart<LocalPorterPart>() is not { Ledger: null }
                || worker.GetPart<TravelMemoryPart>() is not { } memory || memory.ParentEntity != worker) return null;
            var visits = memory.Events;
            for (int i = visits.Count - 1; i >= 0; i--)
            {
                var stop = visits[i];
                if (stop.Act == TravelAct.Counter && stop.At.ZoneID != zone.ZoneID && stop.Tick <= WorldClock.CurrentTick
                    && Place(zone, stop.At.ZoneID) is { } place)
                    return $"{ReceiptTime(stop.Tick, stop.At.ZoneID)} · Visited the counter in {place}.";
            }
            return null;
        }

        static string Place(Zone zone, string address)
        {
            var pos = WorldMap.FromZoneID(address);
            return WorldLocationContext.For(zone)?.WorldMap?.GetPOI(pos.x, pos.y)?.Name;
        }

        static string Leg(JourneyPart trip, Cell cell, int counter, bool back, Entity load)
        {
            var path = trip.Steps;
            var zone = cell.ParentZone;
            string place = Place(zone, path[back ? path.Count - 1 : counter].ZoneID) ?? "the next counter";
            string text = load == null ? $"Bound for {place}." : $"Carrying {load.GetDisplayName()} to {place}.";
            var from = trip.Current;
            if (trip.Suspended || trip.PendingVisit >= 0 || trip.Next is not { } next || next.ZoneID != zone.ZoneID
                || from.ZoneID != zone.ZoneID || zone.GetCell(from.X, from.Y, from.Level) != cell) return text;
            string row = next.Y == from.Y ? "" : next.Y < from.Y ? "north" : "south";
            string column = next.X == from.X ? "" : next.X < from.X ? "west" : "east";
            return row == "" && column == "" ? text : text + " Heading " + row + column + ".";
        }
    }
}
