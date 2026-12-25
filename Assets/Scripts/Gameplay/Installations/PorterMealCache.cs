using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using UnityEngine;

namespace CavesOfOoo.Core
{
    /// <summary>Permission for one named worker to use one selected supply from an owned
    /// box during the owner's job. The food remains in ordinary, accessible storage.</summary>
    internal static partial class PorterMealCache
    {
        const string Offer = "PorterMealOffer|", Cancel = "PorterMealCancel|";
        const string PermitKey = "PorterMealPermit", RevisionKey = "PorterMealRevision";
        const string LastOwner = "PorterMealSlipOwner", LastSlip = "PorterMealSlip";
        internal static bool IsCommand(string command) => command != null
            && (command.StartsWith(Offer, StringComparison.Ordinal) || command.StartsWith(OfferPickup, StringComparison.Ordinal) || command.StartsWith(RoadMeal, StringComparison.Ordinal)
                || command.StartsWith(Cancel, StringComparison.Ordinal));

        [Serializable] sealed class Permit
        {
            public string Owner, Worker, WorkerName, Item, ItemName, Zone;
            public string Pickup, Purchase, Source, Healing, Duty;
            public int Fee;
            public int X, Y, Placement, MarkerRevision;
            public bool Dressing;
        }

        static Permit Read(Entity box)
        {
            string stored = box.GetProperty(PermitKey);
            if (string.IsNullOrEmpty(stored)) return null;
            try { return JsonUtility.FromJson<Permit>(stored); }
            catch (ArgumentException) { return null; }
        }

        static bool AtStop(Permit permit, Entity box, Zone zone)
        {
            if (permit == null || permit.Zone != zone?.ZoneID) return false;
            if (string.IsNullOrEmpty(permit.Duty) ? !FieldSitePart.StandingBox(box, zone)
                : !FieldSitePart.PlacedBox(box, zone) || WorldLocationContext.For(zone) is not { } world
                    || !world.CachedZones.TryGetValue(permit.Zone, out var local) || local != zone) return false;
            var cell = zone.GetEntityCell(box);
            return cell.X == permit.X && cell.Y == permit.Y && box.GetPart<PackableFixturePart>().PlacementSerial == permit.Placement
                && box.GetPart<InstallationMarkerPart>().Revision == permit.MarkerRevision;
        }

        // Same ownership and reservation limits as a meal from camp storage.
        static bool GuestStock(Entity item, InventoryTransaction tx = null) =>
            LooseStock.IsFree(item, tx) && !item.HasPart<RentalPart>() && !item.HasTag("Rentable")
            && !item.HasPart<CraftingMarkPart>() && item.GetPart<ReserveYieldPart>() is not { Released: false };

        static bool StoredSupply(Entity item, Entity box) => item != null && !string.IsNullOrEmpty(item.ID)
            && GuestStock(item) && item.SpatialZone == null
            && item.GetPart<PhysicsPart>() is { Equipped: null } body && body.InInventory == box
            && box.GetPart<ContainerPart>() is { IsLocked: false, AllowsCleanAccess: true } contents
            && contents.Contents.Count(i => i?.ID == item.ID) == 1 && contents.Contents.Contains(item)
            && (item.GetPart<StackerPart>()?.StackCount ?? 1) > 0;

        static bool AvailableFood(Entity item, Entity box) => StoredSupply(item, box)
            && CompanionCareActions.WorkerMealHealing(item) != null;

        static bool CanName(Entity owner, Entity worker, Zone zone)
        {
            if (worker == null || !worker.Parts.Any(p => p is IAcceptsWorkCrewCare) || worker.HasPart<JourneyPart>()
                || worker == owner || !WorldResourceActions.Ground(worker, zone) || !LocalGatheringClaims.Alive(worker)
                || FactionManager.IsHostile(worker, owner) || FactionManager.IsHostile(owner, worker)) return false;
            return worker.Parts.OfType<IAcceptsWorkCrewCare>().Any(role => role.AcceptsCareFrom(owner, zone))
                || WorldResourceActions.DisclosedGroundOccupant(worker, zone, zone.GetEntityCell(worker));
        }

        static string Revision(Entity box) => Uri.EscapeDataString(box.ID) + "|" + box.GetIntProperty(RevisionKey) + "|" + box.GetPart<PackableFixturePart>().PlacementSerial + "|" + box.GetPart<InstallationMarkerPart>().Revision;

