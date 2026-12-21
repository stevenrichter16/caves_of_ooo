using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using UnityEngine;

namespace CavesOfOoo.Core
{
    public sealed class TravelMealGrantPart : Part
    {
        public Entity Host;
        public string WorkerID, DutyID;
    }

    // This role is deliberately independent from labor or local care roles.
    // Only this worker, work occurrence, serving and placement may be charged.
    public sealed class TravelCarePart : Part, IJourneyReaction
    {
        public int MaxFee = 1, Paid, Meals;
        public string LastHost, LastDuty;

        bool IJourneyReaction.TryReact(Entity worker, OverworldZoneManager map, TurnManager turns)
        {
            if (worker.GetPart<BrainPart>()?.Target != null
                || worker.GetStat("Hitpoints") is not { } hp || hp.Value >= hp.Max || hp.Value <= 0) return false;
            var zone = worker.SpatialZone;
            var at = zone?.GetEntityCell(worker);
            if (at == null) return false;
            // A familiar host gets the first request only at the remembered
            // stop. Every attempt still needs today's named grant and funds.
            if (worker.GetPart<TravelMemoryPart>()?.Latest(TravelAct.Meal) is { } last
                && last.At.ZoneID == zone.ZoneID && Math.Abs(last.At.X - at.X) <= 1 && Math.Abs(last.At.Y - at.Y) <= 1
                && zone.GetCell(last.At.X, last.At.Y) is { } known)
                foreach (var box in known.Objects)
                    if (box.GetPart<TravelMealGrantPart>()?.Host?.ID == last.PersonID
                        && BusinessAction.Try(t => PorterMealCache.StageRoadMeal(worker, box, zone, t))) return true;
            for (int y = at.Y - 1; y <= at.Y + 1; y++)
            for (int x = at.X - 1; x <= at.X + 1; x++)
            {
                var cell = zone.GetCell(x, y);
                if (cell == null) continue;
                foreach (var box in cell.Objects)
                    if (box.HasPart<TravelMealGrantPart>() && BusinessAction.Try(t =>
                        PorterMealCache.StageRoadMeal(worker, box, zone, t))) return true;
            }
            return false;
        }
    }

    internal static partial class PorterMealCache
    {
        const string RoadMeal = "RoadMeal|";
        static bool MayOffer(Entity host, Entity worker, Zone zone) =>
            worker != null && worker != host && worker.HasPart<TravelCarePart>()
            && worker.GetPart<JourneyPart>() is { Enrolled: true }
            && WorldResourceActions.DisclosedGroundOccupant(worker, zone, zone.GetEntityCell(worker))
            && LocalGatheringClaims.Alive(worker) && !FactionManager.IsHostile(host, worker)
            && !FactionManager.IsHostile(worker, host);

        static string RoadKey(Entity box, Entity worker, Entity meal, int price) =>
            RoadMeal + Revision(box) + "|" + Uri.EscapeDataString(worker.ID) + "|" + Uri.EscapeDataString(meal.ID)
            + "|" + Uri.EscapeDataString(worker.GetPart<JourneyPart>().WorkID) + "|" + price;

        static string RoadMealHint(Entity owner, Entity worker, int fee)
        {
            if (fee == 0) return "One free serving this trip. An injured porter can stop beside the box to eat.";
            // A nearby refusal is a warning, not a veto. Funds can change before the stop.
            if (CommercialExchange.Beside(owner, worker))
            {
                if (worker.GetPart<TravelCarePart>().MaxFee < fee)
                    return "This porter won't pay that price. You can offer a free serving instead.";
                if (WorkEscrowPart.Spendable(worker) < fee)
                    return "This porter can't pay now. You can still post the price or offer a free serving.";
            }
            return "An injured porter can stop beside the box this trip. They pay 1 dram only if they eat.";
        }

