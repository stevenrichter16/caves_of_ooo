using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>Only a present, visible neighbor can give directions or
    /// show a counter receipt. These queries never generate a place.</summary>
    internal static class RoadReadout
    {
        internal static string Inspect(Entity player, Entity subject, Cell cell)
        {
            if (player?.HasTag("Player") != true || subject == null || subject == player
                || cell == null || !cell.IsVisible || !cell.Explored || subject.SpatialZone != cell.ParentZone
                || subject.SpatialZone?.GetEntityCell(subject) != cell || !cell.Occupants.Contains(subject)
                || subject.GetPart<RenderPart>()?.Visible != true || !CommercialExchange.Beside(player, subject)
                || TradeSystem.TraderUnableToTrade(subject, out _)
                || FactionManager.GetFeelingUnfloored(subject, player) <= FactionManager.HOSTILE_THRESHOLD) return null;

            if (subject.GetPart<FreightStopsPart>() is { } work && subject.GetPart<JourneyPart>() is { } trip)
            {
                bool returning = work.Stage is FreightStopStage.Empty or FreightStopStage.Returning or FreightStopStage.Finished;
                var order = returning ? work.Return : work.Outward;
                var load = order?.Phase == CommercialPhase.InTransit
                    && order.Cargo?.GetPart<PhysicsPart>()?.InInventory == subject ? order.Cargo.GetDisplayName() : null;
                string place = Place(subject.SpatialZone, trip.Steps[returning ? trip.Steps.Count - 1 : work.Counter].ZoneID);
                string route = Direction(trip.Steps, trip.Cursor, cell.ParentZone.ZoneID);
                return (load == null ? "Bound for " : "Carrying " + load + " to ") + place + "." + route;
            }

            if (subject.GetPart<ExchangeDutyPart>() is { } exchange && subject.GetPart<JourneyPart>() is { } barter)
            {
                bool back = exchange.Stage == ExchangeStage.Swapped;
                var load = back ? exchange.Taken : exchange.Given;
                string place = Place(cell.ParentZone, barter.Steps[back ? barter.Steps.Count - 1 : exchange.Counter].ZoneID);
                return (load?.GetPart<PhysicsPart>()?.InInventory == subject ? "Carrying " + load.GetDisplayName() + " to " : "Bound for ")
                    + place + "." + Direction(barter.Steps, barter.Cursor, cell.ParentZone.ZoneID);
            }
            if (subject.GetPart<BarterDemandPart>() is { ReceivedAt: >= 0 } swap && swap.ReceivedAt <= WorldClock.CurrentTick)
                return $"Day {WorldClock.DayIndex(swap.ReceivedAt) + 1} · Traded salt for a ration from Tally.";

            CommercialOrderPart latest = null;
            foreach (var p in subject.Parts)
                if (p is CommercialOrderPart receipt && receipt.ParentEntity == subject
                    && receipt.Phase == CommercialPhase.Accepted && receipt.ReceivedAt >= 0
                    && receipt.ReceivedAt <= WorldClock.CurrentTick && (latest == null || receipt.ReceivedAt > latest.ReceivedAt)
                    && ShopSupplyPart.Find(subject, receipt.Purpose) is { } job && job.Site == cell.ParentZone.ZoneID)
                    latest = receipt;
            if (latest == null) return null;
            string name = latest.Cargo?.GetPart<RenderPart>()?.DisplayName ?? "goods";
            var note = $"Day {WorldClock.DayIndex(latest.ReceivedAt) + 1} · Received {latest.Units} {name}." +
                (latest.UsedAt >= 0 ? " Used here." : "");
            if (subject.GetPart<RepeatCustomerPart>() is { Discounts: > 0 } regular)
                note += $" The regular client saved {regular.Saved} drams on repeat work.";
            return note;
        }

        static string Place(Zone zone, string address)
        {
            var pos = WorldMap.FromZoneID(address);
            return WorldLocationContext.For(zone)?.WorldMap?.GetPOI(pos.x, pos.y)?.Name ?? "the next counter";
        }

        static string Direction(IReadOnlyList<TravelPoint> path, int at, string zone)
        {
            if (at + 1 >= path.Count || path[at+1].ZoneID != zone) return "";
            var from = path[at]; var next = path[at+1];
            string row = next.Y == from.Y ? "" : next.Y < from.Y ? "north" : "south";
            string column = next.X == from.X ? "" : next.X < from.X ? "west" : "east";
            return " Heading " + row + column + ".";
        }
    }
}