        internal static void AddActions(Entity owner, Entity box, Zone zone, InventoryActionList rows)
        {
            if (rows == null || !CanManage(owner, box, zone, withdraw: true)) return;
            var current = Read(box);
            if (current != null)
            {
                if (current.Owner == owner.ID)
                    rows.AddActionWithHint("Cancel porter meal",
                        current.Dressing ? "withdraw the dressing" :
                        string.IsNullOrEmpty(current.Pickup) ? "cancel the porter meal" : "withdraw the pickup meal", Cancel + Revision(box),
                        current.Dressing ? "The dressing stays in the box." : "The food stays in the box.", priority: 17, time: ActionTime.Free);
                return;
            }
            if (LocalPorterReservationPart.Blocks(box)) return;
            var stock = box.GetPart<ContainerPart>().Contents.Where(item => StoredSupply(item, box)).ToArray();
            if (stock.Length == 0) return;
            AddPickupOffers(owner, box, zone, rows, stock);
            AddRoadOffers(owner, box, zone, rows, stock);
            var meals = stock.Where(item => CompanionCareActions.WorkerMealHealing(item) != null).ToArray();
            if (meals.Length == 0) return;
            foreach (var worker in zone.GetReadOnlyEntities().Where(w => CanName(owner, w, zone)))
                foreach (var meal in meals)
                {
                    string name = worker.GetProperty("LocalPersonalName", worker.GetDisplayName());
                    string itemName = InventoryPart.GetUnitDisplayName(meal);
                    string healing = CompanionCareActions.WorkerMealDescription(meal);
                    var row = rows.AddActionWithHint("Set aside porter meal", $"set aside {itemName} for {name}",
                        Offer + Revision(box) + "|" + Uri.EscapeDataString(worker.ID) + "|" + Uri.EscapeDataString(meal.ID),
                        $"If hurt while working for you, {name} can eat one serving here to {healing}.", priority: 17, time: ActionTime.Free);
                    row.WorldMenuInput = meal;
                    row.WorldMenuItemAside = name;
                }
        }

        // Withdrawing hospitality changes no contents or shipping claim.
        static bool CanManage(Entity owner, Entity box, Zone zone, bool withdraw = false) => owner?.HasTag("Player") == true
            && owner.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
            && FieldSitePart.StandingBox(box, zone) && WorldResourceActions.Nearby(owner, box, zone)
            && box.GetPart<ContainerPart>() is { IsLocked: false } store
            && (store.AllowsCleanAccess || withdraw && LocalPorterReservationPart.Blocks(box))
            && WorldResourceActions.DisclosedGroundOccupant(box, zone, zone.GetEntityCell(box));

        internal static string Describe(Entity viewer, Entity box, Zone zone)
        {
            var p = Read(box);
            if (p == null || p.Owner != viewer?.ID)
                return viewer?.ID != null && box.GetProperty(LastOwner) == viewer.ID ? box.GetProperty(LastSlip) : null;
            if (!string.IsNullOrEmpty(p.Purchase) && box.GetPart<LocalPorterReservationPart>()?.OrderID == p.Purchase)
                return p.Dressing ? $"One {p.ItemName} for {p.WorkerName} for bleeding or ordinary poison."
                    : $"Offered one {p.ItemName} to {p.WorkerName} if hurt at pickup.";
            var food = box.GetPart<ContainerPart>()?.Contents.FirstOrDefault(i => i?.ID == p.Item);
            if (!string.IsNullOrEmpty(p.Duty))
                return $"Set aside for {p.WorkerName} on this trip. " + (p.Fee == 0 ? "Free." : $"Price {p.Fee} dram.");
            if (!string.IsNullOrEmpty(p.Pickup))
            {
                if (!AtStop(p, box, zone) || !MatchesOffer(p, food, box)
                    || string.IsNullOrEmpty(p.Purchase) && (FieldPickupPlanPart.FindForBox(viewer, box, zone, out _) is not { } plan
                        || Draft(plan) != p.Pickup))
                    return p.Dressing ? "Dressing unavailable. Withdraw it to offer another."
                        : "Pickup meal unavailable. Withdraw it to offer another.";
                string who = string.IsNullOrEmpty(p.Purchase) ? "the next clay buyer" : p.WorkerName;
                return p.Dressing ? $"One {p.ItemName} for {who} for bleeding or ordinary poison."
                    : $"One {p.ItemName} for {who} if hurt. Unused food stays here.";
            }
            return AtStop(p, box, zone) && AvailableFood(food, box)
                ? $"One {p.ItemName} is set aside for {p.WorkerName} if hurt on your delivery."
                : $"The meal for {p.WorkerName} is unavailable. You can cancel the offer.";
        }

