using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// A caught cutlass perch, frozen into a blade and thawed back into supper. Freezing is
    /// the player's own act with a cold thing they carry; thawing is their own act at a fire
    /// (<see cref="CampfireWorkActions"/> offers the row, as it does for drying wet gear).
    ///
    /// <para><b>What decides that something is cold enough</b> is the brewing rules, not a
    /// list here: a reagent counts when its own properties resolve to nothing but
    /// <see cref="FrozenEffect"/>. Frost lichen (cold:2) does; glacier salt does not, because
    /// cold:3 with binding:1 is also a mortar and resolves to two things at once. A later
    /// pure-cold material works with no edit.</para>
    ///
    /// <para><b>Why the blade is its own blueprint</b> rather than a frozen state on the fish:
    /// the game already turns one item into another when a thing is changed for good -- raw
    /// fish into roasted fish -- and a 1:1 swap is what keeps one catch one fish. It also
    /// means the blade is an ordinary weapon, so the equipment view shows its real damage and
    /// penetration, and a save and Continue restores it with no special case. <b>It does not
    /// melt on a timer.</b> A fish frozen through is not a glaze of frost: the cold leaves it
    /// when heat is put to it, which is the deliberate thaw, and until then it can be carried
    /// home. That is a departure from <see cref="FrozenEffect"/>, whose cold ebbs every turn;
    /// that effect is for things that are only iced over.</para>
    /// </summary>
    public static class FishBladeActions
    {
        public const string Fish = FishSpecies.Cutlass, Blade = "FrozenCutlassPerch";
        const string FreezePrefix = "FreezeFishBlade|";
        internal const string ThawPrefix = "ThawFishBlade|";

        public static bool IsCommand(string command) => command?.StartsWith(FreezePrefix, StringComparison.Ordinal) == true;
        internal static bool IsThawCommand(string command) => command?.StartsWith(ThawPrefix, StringComparison.Ordinal) == true;

        // ── what counts as cold, and what can be frozen ──

        /// <summary>True when a carried reagent's own properties brew to nothing but a freeze.</summary>
        public static bool Freezes(Entity item)
        {
            if (item?.GetPart<ReagentPart>() is not { } reagent || reagent.ParentEntity != item) return false;
            var brew = BrewResolver.Resolve(reagent.GetProperties());
            return brew.IsBrew && brew.Effects.Count == 1 && brew.HasEffect("Frozen");
        }

        /// <summary>The cold thing the next freeze would spend, or null when nothing carried is cold enough.</summary>
        public static Entity Freezer(Entity actor)
        {
            if (actor?.GetPart<InventoryPart>() is not { } pack) return null;
            return pack.Objects.FirstOrDefault(item => item != null && Freezes(item)
                && WorldResourceActions.Carried(actor, item, single: false) && pack.CanConsumeOne(item));
        }

        static bool Holds(Entity actor, Entity item, string blueprint) =>
            actor?.GetPart<InventoryPart>() is { } pack && item?.BlueprintName == blueprint
            && WorldResourceActions.Carried(actor, item, single: false) && pack.CanConsumeOne(item)
            && (item.GetPart<StackerPart>()?.StackCount ?? 1) >= 1;

        /// <summary>A blade in the hand. An equipped item is not carriage -- the pack will not spend it -- so the thaw has to know about the hand, which is also the half the player notices: thaw what you are holding and the hand comes free.</summary>
        static bool Wielded(Entity actor, Entity item) =>
            item?.BlueprintName == Blade && InventorySystem.IsEquipped(actor, item)
            && item.GetPart<PhysicsPart>() is { } physics && physics.ParentEntity == item && physics.Equipped != null;

        /// <summary>Every frozen blade on the person, in the pack or in a hand, for the fire to offer a thaw for each. Equipping takes an item out of the carried list, so the hand is a second place to look.</summary>
        internal static System.Collections.Generic.IEnumerable<Entity> Blades(Entity actor)
        {
            if (actor?.GetPart<InventoryPart>() is not { } pack) yield break;
            foreach (var item in pack.Objects.ToArray()) if (Holds(actor, item, Blade)) yield return item;
            foreach (var item in pack.EquippedItems.Values.Distinct().ToArray()) if (Wielded(actor, item)) yield return item;
        }

        /// <summary>The one blade on the person with this id, pack or hand; null when the id names none or more than one.</summary>
        internal static Entity ExactBlade(Entity actor, string escapedId)
        {
            string id = WorldResourceActions.Decode(escapedId);
            if (string.IsNullOrEmpty(id)) return null;
            var matches = Blades(actor).Where(item => item?.ID == id).ToArray();
            return matches.Length == 1 ? matches[0] : null;
        }

        // ── the rows ──

        public static void AddActions(Entity actor, Entity item, Zone zone, InventoryActionList actions)
        {
            if (actions == null || zone == null || !Holds(actor, item, Fish)) return;
            var cold = Freezer(actor);
            if (cold == null)
            {
                actions.AddDisabled("FreezeFishBlade", "freeze into a blade", "no_cold",
                    "Nothing you carry is cold enough on its own. Frost lichen will do it; gather it where the cold forage grows.", '\0', 17);
                return;
            }
            actions.AddActionWithHint("FreezeFishBlade", $"freeze into a blade (1 {cold.GetDisplayName()})",
                FreezePrefix + Uri.EscapeDataString(item.ID ?? "") + "|" + Uri.EscapeDataString(cold.ID ?? ""),
                "Freezes one fish stiff with the cold of one " + cold.GetDisplayName()
                + ". A frozen cutlass perch is a weapon you can hold, and thaws at a fire into one fish again.",
                '\0', 17, time: ActionTime.OneAction);
        }

        /// <summary>The fire's thaw rows: one per carried blade, beside its drying rows.</summary>
        internal static void AddThawRows(Entity actor, Zone zone, InventoryActionList actions)
        {
            if (actions == null || zone == null) return;
            foreach (var blade in Blades(actor).ToArray())
            {
                var row = actions.AddActionWithHint("ThawFishBlade", $"thaw {blade.GetDisplayName()} into one fish",
                    ThawPrefix + Uri.EscapeDataString(blade.ID ?? ""),
                    "Holds it to the heat until it softens. You get one cutlass perch, to eat or to cook. If you are holding it, your hand comes free.",
                    '\0', 17, time: ActionTime.OneAction);
                row.WorldMenuInput = blade;
                row.WorldMenuItemAside = "one fish, raw";
            }
        }

        // ── the two acts ──

        public static bool TryAct(Entity actor, Entity item, Zone zone, string command, InventoryTransaction transaction)
        {
            if (!IsCommand(command)) return false;
            var fields = command.Split('|');
            if (fields.Length != 3) return Reject(actor, item, command, "malformed-selection");
            var fish = WorldResourceActions.ExactCarried(actor, fields[1]);
            var cold = WorldResourceActions.ExactCarried(actor, fields[2]);
            if (fish != item || !Holds(actor, fish, Fish) || cold == null || !Freezes(cold)
                || !WorldResourceActions.Carried(actor, cold, single: false) || cold == fish)
                return Reject(actor, item, command, "fish-or-cold-unavailable");
            return Swap(actor, zone, fish, cold, Blade, command, transaction,
                "The cold goes into the fish and stays there. It is a blade now.");
        }

        /// <summary>The thaw, inside the fire's own transaction. The blade is unequipped first, so a hand is never holding a fish that no longer exists.</summary>
        internal static bool Thaw(Entity actor, Entity blade, Zone zone, string command, InventoryTransaction transaction)
        {
            if (!Holds(actor, blade, Blade) && !Wielded(actor, blade)) return Reject(actor, blade, command, "blade-unavailable");
            // Out of the hand first, then spent: a hand must never be left holding a fish
            // that no longer exists. If the swap below then refuses -- every one of those
            // paths is defensive, and none is reachable from the fire's own row -- the blade
            // itself survives, in the pack rather than the hand: the hand is not put back.
            if (Wielded(actor, blade) && !InventorySystem.UnequipItem(actor, blade))
                return Reject(actor, blade, command, "hand-not-free");
            if (!Holds(actor, blade, Blade)) return Reject(actor, blade, command, "blade-unavailable");
            return Swap(actor, zone, blade, null, Fish, command, transaction, "It softens in the heat, and is a fish again.");
        }

        /// <summary>
        /// One unit in, one unit out, in the caller's transaction: the input and any price are
        /// consumed and the product added together, or nothing moves. One catch stays one fish.
        /// </summary>
        static bool Swap(Entity actor, Zone zone, Entity input, Entity price, string into,
            string command, InventoryTransaction transaction, string said)
        {
            var pack = actor.GetPart<InventoryPart>();
            var factory = HarvestablePart.Factory;
            if (pack == null || factory == null || transaction == null) return Reject(actor, input, command, "no-transaction");
            if (!transaction.TryClaim(actor, actor, command) || !transaction.TryClaim(input, actor, command)
                || price != null && !transaction.TryClaim(price, actor, command))
                return Reject(actor, input, command, "in-progress");
            var product = factory.CreateEntity(into);
            if (product == null || product.BlueprintName != into
                || (product.GetPart<StackerPart>()?.StackCount ?? 1) != 1
                || product.GetPart<PhysicsPart>() is not { InInventory: null, Equipped: null })
                return Reject(actor, input, command, "no-product");
            // Creating the product can run other gameplay. Nothing is spent until after this.
            if (!Holds(actor, input, input.BlueprintName) || price != null && !Freezes(price)
                || price != null && !WorldResourceActions.Carried(actor, price, single: false)
                || actor.GetPart<InventoryPart>() != pack)
                return Reject(actor, input, command, "changed-before-payment");
            var receipt = InventoryTransferSnapshot.Capture(pack, product);
            transaction.Do(null, receipt.Restore);
            if (!receipt.Apply(() => pack.TryStageConsumeOne(input, transaction)
                    && (price == null || pack.TryStageConsumeOne(price, transaction))
                    && pack.AddObject(product))
                || !receipt.ClaimChanges(transaction, actor, command))
                return Reject(actor, input, command, "payment-refused");
            receipt.WatchChangedOwners(transaction);
            transaction.AfterCommit(() => MessageLog.Add(said));
            return true;
        }

        static bool Reject(Entity actor, Entity item, string command, string reason)
            => WorldResourceActions.Reject(actor, item, command, reason);
    }
}
