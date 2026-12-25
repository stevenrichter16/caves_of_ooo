using System;
using System.Linq;
using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // A recruit's trading inventory also contains consignments and worn gear.
    // Loan identity lives on the supplied item. Stack splits inherit Properties,
    // and neither a new party leader nor a new sale inherits the original loan.
    internal static class CompanionLoans
    {
        const string Borrower = "CompanionLoan.Borrower";
        const string Lender = "CompanionLoan.Lender";

        internal static bool KeepsStock(Entity owner) =>
            owner.HasPart<TraderPart>() || owner.HasPart<MerchantStockPart>() || owner.HasPart<EarnedStockPart>()
            || !string.IsNullOrEmpty(owner.GetProperty(TraderRestockSystem.ShopStockTableProp))
            || !string.IsNullOrEmpty(owner.GetPart<ConversationPart>()?.ConversationID);

        internal static bool Borrowed(Entity item) => item?.GetProperty(Borrower) != null;

        internal static bool CanManage(Entity actor, Entity owner, Entity item) =>
            Borrowed(item) ? item.GetProperty(Borrower) == owner.ID && item.GetProperty(Lender) == actor.ID
                : !KeepsStock(owner);

        internal static void EndIfTransferred(Entity item, Entity recipient)
        {
            if (Borrowed(item) && item.GetProperty(Borrower) != recipient?.ID)
                Set(item, null, null);
        }

        static void Set(Entity item, string borrower, string lender)
        {
            if (borrower == null)
            {
                item.Properties.Remove(Borrower);
                item.Properties.Remove(Lender);
                return;
            }
            item.Properties[Borrower] = borrower;
            item.Properties[Lender] = lender;
        }

        internal static bool Transfer(Entity actor, Entity owner, Entity item, bool giving, InventoryTransaction tx)
        {
            bool stock = KeepsStock(owner);
            if (giving ? Borrowed(item) : !CanManage(actor, owner, item)) return false;
            string priorOwner = item.GetProperty(Borrower), priorLender = item.GetProperty(Lender);
            string borrower = giving && stock ? owner.ID : null;
            string lender = giving && stock ? actor.ID : null;
            if (giving && stock && (string.IsNullOrEmpty(borrower) || string.IsNullOrEmpty(lender))) return false;
            tx.Do(() => Set(item, borrower, lender), () => Set(item, priorOwner, priorLender));
            tx.BeforeCommit(() => KeepsStock(owner) == stock && item.GetProperty(Borrower) == borrower
                && item.GetProperty(Lender) == lender);
            return true;
        }
    }

    /// <summary>Local, explicit management of an exact current recruit. Mutating
    /// commands join the caller's inventory receipt; input pays only on commit.
    /// Whole selected stacks retain their identity rather than merging invisibly.</summary>
    public static partial class CompanionManagementActions
    {
        public const string PackCommand = "CompanionPack";
        public const string StepAsideCommand = "CompanionStepAside";
        const string Give = "CompanionGive", Take = "CompanionTake";
        /// <summary>Recognizes only this service's commands, for native paid dispatch.</summary>
        public static bool IsCommand(string command) => IsReadOnlyCommand(command) || Prefix(command, Give) || Prefix(command, Take) || GearCommand(command) || command == StepAsideCommand;
        /// <summary>Pack inspection is a free, current-owner read.</summary>
        public static bool IsReadOnlyCommand(string command) => command == PackCommand || Prefix(command, Compare);
        static bool Prefix(string command, string verb) => command?.StartsWith(verb + "|", StringComparison.Ordinal) == true;
        static int Units(Entity item) => item.GetPart<StackerPart>()?.StackCount ?? 1;
        static bool Supply(Entity owner, Entity item) => WorldResourceActions.Carried(owner, item, false)
            && !SecondExplorationActions.Special(item) && !item.HasPart<RentalPart>() && !item.HasTag("NoDrop");
        static string Choice(string verb, Entity item) => verb + "|" + Uri.EscapeDataString(item.ID) + "|" + Units(item);
        static void Offer(InventoryActionList actions, string display, string command) => actions?.AddAction(command, display, command, '\0', 23);

        internal static bool HandleEvent(Entity follower, GameEvent e)
        {
            var actor = e.GetParameter<Entity>("Actor"); var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
            if (e.ID == "GetInventoryActions")
            {
                if (!Eligible(actor, follower, zone)) return true;
                var actions = e.GetParameter<InventoryActionList>("Actions");
                Offer(actions, "inspect companion pack and equipment", PackCommand);
                foreach (var item in actor.GetPart<InventoryPart>().Objects.ToArray())
                    if (Supply(actor, item)) Offer(actions, "give whole stack: " + item.GetDisplayName(), Choice(Give, item));
                foreach (var item in follower.GetPart<InventoryPart>().Objects.ToArray())
                    if (Supply(follower, item) && CompanionLoans.CanManage(actor, follower, item)) Offer(actions, "retrieve whole stack: " + item.GetDisplayName(), Choice(Take, item));
                OfferGear(actor, follower, actions);
                if (AsideCell(actor, follower, zone) != null) Offer(actions, "ask companion to step aside", StepAsideCommand);
                return true;
            }
            string command = e.GetStringParameter("Command");
            if (e.ID != "InventoryAction" || !IsCommand(command)) return true;
            var tx = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            if (tx == null || !Eligible(actor, follower, zone)) return true;
            var scope = new OwnerScope(actor, follower, zone);
            if (!SecondExplorationActions.Claim(tx, actor, command, follower)) return true;
            if (command == PackCommand)
            {
                if (!ReadPack(scope, tx)) return true;
            }
            else if (Prefix(command, Compare))
            {
                if (!ReadGear(scope, command, tx)) return true;
            }
            else
            {
                if (actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                    || follower.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true || !scope.Current()) return true;
                if (!(command == StepAsideCommand ? StepAside(scope, tx)
                    : GearCommand(command) ? ChangeGear(scope, command, tx) : Transfer(scope, command, tx))) return true;
            }
            e.Handled = true; return false;
        }

        static bool Transfer(OwnerScope scope, string command, InventoryTransaction tx)
        {
            var fields = command.Split('|');
            if (fields.Length != 3 || !int.TryParse(fields[2], out int quantity) || quantity < 1) return false;
            bool giving = fields[0] == Give;
            var from = giving ? scope.Actor : scope.Follower; var to = giving ? scope.Follower : scope.Actor;
            var item = WorldResourceActions.ExactCarried(from, fields[1]);
            if (!Supply(from, item) || Units(item) != quantity || !tx.TryClaim(item, scope.Actor, command)) return false;
            var source = from.GetPart<InventoryPart>(); var destination = to.GetPart<InventoryPart>();
            if (destination.Objects.Any(x => x == item || x?.ID == item.ID) || !WithinCapacity(destination, item)) return false;
            if (!CompanionLoans.Transfer(scope.Actor, scope.Follower, item, giving, tx)) return false;
            var beforeSource = InventoryTransferSnapshot.Capture(source, item);
            var beforeDestination = InventoryTransferSnapshot.Capture(destination, item);
            tx.Do(null, beforeSource.Restore); tx.Do(null, beforeDestination.Restore);
            bool moved = beforeSource.Apply(() => beforeDestination.Apply(() => source.RemoveObject(item) && destination.AddRetrievedObject(item)));
            if (!moved || !beforeSource.ClaimChanges(tx, scope.Actor, command) || !beforeDestination.ClaimChanges(tx, scope.Actor, command)) return false;
            tx.BeforeCommit(() => scope.Current() && Supply(to, item) && Units(item) == quantity
                && !source.Objects.Contains(item) && WithinCapacity(destination, null));
            tx.AfterCommit(() => MessageLog.Add((giving ? CompanionLoans.Borrowed(item) ? "You lend " : "You give " : "You retrieve ") + item.GetDisplayName()
                + (giving ? " to " : " from ") + scope.Follower.GetDisplayName() + "."));
            return true;
        }
        static bool WithinCapacity(InventoryPart pack, Entity incoming)
        {
            long weight = 0;
            foreach (var item in pack.Objects.Concat(pack.EquippedItems.Values).Distinct())
            { int amount = InventoryPart.GetItemWeight(item); if (amount < 0) return false; weight += amount; }
            if (incoming != null) { int amount = InventoryPart.GetItemWeight(incoming); if (amount < 0) return false; weight += amount; }
            return weight <= int.MaxValue && (pack.MaxWeight < 0 || weight <= pack.MaxWeight);
        }
        static bool ReadPack(OwnerScope scope, InventoryTransaction tx)
        {
            var pack = scope.Follower.GetPart<InventoryPart>();
            var carried = pack.Objects.ToArray(); var worn = pack.EquippedItems.ToArray();
            var quantities = carried.Select(Units).ToArray();
            string ReadName(Entity item) => CompanionLoans.CanManage(scope.Actor, scope.Follower, item)
                ? StorageLabels.WithMark(item, item.GetDisplayName()) : item.GetDisplayName();
            // One physical weapon may occupy more than one slot. Include its
            // mark in each line and recheck it after the inventory callbacks.
            var names = carried.Concat(worn.Select(pair => pair.Value)).Distinct().ToDictionary(item => item, ReadName);
            var lines = new List<string> { scope.Follower.GetDisplayName() + " — companion pack", "",
                "Carried weight (including equipment): " + pack.GetCarriedWeight() + ". Strength allowance (soft limit): " + pack.GetMaxCarryWeight() + ".",
                "Hard pack limit: " + (pack.MaxWeight < 0 ? "none" : pack.MaxWeight.ToString()) + ".",
                CompanionLoans.KeepsStock(scope.Follower)
                    ? "Shop goods are for sale. You can equip and take back what you lend. Collect it before parting."
                    : "Transfer choices move the complete selected stack. Equipped and bound items cannot be retrieved.", "", "Carried:" };
            if (carried.Length == 0) lines.Add("(empty)");
            foreach (var item in carried) lines.Add("- " + names[item] + " [" + Units(item) + "]" + (Supply(scope.Follower, item) && CompanionLoans.CanManage(scope.Actor, scope.Follower, item)
                    ? CompanionLoans.Borrowed(item) ? " (on loan)" : "" : " (not transferable)"));
            lines.Add(""); lines.Add("Equipment:");
            if (worn.Length == 0) lines.Add("(none)");
            string[] Equipment()
            {
                var parts = scope.Follower.GetPart<Body>()?.GetParts();
                var attacks = CombatSystem.PreviewHandAttacks(scope.Follower);
                var rows = new List<string>();
                // A fist can be the main attack even if the only equipped
                // weapon is a blade. Do not list it as another item.
                if (attacks.Any(a => !a.IsPrimary && a.Weapon.ParentEntity == a.BodyPart.Equipped))
                    foreach (var a in attacks)
                        if (a.IsPrimary && a.Weapon.ParentEntity != null && a.Weapon.ParentEntity == a.BodyPart.DefaultBehavior)
                            rows.Add("Natural attack · " + a.BodyPart.GetDisplayName() + ": "
                                + a.Weapon.ParentEntity.GetDisplayName() + " (main swing)");
                foreach (var entry in worn)
                {
                    var part = parts?.FirstOrDefault(p => p.ID.ToString() == entry.Key);
                    string slot = part?.GetDisplayName() ?? entry.Key;
                    rows.Add("- " + slot + ": " + names[entry.Value] + Swing(scope.Follower, entry.Value, part, attacks));
                }
                return rows.ToArray();
            }
            var equipment = Equipment();
            lines.AddRange(equipment);
            bool Current() => scope.Current() && carried.SequenceEqual(pack.Objects) && worn.SequenceEqual(pack.EquippedItems)
                && quantities.SequenceEqual(carried.Select(Units)) && names.All(pair => ReadName(pair.Key) == pair.Value)
                && equipment.SequenceEqual(Equipment());
            if (!Current()) return false;
            tx.BeforeCommit(() => Current()); string text = string.Join("\n", lines); tx.AfterCommit(() => MessageLog.AddAnnouncement(text)); return true;
        }
        // A bump can point to a real request without querying unrelated menu actions
        // or firing movement and status callbacks. Execution still rechecks the request.
        internal static bool CanAskToStepAside(Entity actor, Entity occupant, Zone zone)
            => (Eligible(actor, occupant, zone)
                || occupant?.GetPart<CivilianCourtesyPart>()?.AcceptsRequest(actor, zone) == true)
                && AsideCell(actor, occupant, zone) != null;

        static bool Eligible(Entity actor, Entity follower, Zone zone, bool adjacent = true)
        {
            var effect = follower?.GetEffect<RecruitedEffect>(); var brain = follower?.GetPart<BrainPart>();
            return actor != null && follower != null && actor != follower && zone != null
                && actor.HasTag("Creature") && follower.HasTag("Creature") && actor.GetStatValue("Hitpoints") > 0 && follower.GetStatValue("Hitpoints") > 0
                && WorldResourceActions.ActorCurrent(actor, zone) && WorldResourceActions.ActorCurrent(follower, zone)
                && zone.GetEntityCell(follower)?.IsVisible == true && follower.GetPart<RenderPart>()?.Visible != false
                && (!adjacent || SpatialQuery.Distance(zone, actor, follower) <= 1)
                && effect?.Owner == follower && effect.Duration != 0 && effect.Recruiter == actor
                && brain?.ParentEntity == follower && brain.CurrentZone == zone && brain.PartyLeader == actor && brain.Target == null
                && actor.GetPart<BrainPart>()?.PartyMembers.Contains(follower) == true
                && actor.GetPart<InventoryPart>()?.ParentEntity == actor && follower.GetPart<InventoryPart>()?.ParentEntity == follower
                && !FactionManager.IsHostile(actor, follower) && !FactionManager.IsHostile(follower, actor);
        }
        sealed class OwnerScope
        {
            internal readonly Entity Actor, Follower; internal readonly Zone Zone;
            readonly BrainPart brain; readonly RecruitedEffect effect; readonly InventoryPart source, destination;
            readonly Cell actorCell, followerCell;
            internal OwnerScope(Entity actor, Entity follower, Zone zone)
            { Actor=actor; Follower=follower; Zone=zone; brain=follower.GetPart<BrainPart>(); effect=follower.GetEffect<RecruitedEffect>(); source=actor.GetPart<InventoryPart>(); destination=follower.GetPart<InventoryPart>(); actorCell=zone.GetEntityCell(actor); followerCell=zone.GetEntityCell(follower); }
            internal bool Current(Cell expectedFollowerCell = null) => Eligible(Actor,Follower,Zone,expectedFollowerCell == null) && Follower.GetPart<BrainPart>()==brain && Follower.GetEffect<RecruitedEffect>()==effect
                && Actor.GetPart<InventoryPart>()==source && Follower.GetPart<InventoryPart>()==destination
                && Zone.GetEntityCell(Actor)==actorCell && Zone.GetEntityCell(Follower)==(expectedFollowerCell ?? followerCell);
        }
    }
}