        internal static bool TryAct(Entity owner, Entity box, Zone zone, string command, InventoryTransaction tx)
        {
            if (tx == null || !CanManage(owner, box, zone, withdraw: command.StartsWith(Cancel, StringComparison.Ordinal))
                || !tx.TryClaim(box, owner, command)) return false;
            if (command.StartsWith(OfferPickup, StringComparison.Ordinal)) return OfferAtStop(owner, box, zone, command, tx);
            if (command.StartsWith(RoadMeal, StringComparison.Ordinal)) return OfferRoadMeal(owner, box, zone, command, tx);
            var old = Read(box);
            string stamp = Revision(box);
            if (command == Cancel + stamp && old?.Owner == owner.ID)
            {
                tx.BeforeCommit(() => CanManage(owner, box, zone, withdraw: true) && stamp == Revision(box) && Read(box)?.Owner == owner.ID);
                SetOnCommit(box, null, tx);
                tx.AfterCommit(() => MessageLog.Add(old.Dressing ? "You withdraw the dressing. It stays here." : string.IsNullOrEmpty(old.Pickup)
                    ? "You cancel the porter meal." : "You withdraw the meal. The food stays in the box."));
                return true;
            }
            string prefix = Offer + stamp + "|";
            if (old != null || !command.StartsWith(prefix, StringComparison.Ordinal)) return false;
            string[] ids = command.Substring(prefix.Length).Split('|');
            if (ids.Length != 2) return false;
            var worker = WorldResourceActions.ExactGround(zone, ids[0]);
            var meal = box.GetPart<ContainerPart>().Contents.FirstOrDefault(i => i?.ID == WorldResourceActions.Decode(ids[1]));
            bool Current() => CanManage(owner, box, zone) && CanName(owner, worker, zone) && AvailableFood(meal, box)
                && Revision(box) == stamp && Read(box) == null;
            if (worker == null || !Current() || !tx.TryClaim(meal, owner, command)) return false;
            var permit = ForBox(owner, box, meal, zone);
            permit.Worker = worker.ID;
            permit.WorkerName = worker.GetProperty("LocalPersonalName", worker.GetDisplayName());
            tx.BeforeCommit(Current);
            SetOnCommit(box, JsonUtility.ToJson(permit), tx);
            tx.AfterCommit(() => MessageLog.Add($"You set aside one {permit.ItemName} for {permit.WorkerName}."));
            return true;
        }

        static Permit ForBox(Entity owner, Entity box, Entity meal, Zone zone)
        {
            var at = zone.GetEntityCell(box);
            return new Permit { Owner = owner.ID, Item = meal.ID, ItemName = InventoryPart.GetUnitDisplayName(meal),
                Zone = zone.ZoneID, X = at.X, Y = at.Y, Placement = box.GetPart<PackableFixturePart>().PlacementSerial,
                MarkerRevision = box.GetPart<InstallationMarkerPart>().Revision };
        }

        static void SetOnCommit(Entity box, string permit, InventoryTransaction tx)
        {
            string prior = box.GetProperty(PermitKey);
            int revision = box.GetIntProperty(RevisionKey);
            void Write(string value, int serial)
            {
                if (value == null) box.Properties.Remove(PermitKey);
                else box.Properties[PermitKey] = value;
                box.IntProperties[RevisionKey] = serial;
            }
            tx.ApplyAtCommit(() => Write(permit, unchecked(revision + 1)), () => Write(prior, revision));
            if (permit == null && box.GetPart<TravelMealGrantPart>() is { } grant)
                tx.ApplyAtCommit(() => box.RemovePart(grant), () => box.AddPart(grant));
        }

        static Stat Injured(Entity worker)
        {
            var hp = worker?.GetStat("Hitpoints");
            return hp != null && hp.Value > 0 && hp.Value < hp.Max && hp.BaseValue < hp.Max ? hp : null;
        }

        internal static bool TryEat(Entity worker, Entity employer, Zone zone)
        {
            bool Allowed() => worker.Parts.OfType<IAcceptsWorkCrewCare>().Any(role => role.AcceptsCareFrom(employer, zone))
                && !FactionManager.IsHostile(worker, employer) && !FactionManager.IsHostile(employer, worker);
            if (Injured(worker) is not { } hp || employer == null || !Allowed()) return false;
            var at = zone.GetEntityCell(worker);
            if (at == null) return false;
            for (int y = at.Y - 1; y <= at.Y + 1; y++)
                for (int x = at.X - 1; x <= at.X + 1; x++)
                {
                    var cell = zone.GetCell(x, y);
                    if (cell == null) continue;
                    foreach (var box in cell.Objects)
                    {
                        if (box?.GetProperty(PermitKey) == null) continue;
                        var permission = Read(box);
                        if (permission?.Owner != employer.ID || permission.Worker != worker.ID || !string.IsNullOrEmpty(permission.Pickup)
                            || !string.IsNullOrEmpty(permission.Duty) || !AtStop(permission, box, zone)) continue;
                        var food = box.GetPart<ContainerPart>()?.Contents.FirstOrDefault(i => i?.ID == permission.Item);
                        if (AvailableFood(food, box) && UseSupply(worker, employer, zone, box, food, permission, hp, Allowed)) return true;
                    }
                }
            return false;
        }

