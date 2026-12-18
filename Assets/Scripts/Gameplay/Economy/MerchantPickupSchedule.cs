using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public sealed partial class MerchantPickupPart
    {
        private const string Schedule = "MerchantPickupSchedule|", Stop = "MerchantPickupStop|";
        private const int RetryTicks = 60;
        private const int DailyReturnSteps = 64;

        public Entity ScheduleSeller, ScheduleBox;
        public RecordedRoute ScheduleWalk;
        public string ScheduleId, ScheduleNote;
        // Older agreements can still dispatch a single eligible stack of any accepted material.
        public string ScheduleMaterial, ScheduleMaterialName;
        public int ScheduleX, ScheduleY, SchedulePlacement, ScheduleMinimumPrice;
        public int NextCollectionTick, NextScheduleCheck;

        private static bool IsScheduleCommand(string command) =>
            command.StartsWith(Schedule, StringComparison.Ordinal) || command.StartsWith(Stop, StringComparison.Ordinal);

        private static int NextDawn(int now)
        {
            long next = (long)now + WorldClock.DayLengthTicks - WorldClock.TickOfDay(now);
            return next <= int.MaxValue ? (int)next : -1;
        }

        private static string DawnLabel(int tick) =>
            $"day {WorldClock.DayIndex(tick) + 1}, {WorldClock.BandName(WorldClock.GetBand(tick), 0)}";

        private bool ScheduleMatches(Entity actor, Entity box, Zone zone) =>
            ScheduleId != null && actor != null && box != null && actor == ScheduleSeller && box == ScheduleBox
            && LocalGatheringClaims.Alive(actor) && actor.SpatialZone == zone && FieldSitePart.StandingBox(box, zone)
            && zone.GetEntityPosition(box) == (ScheduleX, ScheduleY)
            && box.GetPart<PackableFixturePart>().PlacementSerial == SchedulePlacement;

        private string ScheduleDescription(Entity viewer, Zone zone)
        {
            if (ScheduleId == null || viewer != ScheduleSeller) return null;
            string site = ScheduleMaterialName == null ? $"Daily pickup from the box at {ScheduleX},{ScheduleY}."
                : $"Daily pickup of {ScheduleMaterialName} from the box at {ScheduleX},{ScheduleY}.";
            if (ScheduleWalk != null) site += $" The porter follows {ScheduleWalk.Name} to the buyer.";
            if (!ScheduleMatches(viewer, ScheduleBox, zone))
                return site + " Collection is paused until you restore the agreed setup or make a new schedule.";
            if (NextCollectionTick < 0) return site + " No further pickup time is available.";
            if (WorldClock.CurrentTick < NextCollectionTick) return site + $" Next attempt on {DawnLabel(NextCollectionTick)}.";
            return site + " A pickup is due." + (ScheduleNote == null ? "" : " " + ScheduleNote);
        }

        private IEnumerable<Quote> ScheduleChoices(Entity actor, Entity box, string material, Zone zone)
        {
            if (TryQuote(actor, zone, box, material, out var ordinary, out _, dailyReturn: true)) yield return ordinary;
            foreach (var route in SavedWalks(actor))
                if (TryQuote(actor, zone, box, material, out var guided, out _, dailyReturn: true, recorded: route)) yield return guided;
        }

        private void AddScheduleQuote(Entity actor, Entity box, string site, Quote quote, InventoryActionList actions)
        {
            int next = NextDawn(WorldClock.CurrentTick);
            if (ScheduleId != null || next < 0) return;
            int minimum = TradeSystem.GetSellPrice(quote.Cargo, TradeSystem.GetTradePerformance(actor), Buyer, 1);
            if (minimum <= 0) return;
            if (quote.Walk == null)
                BookedFreightWalk.AddOccupiedStartRows(actions, "Schedule merchant pickup", actor, Worker,
                    box.SpatialZone.GetEntityCell(Buyer), loadedFrom: box.SpatialZone.GetEntityCell(box), maximumSteps: DailyReturnSteps);
            var (x, y) = box.SpatialZone.GetEntityPosition(box);
            string via = quote.Walk == null ? "" : $" via {quote.Walk.Route.Name}";
            actions.AddActionWithHint("Schedule merchant pickup",
                $"schedule daily pickup of {InventoryPart.GetUnitDisplayName(quote.Cargo)} from {site}{via} (At least {DramAmount(minimum)} per unit)", ScheduleKey(quote, minimum, next),
                $"Recheck {DawnLabel(next)}. Up to {LotText(quote)} at {x},{y} with this load. {WalkingTerms(quote)} "
                    + $"Buyer pays the fare. Collect from {PickupBuyerName} after delivery. {DailyReturnSteps} steps max loaded.",
                '\0', 54, time: ActionTime.Free);
        }

        private static string ScheduleKey(Quote quote, int minimum, int tick) => $"{Schedule}{minimum}|{tick}|{quote.Command}";

        private void AddStopSchedule(Entity actor, Zone zone, InventoryActionList actions)
        {
            string status = ScheduleDescription(actor, zone);
            if (status == null) return;
            actions.AddActionWithHint("Stop pickup schedule", "stop daily pickup", Stop + ScheduleId,
                status + " This stops future orders. Any current delivery continues.", '\0', 54, time: ActionTime.Free);
        }

        private bool ChangeSchedule(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            if (command == Stop + ScheduleId && ScheduleId != null && actor == ScheduleSeller)
            {
                if (!tx.TryClaim(Buyer, actor, Name)) return false;
                var prior = (ScheduleId, ScheduleSeller, ScheduleBox, ScheduleNote, ScheduleMaterial, ScheduleMaterialName, ScheduleWalk);
                tx.Do(() => { ScheduleId = ScheduleNote = ScheduleMaterial = ScheduleMaterialName = null; ScheduleSeller = ScheduleBox = null; ScheduleWalk = null; },
                    () => (ScheduleId, ScheduleSeller, ScheduleBox, ScheduleNote, ScheduleMaterial, ScheduleMaterialName, ScheduleWalk) = prior);
                tx.AfterCommit(() => MessageLog.Add("Daily pickups are stopped."));
                return true;
            }

            int day = NextDawn(WorldClock.CurrentTick);
            if (!command.StartsWith(Schedule, StringComparison.Ordinal) || ScheduleId != null || day < 0) return false;
            foreach (var (box, material) in BoxMaterials(zone))
                foreach (var quote in ScheduleChoices(actor, box, material, zone))
                {
                    int minimum = TradeSystem.GetSellPrice(quote.Cargo, TradeSystem.GetTradePerformance(actor), Buyer, 1);
                    if (minimum > 0 && command == ScheduleKey(quote, minimum, day))
                        return StartSchedule(actor, box, material, zone, quote, minimum, day, command, tx);
                }
            return false;
        }

        private bool StartSchedule(Entity actor, Entity box, string material, Zone zone, Quote quote,
            int minimum, int day, string command, InventoryTransaction tx)
        {
            if (!Claim(tx, actor, quote.Cargo) || !tx.TryClaim(box, actor, Name)) return false;
            string id = Guid.NewGuid().ToString("N");
            var prior = (ScheduleId, ScheduleSeller, ScheduleBox, ScheduleNote, ScheduleX, ScheduleY,
                SchedulePlacement, ScheduleMinimumPrice, NextCollectionTick, NextScheduleCheck, ScheduleMaterial, ScheduleMaterialName, ScheduleWalk);
            tx.Do(() =>
            {
                ScheduleId = id; ScheduleSeller = actor; ScheduleBox = box; ScheduleNote = null;
                (ScheduleX, ScheduleY) = zone.GetEntityPosition(box);
                SchedulePlacement = box.GetPart<PackableFixturePart>().PlacementSerial;
                ScheduleMinimumPrice = minimum;
                ScheduleWalk = quote.Walk?.Route;
                ScheduleMaterial = material;
                ScheduleMaterialName = InventoryPart.GetUnitDisplayName(quote.Cargo);
                NextCollectionTick = day;
                NextScheduleCheck = day;
            }, () => (ScheduleId, ScheduleSeller, ScheduleBox, ScheduleNote, ScheduleX, ScheduleY,
                SchedulePlacement, ScheduleMinimumPrice, NextCollectionTick, NextScheduleCheck, ScheduleMaterial, ScheduleMaterialName, ScheduleWalk) = prior);
            tx.BeforeCommit(() => ScheduleId == id && ScheduleMatches(actor, box, zone) && BuyerCurrent(zone)
                && WorldResourceActions.Nearby(actor, Buyer, zone) && NextDawn(WorldClock.CurrentTick) == day
                && ScheduleChoices(actor, box, material, zone).Any(current => ScheduleKey(current, minimum, day) == command));
            tx.AfterCommit(() => MessageLog.Add($"Daily pickup arranged. First attempt on {DawnLabel(day)}."));
            return true;
        }

        private bool TryScheduledPickup(Zone zone)
        {
            int now = WorldClock.CurrentTick;
            var actor = ScheduleSeller;
            var box = ScheduleBox;
            if (UsesPublicHandoff || NextCollectionTick <= 0 || now < NextCollectionTick || now < NextScheduleCheck
                || !ScheduleMatches(actor, box, zone)) return false;
            NextScheduleCheck = (int)Math.Min(int.MaxValue, (long)now + RetryTicks);
            if (FactionManager.IsHostile(Buyer, actor))
            {
                ScheduleNote = "The buyer is unwilling to trade.";
                return false;
            }
            if (WorkshopQuenchStock.IsCommission(this)) MerchantStockService.WorkDueLot(Buyer, zone, now, atCounter: false);
            if (!TryQuote(actor, zone, box, ScheduleMaterial, out var quote, out var wait, dailyReturn: true, dispatch: true, recorded: ScheduleWalk))
            {
                ScheduleNote = wait ?? "Waiting for eligible stock, an available porter or buyer funds.";
                return false;
            }
            if ((long)quote.Units * ScheduleMinimumPrice > quote.Price)
            {
                ScheduleNote = "The current offer is below your agreed price.";
                return false;
            }
            return Execute(tx =>
            {
                if (!Reserve(actor, box, quote, zone, tx, scheduled: true)) return false;
                var prior = (NextCollectionTick, NextScheduleCheck, ScheduleNote);
                // Missed days collapse into one opportunity. A successful
                // dispatch sets the next date from the current world day.
                int next = NextDawn(now);
                tx.Do(() => { NextCollectionTick = NextScheduleCheck = next; ScheduleNote = null; },
                    () => (NextCollectionTick, NextScheduleCheck, ScheduleNote) = prior);
                return true;
            });
        }
    }
}