        static void AddRoadOffers(Entity owner, Entity box, Zone zone, InventoryActionList rows, Entity[] stock)
        {
            foreach (var worker in zone.GetReadOnlyEntities())
            {
                if (!MayOffer(owner, worker, zone)) continue;
                foreach (var item in stock)
                {
                    if (!AvailableFood(item, box)) continue;
                    for (int fee = 0; fee <= 1; fee++)
                    {
                        string price = fee == 1 ? "1 dram" : "free";
                        var row = rows.AddActionWithHint("Offer road meal",
                            $"offer {InventoryPart.GetUnitDisplayName(item)} to {worker.GetDisplayName()} ({price})",
                            RoadKey(box, worker, item, fee), RoadMealHint(owner, worker, fee),
                            priority: 17, time: ActionTime.Free);
                        row.WorldMenuInput = item;
                        row.WorldMenuItemAside = worker.GetDisplayName();
                    }
                }
            }
        }

        static bool OfferRoadMeal(Entity owner, Entity box, Zone zone, string command, InventoryTransaction tx)
        {
            var parts = command.Split('|');
            if (parts.Length != 9 || parts[8] != "1" && parts[8] != "0") return false;
            var worker = WorldResourceActions.ExactGround(zone, parts[5]);
            var item = box.GetPart<ContainerPart>()?.Contents.FirstOrDefault(i => i?.ID == WorldResourceActions.Decode(parts[6]));
            int fee = parts[8] == "1" ? 1 : 0;
            bool Current() => CanManage(owner, box, zone) && Read(box) == null && MayOffer(owner, worker, zone)
                && AvailableFood(item, box) && command == RoadKey(box, worker, item, fee);
            if (box.HasPart<TravelMealGrantPart>() || !Current() || !tx.TryClaim(item, owner, command)) return false;
            var permit = ForBox(owner, box, item, zone);
            permit.Worker = worker.ID; permit.WorkerName = worker.GetDisplayName();
            permit.Duty = worker.GetPart<JourneyPart>().WorkID; permit.Fee = fee;
            var grant = new TravelMealGrantPart { Host = owner, WorkerID = worker.ID, DutyID = permit.Duty };
            tx.BeforeCommit(Current);
            tx.ApplyAtCommit(() => box.AddPart(grant), () => box.RemovePart(grant));
            SetOnCommit(box, JsonUtility.ToJson(permit), tx);
            return true;
        }

        internal static bool StageRoadMeal(Entity worker, Entity box, Zone zone, InventoryTransaction tx)
        {
            var grant = box?.GetPart<TravelMealGrantPart>();
            var host = grant?.Host;
            if (tx == null || host == null || worker == null || worker == host || worker.SpatialZone != zone
                || worker.GetPart<TravelCarePart>() is not { } terms || Injured(worker) is not { } hp
                || Read(box) is not { } permit || permit.Worker != worker.ID || permit.Worker != grant.WorkerID
                || grant.DutyID != permit.Duty || permit.Owner != host.ID || permit.Fee < 0 || permit.Fee > 1
                || permit.Dressing || !AtStop(permit, box, zone)) return false;
            var food = box.GetPart<ContainerPart>()?.Contents.FirstOrDefault(i => i?.ID == permit.Item);
            int fee = permit.Fee;
            bool Allowed() => worker.GetPart<JourneyPart>() is { Enrolled: true } trip && trip.WorkID == permit.Duty
                && WorkerCalendarPart.MayWork(worker, trip.WorkID, trip.OwnerID, true)
                && worker.GetPart<TravelCarePart>() == terms && terms.MaxFee >= fee
                && box.GetPart<TravelMealGrantPart>() == grant && grant.Host == host && host.ID == permit.Owner
                && !CombatSystem.IsDeathHandled(host) && !CombatSystem.IsDeathHandled(worker)
                && !FactionManager.IsHostile(host, worker) && !FactionManager.IsHostile(worker, host)
                && WorkEscrowPart.Spendable(worker) >= fee;
            if (!Allowed() || !AvailableFood(food, box)
                || !StageSupply(worker, host, zone, box, food, permit, hp, Allowed, tx)) return false;
            if (fee > 0) tx.DeferCurrencyTransfer(worker, host, fee);
            var old = (terms.Meals, terms.Paid, terms.LastDuty, terms.LastHost);
            tx.ApplyAtCommit(() => { terms.Meals++; terms.Paid += fee; terms.LastDuty = permit.Duty; terms.LastHost = host.ID; },
                () => (terms.Meals, terms.Paid, terms.LastDuty, terms.LastHost) = old);
            tx.AfterCommit(() => RoadWearPart.Meal(worker, permit.Duty));
            return true;
        }
    }
}