        static bool UseSupply(Entity worker, Entity employer, Zone zone, Entity box, Entity item, Permit permit, Stat hp, Func<bool> allowed)
            => BusinessAction.Try(tx => StageSupply(worker, employer, zone, box, item, permit, hp, allowed, tx));

        static bool StageSupply(Entity worker, Entity employer, Zone zone, Entity box, Entity item, Permit permit,
            Stat hp, Func<bool> allowed, InventoryTransaction tx, bool roadsideParcel = false)
        {
            string Healing() => roadsideParcel ? CompanionCareActions.RoadsideParcelHealing(item)
                : CompanionCareActions.WorkerMealHealing(item);
            string healing = Healing();
            if (hp == null || hp.Value <= 0 || (!permit.Dressing && healing == null)) return false;
            int seed = JourneyEnvironment.Seed(WorldLocationContext.For(zone)?.WorldSeed ?? 0, box.GetIntProperty(RevisionKey),
                (permit.Duty ?? permit.Purchase ?? worker.ID) + "/" + permit.Item);
            int increase = permit.Dressing ? 0 : Math.Min(hp.Max - Math.Max(hp.Value, hp.BaseValue), DiceRoller.Roll(healing, new System.Random(seed)));
            if (!permit.Dressing && increase <= 0) return false;
            string treated = null;
            bool SameSupply() => permit.Dressing ? SoddenPreparationRules.Dressing(item)
                : Healing() == healing;
            string prior = box.GetProperty(PermitKey);
            int before = hp.BaseValue;
            int beforeVisible = hp.Value;
            bool InPlace() => AtStop(permit, box, zone) && WorldResourceActions.Nearby(worker, box, zone)
                && box.GetProperty(PermitKey) == prior && worker.GetStat("Hitpoints") == hp && hp.BaseValue == before && hp.Value == beforeVisible
                && box.GetPart<ContainerPart>() is { IsLocked: false, AllowsCleanAccess: true }
                && allowed()
                && GuestStock(item, tx) && SameSupply()
                && !MaterialProcessStock.ListedInGroundedContainer(zone, item, box)
                && !LooseStock.ListedInGroundedInventory(zone, item);
            if (!InPlace() || !tx.TryClaim(worker, worker, PermitKey) || !tx.TryClaim(box, worker, PermitKey)
                || !tx.TryClaim(item, worker, PermitKey) || !MaterialProcessService.ReserveInput(item, tx)) return false;
            bool Spend() => MaterialProcessPayment.Spend(worker, item, box, zone, tx, SameSupply);
            if (permit.Dressing)
            {
                if (!SoddenDressingPart.Treat(worker, item, tx, InPlace, Spend, out treated)) return false;
            }
            else
            {
                if (!Spend()) return false;
                if (roadsideParcel && !CompanionCareActions.StopOneParcelBleed(worker, item, tx)) return false;
                tx.ApplyAtCommit(() => hp.BaseValue = before + increase, () => hp.BaseValue = before);
            }
            tx.BeforeCommit(InPlace);
            SetOnCommit(box, null, tx);
            tx.AfterCommit(() =>
            {
                int day = WorldClock.DayIndex(WorldClock.CurrentTick) + 1;
                box.Properties[LastOwner] = employer.ID;
                box.Properties[LastSlip] = permit.Dressing
                    ? $"Day {day}: {permit.WorkerName} used one {permit.ItemName} for {treated}."
                    : $"Day {day}: {permit.WorkerName} took one {permit.ItemName} here.";
                if (!permit.Dressing && !string.IsNullOrEmpty(permit.Duty))
                    worker.GetPart<TravelMemoryPart>()?.Remember(TravelAct.Meal,
                        permit.Duty + "#" + box.ID + "#" + Revision(box), permit.Owner,
                        new TravelPoint(permit.Zone, permit.X, permit.Y), permit.Fee);
                if (zone.GetEntityCell(worker)?.ShowsOccupant(worker) == true)
                    MessageLog.Add(permit.Dressing ? $"{permit.WorkerName} uses your {permit.ItemName} to treat {treated}."
                        : $"{permit.WorkerName} eats the {permit.ItemName} you set aside and recovers {increase} HP.");
            });
            return true;
        }
    }
}
