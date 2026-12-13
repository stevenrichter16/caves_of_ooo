using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using UnityEngine;

namespace CavesOfOoo.Core
{
    /// <summary>Permission for one named worker to eat one selected serving from an owned
    /// box during the owner's job. The food remains in ordinary, accessible storage.</summary>
    internal static class PorterMealCache
    {
        const string Offer = "PorterMealOffer|", Cancel = "PorterMealCancel|";
        const string PermitKey = "PorterMealPermit", RevisionKey = "PorterMealRevision";
        const string LastOwner = "PorterMealSlipOwner", LastSlip = "PorterMealSlip";
        internal static bool IsCommand(string command) => command != null
            && (command.StartsWith(Offer, StringComparison.Ordinal) || command.StartsWith(Cancel, StringComparison.Ordinal));

        [Serializable] sealed class Permit
        {
            public string Owner, Worker, WorkerName, Item, ItemName, Zone;
            public int X, Y, Placement, MarkerRevision;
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
            if (permit == null || permit.Zone != zone?.ZoneID || !FieldSitePart.StandingBox(box, zone)) return false;
            var cell = zone.GetEntityCell(box);
            return cell.X == permit.X && cell.Y == permit.Y && box.GetPart<PackableFixturePart>().PlacementSerial == permit.Placement
                && box.GetPart<InstallationMarkerPart>().Revision == permit.MarkerRevision;
        }

        static bool AvailableFood(Entity item, Entity box) => item != null && !string.IsNullOrEmpty(item.ID)
            && !LocalPorterReservationPart.Blocks(item) && item.SpatialZone == null
            && item.GetPart<PhysicsPart>() is { Equipped: null } body && body.InInventory == box
            && box.GetPart<ContainerPart>() is { IsLocked: false, AllowsCleanAccess: true } contents
            && contents.Contents.Count(i => i?.ID == item.ID) == 1 && contents.Contents.Contains(item)
            && (item.GetPart<StackerPart>()?.StackCount ?? 1) > 0 && CompanionCareActions.WorkerMealHealing(item) != null;

        static bool CanName(Entity owner, Entity worker, Zone zone)
        {
            var role = worker?.Parts.OfType<IAcceptsWorkCrewCare>().FirstOrDefault();
            if (role == null || worker == owner || !WorldResourceActions.Ground(worker, zone) || !LocalGatheringClaims.Alive(worker)
                || FactionManager.IsHostile(worker, owner) || FactionManager.IsHostile(owner, worker)) return false;
            return role.AcceptsCareFrom(owner, zone)
                || WorldResourceActions.DisclosedGroundOccupant(worker, zone, zone.GetEntityCell(worker));
        }

        static string Revision(Entity box) => Uri.EscapeDataString(box.ID) + "|" + box.GetIntProperty(RevisionKey) + "|" + box.GetPart<PackableFixturePart>().PlacementSerial + "|" + box.GetPart<InstallationMarkerPart>().Revision;

