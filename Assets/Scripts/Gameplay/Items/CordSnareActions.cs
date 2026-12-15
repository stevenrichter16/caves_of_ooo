using System;
using System.Globalization;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>Paid, adjacent placement of a finite physical cord snare. The
    /// command binds its origin, destination and selected stack quantity; an
    /// uncommitted placement stays inert and has no recoverable cord payload.</summary>
    public static class CordSnareActions
    {
        const string Prefix = "LayCordSnare|";
        public const string Blueprint = "KnotflaxSnare";
        static readonly (int x, int y, string label)[] Directions =
        {
            (0,-1,"north"),(1,-1,"northeast"),(1,0,"east"),(1,1,"southeast"),
            (0,1,"south"),(-1,1,"southwest"),(-1,0,"west"),(-1,-1,"northwest")
        };
        public static bool IsCommand(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true;
        public static void AddActions(Entity actor, Entity item, Zone zone, InventoryActionList actions)
        {
            if (actions == null || Validate(actor, item, zone) != null) return;
            var origin = zone.GetEntityCell(actor);
            foreach (var direction in Directions)
            {
                int x = origin.X + direction.x, y = origin.Y + direction.y;
                if (!EmptyDestination(zone, origin, x, y)) continue;
                string command = Prefix + Uri.EscapeDataString(zone.ZoneID ?? "") + "|" + Number(origin.X) + "|" + Number(origin.Y)
                    + "|" + Number(x) + "|" + Number(y) + "|" + Number(Quantity(item));
                actions.AddAction("LayCordSnare", "lay cord snare " + direction.label + " (1 cord)", command, '\0', 18).AtCell(x, y).InGroup(ToolGroups.Lay);
            }
        }
        internal static bool TryAct(Entity actor, Entity item, Zone zone, string command, InventoryTransaction transaction)
        {
            if (!IsCommand(command)) return false;
            string invalid = Validate(actor, item, zone);
            if (invalid != null || transaction == null) return Reject(actor, item, command, invalid ?? "missing-transaction");
            string[] fields = command.Split('|');
            if (fields.Length != 7 || !Parse(fields[2], out int ox) || !Parse(fields[3], out int oy)
                || !Parse(fields[4], out int x) || !Parse(fields[5], out int y) || !Parse(fields[6], out int count))
                return Reject(actor, item, command, "malformed-selection");
            var origin = zone.GetEntityCell(actor);
            if (WorldResourceActions.Decode(fields[1]) != zone.ZoneID || origin.X != ox || origin.Y != oy || count != Quantity(item))
                return Reject(actor, item, command, "stale-selection");
            if (!EmptyDestination(zone, origin, x, y)) return Reject(actor, item, command, "occupied-or-distant-ground");
            if (!transaction.TryClaim(actor, actor, command) || !transaction.TryClaim(item, actor, command))
                return Reject(actor, item, command, "in-progress");

            var inventory = actor.GetPart<InventoryPart>();
            var pack = inventory.Objects;
            var physics = item.GetPart<PhysicsPart>();
            var stack = item.GetPart<StackerPart>();
            var parts = item.Parts.ToArray();
            string itemId = item.ID;
            var factory = HarvestablePart.Factory;
            var snare = factory.CreateEntity(Blueprint);
            var trigger = snare?.GetPart<CordSnarePart>();
            if (!Fresh(snare) || zone.GetReadOnlyEntities().Any(e => e.ID == snare.ID))
                return Reject(actor, item, command, "invalid-snare");
            if (!transaction.TryClaim(snare, actor, command)) return Reject(actor, item, command, "in-progress");

            bool PackCurrent() => actor.GetPart<InventoryPart>() == inventory && inventory.Objects == pack;
            bool CordCurrent() => item.ID == itemId && item.BlueprintName == "KnotflaxCord"
                && item.GetPart<PhysicsPart>() == physics && item.GetPart<StackerPart>() == stack
                && item.Parts.SequenceEqual(parts);
            bool PlacementCurrent() => HarvestablePart.Factory == factory && PackCurrent()
                && WorldResourceActions.ActorCurrent(actor, zone) && zone.GetEntityCell(actor) == origin
                && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true;
            if (!PlacementCurrent() || !CordCurrent() || Quantity(item) != count || Validate(actor, item, zone) != null)
                return Reject(actor, item, command, "changed-before-payment");

            // A singleton already is the paid coil. For a stack, keep one equivalent
            // physical unit with its own identity, including any marking on that cord.
            Entity paid = count == 1 ? item : item.CloneForStack();
            if (count > 1)
            {
                if (paid.GetPart<StackerPart>() is not { } paidStack || paidStack.ParentEntity != paid
                    || !stack.CanStackWith(paid) || !transaction.TryClaim(paid, actor, command))
                    return Reject(actor, item, command, "unsafe-split");
                paidStack.StackCount = 1;
            }
            var paidPhysics = paid.GetPart<PhysicsPart>();
            var paidParts = paid.Parts.ToArray();
            string paidId = paid.ID;
            bool PaidDetached() => paid.ID == paidId && !string.IsNullOrEmpty(paidId) && paid.BlueprintName == "KnotflaxCord"
                && paid.GetPart<PhysicsPart>() == paidPhysics && paidPhysics?.ParentEntity == paid
                && paidPhysics.Takeable && paidPhysics.InInventory == null && paidPhysics.Equipped == null
                && paid.SpatialZone == null && paid.Parts.SequenceEqual(paidParts) && Quantity(paid) == 1
                && inventory.Objects?.Any(other => other?.ID == paidId) != true
                && inventory.EquippedItems?.Values.Any(other => other?.ID == paidId) != true
                && !zone.GetReadOnlyEntities().Any(other => other.ID == paidId);
            bool SourcePaid() => CordCurrent() && PaidDetached() && (count == 1
                || WorldResourceActions.Carried(actor, item, single: false) && Quantity(item) == count - 1);
            bool CanReturnToRemainder() => count > 1 && CordCurrent()
                && actor.GetPart<InventoryPart>()?.Objects != null
                && WorldResourceActions.Carried(actor, item, single: false)
                && stack.CanStackWith(paid) && CordSnareRecovery.SameSimpleCoil(item, paid);
            if (!PlacementCurrent() || !CordCurrent() || Quantity(item) != count || Validate(actor, item, zone) != null
                || count > 1 && !PaidDetached())
                return Reject(actor, item, command, "changed-before-payment");

            var receipt = InventoryTransferSnapshot.Capture(inventory, item);
            transaction.OwnItemActionRollback(item, command);
            bool paidUnit = false;
            transaction.Do(null, () =>
            {
                var currentPack = actor.GetPart<InventoryPart>();
                bool fits = currentPack?.ParentEntity == actor && (currentPack.MaxWeight < 0
                    || (long)currentPack.GetCarriedWeight() + InventoryPart.GetItemWeight(paid) <= currentPack.MaxWeight);
                if (!paidUnit || fits && PackCurrent() && SourcePaid() && (count == 1 || CanReturnToRemainder()))
                {
                    receipt.Restore();
                    return;
                }
                if (!PaidDetached()) return;
                // An outside callback can consume the last unit of the remainder.
                // Its detached object still says one, but only the paid coil survives.
                if (fits && CanReturnToRemainder() && stack.StackCount < stack.MaxStack)
                {
                    stack.StackCount++;
                    actor.GetPart<InventoryPart>().RefreshHandlingCarryPenalty();
                    return;
                }
                ReturnExactCoil(actor, paid, zone, origin);
            });
            paidUnit = receipt.Apply(() => inventory.TryStageConsumeOne(item, transaction));
            if (!paidUnit || !receipt.ClaimChanges(transaction, actor, command) || !PlacementCurrent() || !SourcePaid()
                || !Fresh(snare) || !EmptyDestination(zone, origin, x, y))
                return Reject(actor, item, command, "changed-during-payment");
            // The outer AfterInventoryAction hook can refuse this work. An
            // uncommitted snare must not catch a creature moved by that hook.
            trigger.Spent = true;
            transaction.Do(null, () =>
            {
                if (snare.SpatialZone is Zone current && current.GetEntityCell(snare) != null) current.RemoveEntity(snare);
            });
            if (!zone.AddEntity(snare, x, y)) return Reject(actor, item, command, "placement-refused");
            var target = zone.GetCell(x, y);
            var snarePhysics = snare.GetPart<PhysicsPart>();
            string snareId = snare.ID;
            transaction.BeforeCommit(() => PlacementCurrent() && SourcePaid() && snare.ID == snareId
                && snare.GetPart<CordSnarePart>() == trigger && trigger.ParentEntity == snare && trigger.Spent
                && trigger.PaidCord == null && snare.GetPart<PhysicsPart>() == snarePhysics && !snarePhysics.Takeable && !snarePhysics.Solid
                && WorldResourceActions.Ground(snare, zone) && zone.GetEntityCell(snare) == target
                && EmptyDestination(zone, origin, x, y, snare));
            transaction.ApplyAtCommit(() =>
            {
                trigger.PaidCord = paid;
                trigger.Spent = false;
            }, () =>
            {
                trigger.PaidCord = null;
                trigger.Spent = true;
            });
            transaction.AfterCommit(() =>
            {
                if (snare.SpatialZone != zone || snare.GetPart<CordSnarePart>() != trigger) return;
                ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(snare), "CordSnareArmed");
                Diag.Record("event", "CordSnareLaid", actor, snare, new { x, y, spent = 1, holdTurns = CordSnarePart.HoldTurns });
                MessageLog.Add("You stake a cord loop across the ground. It can catch any creature, including you. Unstake it while intact to recover the cord.");
            });
            return true;
        }

        private static void ReturnExactCoil(Entity actor, Entity paid, Zone originalZone, Cell origin)
        {
            var currentPack = actor.GetPart<InventoryPart>();
            var liveZone = actor.SpatialZone;
            if (liveZone != originalZone && liveZone?.GetReadOnlyEntities().Any(other => other.ID == paid.ID) == true) return;
            if (currentPack?.ParentEntity == actor && currentPack.Objects != null && currentPack.EquippedItems != null)
            {
                if (currentPack.Objects.Any(other => other?.ID == paid.ID)
                    || currentPack.EquippedItems.Values.Any(other => other?.ID == paid.ID)
                    || currentPack.AddRetrievedObject(paid)) return;
            }
            if (WorldResourceActions.ActorCurrent(actor, liveZone)
                && PlaceOnSafeGround(paid, liveZone, liveZone.GetEntityCell(actor))) return;
            PlaceOnSafeGround(paid, originalZone, origin);
        }

        private static bool PlaceOnSafeGround(Entity paid, Zone zone, Cell center)
        {
            if (center == null || center.ParentZone != zone) return false;
            if (center.IsPassable() && zone.AddEntity(paid, center.X, center.Y)) return true;
            foreach (var direction in Directions)
            {
                var next = zone.GetCell(center.X + direction.x, center.Y + direction.y);
                if (next?.IsPassable() == true && zone.AddEntity(paid, next.X, next.Y)) return true;
            }
            return false;
        }

        static string Validate(Entity actor, Entity item, Zone zone)
        {
            if (item?.BlueprintName != "KnotflaxCord") return "unsupported-material";
            if (!WorldResourceActions.ActorCurrent(actor, zone) || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true) return "actor-unavailable";
            if (!WorldResourceActions.Carried(actor, item, single: false)) return "not-carried";
            if (!actor.GetPart<InventoryPart>().CanConsumeOne(item) || LocalPorterReservationPart.Blocks(item)) return "cord-unavailable";
            if (Quantity(item) > 1 && item.GetPart<StackerPart>()?.CanSplit() != true) return "unsafe-split";
            if (HarvestablePart.Factory?.Blueprints.ContainsKey(Blueprint) != true) return "missing-snare-definition";
            return null;
        }
        static bool EmptyDestination(Zone zone, Cell origin, int x, int y, Entity stakedSnare = null)
        {
            if (origin == null || Math.Abs((long)x - origin.X) > 1 || Math.Abs((long)y - origin.Y) > 1 || x == origin.X && y == origin.Y) return false;
            var cell = zone.GetCell(x, y);
            return cell != null && cell.IsPassable() && cell.Occupants.All(e => e != null && (e == stakedSnare
                || e.HasTag("Terrain") && !e.HasTag("Creature")));
        }
        static bool Fresh(Entity snare) => snare != null && snare.BlueprintName == Blueprint && !string.IsNullOrEmpty(snare.ID)
            && snare.SpatialZone == null && snare.GetPart<PhysicsPart>() is PhysicsPart physics && physics.ParentEntity == snare
            && !physics.Solid && !physics.Takeable && physics.InInventory == null && physics.Equipped == null
            && snare.GetPart<RenderPart>()?.Visible == true && snare.GetPart<CordSnarePart>() is CordSnarePart trigger
            && trigger.ParentEntity == snare && !trigger.Spent && trigger.PaidCord == null && !snare.HasPart<HarvestablePart>()
            && snare.Parts.All(p => p.ParentEntity == snare);
        static int Quantity(Entity item) => item.GetPart<StackerPart>()?.StackCount ?? 1;
        static bool Parse(string text, out int result) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out result);
        static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
        static bool Reject(Entity actor, Entity item, string command, string reason)
        {
            Diag.Record("event", "CordSnareRejected", actor, item, new { command, reason });
            MessageLog.Add("You cannot lay that snare (" + reason.Replace('-', ' ') + ")."); return false;
        }
    }
}
