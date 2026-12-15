using System;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    internal static class CordSnareRecovery
    {
        const string Name = "UnstakeCordSnare";
        const string Prefix = Name + "|";
        const string PackFull = "Make room in your pack for one coil. The snare is still armed.";
        internal static bool IsCommand(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true;

        static bool Accessible(Entity actor, CordSnarePart trap, Zone zone)
        {
            var owner = trap.ParentEntity;
            return zone != null && CordSnarePart.IsArmed(owner) && owner.GetPart<CordSnarePart>() == trap
                && WorldResourceActions.Nearby(actor, owner, zone)
                && WorldResourceActions.DisclosedGroundOccupant(owner, zone, zone.GetEntityCell(owner))
                && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
                && actor.GetPart<InventoryPart>()?.ParentEntity == actor;
        }

        static bool DetachedCoil(Entity coil) => coil == null || (coil.BlueprintName == "KnotflaxCord"
            && !string.IsNullOrEmpty(coil.ID) && coil.SpatialZone == null
            && coil.GetPart<PhysicsPart>() is { Takeable: true, InInventory: null, Equipped: null } physics
            && physics.ParentEntity == coil && (coil.GetPart<StackerPart>()?.StackCount ?? 1) == 1);

        static bool Fits(InventoryPart pack, Entity coil) => coil == null || pack.MaxWeight < 0
            || (long)pack.GetCarriedWeight() + InventoryPart.GetItemWeight(coil) <= pack.MaxWeight;

        static string Quote(Entity actor, CordSnarePart trap, Zone zone)
        {
            var origin = zone.GetEntityCell(actor);
            var target = zone.GetEntityCell(trap.ParentEntity);
            return $"{Prefix}{trap.SelectionToken}|{zone.ZoneID}|{origin.X},{origin.Y}|{target.X},{target.Y}|{trap.PaidCord?.ID}";
        }

        internal static void AddAction(Entity actor, CordSnarePart trap, Zone zone, InventoryActionList rows)
        {
            if (rows == null || !Accessible(actor, trap, zone) || !DetachedCoil(trap.PaidCord)) return;
            string label = trap.PaidCord == null ? "clear snare (no cord returned)" : "unstake snare (recover 1 cord)";
            if (!Fits(actor.GetPart<InventoryPart>(), trap.PaidCord))
                rows.AddDisabled(Name, label, "pack_full", PackFull, 'u', 20);
            else
                rows.AddActionWithHint(Name, label, Quote(actor, trap, zone),
                    trap.PaidCord == null ? "Remove the loop so nobody can step in it." : "Take down the loop before it springs.",
                    'u', 20, false, ActionTime.OneAction);
        }

        internal static bool TryUnstake(Entity actor, CordSnarePart trap, Zone zone, string command, InventoryTransaction tx)
        {
            if (tx == null || !Accessible(actor, trap, zone) || Quote(actor, trap, zone) != command) return false;
            var owner = trap.ParentEntity;
            var coil = trap.PaidCord;
            var pack = actor.GetPart<InventoryPart>();
            var cell = zone.GetEntityCell(owner);
            if (!DetachedCoil(coil)) return false;
            if (!Fits(pack, coil)) { MessageLog.Add(PackFull); return false; }
            if (!tx.TryClaimAction(actor) || !tx.TryClaim(actor, actor, command) || !tx.TryClaim(owner, actor, command)
                || coil != null && !tx.TryClaim(coil, actor, command)) return false;

            // Leave the trap live until the outer action has passed its callbacks.
            // A creature can still spring it there, in which case no coil is returned.
            bool Current() => Accessible(actor, trap, zone) && Quote(actor, trap, zone) == command
                && trap.PaidCord == coil && DetachedCoil(coil) && actor.GetPart<InventoryPart>() == pack && Fits(pack, coil);
            tx.BeforeCommit(Current);
            InventoryTransferSnapshot transfer = null;
            bool removed = false;
            tx.ApplyAtCommit(() =>
            {
                if (!Current()) throw new InvalidOperationException("The snare or your pack changed.");
                if (coil != null)
                {
                    transfer = InventoryTransferSnapshot.Capture(pack, coil);
                    if (!transfer.Apply(() => Receive(pack, actor, coil)) || !transfer.ClaimChanges(tx, actor, command))
                        throw new InvalidOperationException("The cord cannot enter your pack.");
                }
                removed = zone.RemoveEntity(owner);
                if (!removed) throw new InvalidOperationException("The snare moved.");
                trap.PaidCord = null;
                trap.Spent = true;
            }, () =>
            {
                transfer?.Restore();
                if (!removed) return;
                trap.PaidCord = coil;
                trap.Spent = false;
                zone.AddEntity(owner, cell.X, cell.Y);
            });
            tx.AfterCommit(() =>
            {
                ZoneRenderHooks.MarkCellDirty(cell, "CordSnareRemoved");
                MessageLog.Add(coil == null ? "You clear the snare. The loop is gone." : "You unstake the snare and put one coil back in your pack.");
                Diag.Record("event", "CordSnareRemoved", actor, owner, new { cord = coil?.ID, x = cell.X, y = cell.Y });
            });
            return true;
        }

        static bool Receive(InventoryPart pack, Entity actor, Entity coil)
        {
            // A legacy or customized coil may carry different instructions, weight,
            // or other properties even when the ordinary pack would merge its name.
            foreach (var item in pack.Objects)
                if (item?.GetPart<StackerPart>() is { } stack && stack.StackCount < stack.MaxStack
                    && stack.CanStackWith(coil) && !MerchantStockService.ProtectsMerge(actor, item, coil)
                    && !SameSimpleCoil(item, coil))
                    return pack.AddRetrievedObject(coil);
            return pack.AddCraftedUnitWithinCapacity(coil, out _);
        }

        internal static bool SameSimpleCoil(Entity a, Entity b)
        {
            if (a.Statistics.Count != 0 || b.Statistics.Count != 0 || a.Parts.Count != b.Parts.Count
                || !a.Tags.OrderBy(p => p.Key).SequenceEqual(b.Tags.OrderBy(p => p.Key))
                || !a.Properties.OrderBy(p => p.Key).SequenceEqual(b.Properties.OrderBy(p => p.Key))
                || !a.IntProperties.OrderBy(p => p.Key).SequenceEqual(b.IntProperties.OrderBy(p => p.Key))) return false;
            for (int i = 0; i < a.Parts.Count; i++)
            {
                var left = a.Parts[i];
                var right = b.Parts[i];
                var type = left.GetType();
                if (type != right.GetType()) return false;
                if (left is not (PhysicsPart or RenderPart or StackerPart or CommercePart or ExaminablePart
                    or PreparationRecipePart or StorageLabelPart)) return false;
                foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public))
                {
                    if (field.DeclaringType == typeof(Part) || left is PhysicsPart && field.Name == nameof(PhysicsPart.InInventory)
                        || left is StackerPart && field.Name == nameof(StackerPart.StackCount)) continue;
                    if (!Equals(field.GetValue(left), field.GetValue(right))) return false;
                }
            }
            return true;
        }
    }
}