        internal static void AddActions(Entity owner, Entity box, Zone zone, InventoryActionList rows)
        {
            if (rows == null || !CanManage(owner, box, zone)) return;
            var current = Read(box);
            if (current != null)
            {
                if (current.Owner == owner.ID)
                    rows.AddActionWithHint("Cancel porter meal", "cancel the porter meal", Cancel + Revision(box),
                        "The food stays in the box.", priority: 17, time: ActionTime.Free);
                return;
            }
            var meals = box.GetPart<ContainerPart>().Contents.Where(item => AvailableFood(item, box)).ToList();
            if (meals.Count == 0) return;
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

        static bool CanManage(Entity owner, Entity box, Zone zone) => owner?.HasTag("Player") == true
            && owner.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
            && FieldSitePart.StandingBox(box, zone) && WorldResourceActions.Nearby(owner, box, zone)
            && box.GetPart<ContainerPart>() is { IsLocked: false, AllowsCleanAccess: true }
            && WorldResourceActions.DisclosedGroundOccupant(box, zone, zone.GetEntityCell(box));

        internal static string Describe(Entity viewer, Entity box, Zone zone)
        {
            var p = Read(box);
            if (p == null || p.Owner != viewer?.ID)
                return viewer?.ID != null && box.GetProperty(LastOwner) == viewer.ID ? box.GetProperty(LastSlip) : null;
            var food = box.GetPart<ContainerPart>()?.Contents.FirstOrDefault(i => i?.ID == p.Item);
            return AtStop(p, box, zone) && AvailableFood(food, box)
                ? $"One {p.ItemName} is set aside for {p.WorkerName} if hurt on your delivery."
                : $"The meal for {p.WorkerName} is unavailable. You can cancel the offer.";
        }

        internal static bool TryAct(Entity owner, Entity box, Zone zone, string command, InventoryTransaction tx)
        {
            if (tx == null || !CanManage(owner, box, zone) || !tx.TryClaim(box, owner, command)) return false;
            var old = Read(box);
            string stamp = Revision(box);
            if (command == Cancel + stamp && old?.Owner == owner.ID)
            {
                tx.BeforeCommit(() => CanManage(owner, box, zone) && stamp == Revision(box) && Read(box)?.Owner == owner.ID);
                SetOnCommit(box, null, tx);
                tx.AfterCommit(() => MessageLog.Add("You cancel the porter meal."));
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
            var at = zone.GetEntityCell(box);
            var permit = new Permit { Owner = owner.ID, Worker = worker.ID,
                WorkerName = worker.GetProperty("LocalPersonalName", worker.GetDisplayName()), Item = meal.ID,
                ItemName = InventoryPart.GetUnitDisplayName(meal), Zone = zone.ZoneID, X = at.X, Y = at.Y,
                Placement = box.GetPart<PackableFixturePart>().PlacementSerial, MarkerRevision = box.GetPart<InstallationMarkerPart>().Revision };
            tx.BeforeCommit(Current);
            SetOnCommit(box, JsonUtility.ToJson(permit), tx);
            tx.AfterCommit(() => MessageLog.Add($"You set aside one {permit.ItemName} for {permit.WorkerName}."));
            return true;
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
        }

        internal static bool TryEat(Entity worker, Entity employer, Zone zone)
        {
            var hp = worker?.GetStat("Hitpoints");
            if (hp == null || hp.Value <= 0 || hp.Value >= hp.Max || hp.BaseValue >= hp.Max || employer == null
                || !worker.Parts.OfType<IAcceptsWorkCrewCare>().Any(role => role.AcceptsCareFrom(employer, zone))
                || FactionManager.IsHostile(worker, employer) || FactionManager.IsHostile(employer, worker)) return false;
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
                        if (permission?.Owner != employer.ID || permission.Worker != worker.ID || !AtStop(permission, box, zone)) continue;
                        var food = box.GetPart<ContainerPart>()?.Contents.FirstOrDefault(i => i?.ID == permission.Item);
                        if (AvailableFood(food, box) && Eat(worker, employer, zone, box, food, permission, hp)) return true;
                    }
                }
            return false;
        }

        static bool Eat(Entity worker, Entity employer, Zone zone, Entity box, Entity food, Permit permit, Stat hp)
        {
            string healing = CompanionCareActions.WorkerMealHealing(food);
            int increase = Math.Min(hp.Max - Math.Max(hp.Value, hp.BaseValue), DiceRoller.Roll(healing, new System.Random()));
            if (increase <= 0) return false;
            string prior = box.GetProperty(PermitKey);
            int before = hp.BaseValue;
            int beforeVisible = hp.Value;
            var tx = new InventoryTransaction();
            try
            {
                bool InPlace() => AtStop(permit, box, zone) && WorldResourceActions.Nearby(worker, box, zone)
                    && box.GetProperty(PermitKey) == prior && worker.GetStat("Hitpoints") == hp && hp.BaseValue == before && hp.Value == beforeVisible
                    && box.GetPart<ContainerPart>() is { IsLocked: false, AllowsCleanAccess: true }
                    && worker.Parts.OfType<IAcceptsWorkCrewCare>().Any(role => role.AcceptsCareFrom(employer, zone))
                    && !LocalPorterReservationPart.Blocks(food) && CompanionCareActions.WorkerMealHealing(food) == healing;
                if (!InPlace() || !tx.TryClaim(worker, worker, PermitKey) || !tx.TryClaim(box, worker, PermitKey)
                    || !tx.TryClaim(food, worker, PermitKey) || !MaterialProcessService.ReserveInput(food, tx)
                    || !MaterialProcessPayment.Spend(worker, food, box, zone, tx, () => CompanionCareActions.WorkerMealHealing(food) == healing)) return false;
                tx.BeforeCommit(InPlace);
                tx.ApplyAtCommit(() => hp.BaseValue = before + increase, () => hp.BaseValue = before);
                SetOnCommit(box, null, tx);
                tx.AfterCommit(() =>
                {
                    int day = WorldClock.CurrentTick / WorldClock.DayLengthTicks + 1;
                    box.Properties[LastOwner] = employer.ID;
                    box.Properties[LastSlip] = $"Day {day}: {permit.WorkerName} took one {permit.ItemName} here.";
                    if (zone.GetEntityCell(worker)?.IsVisible == true)
                        MessageLog.Add($"{permit.WorkerName} eats the {permit.ItemName} you set aside and recovers {increase} HP.");
                });
                tx.Commit();
                return true;
            }
            finally { if (!tx.IsCommitted) tx.Rollback(); }
        }
    }
}
