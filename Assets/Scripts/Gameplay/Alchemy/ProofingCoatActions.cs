using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Coating a garment from a flask of proofing (Docs/MACHINE-PROOFING.md): the temporary tier. A flask holding an element's proofing offers one row per garment you hold, worn or not and of any
    /// armor, not just leather and cloth. One unit is one coat: <see cref="ProofingRules.CoatAmount"/> of that resistance for <see cref="ProofingRules.CoatTurns"/> worn turns, kept on the garment as an
    /// <see cref="EnhancementSteeped"/> and paused while it is off. The same element tops the turns up to <see cref="ProofingRules.CoatMaxTurns"/> (a coat adds time, never power); another element
    /// replaces what is there, and the row says so. It needs no machine and works at once on a garment you are wearing. The unit and the garment's new state commit together or not at all.
    /// </summary>
    internal static class ProofingCoatActions
    {
        const string Prefix = "CoatGarment|";
        const int FirstUsePriority = 23; // Keep the proofing's own use above ordinary liquid handling.

        internal static bool IsCommand(string command) => command != null && command.StartsWith(Prefix, StringComparison.Ordinal);

        /// <summary>Everything the actor holds that could be a garment: the pack, and what is worn (equipping takes an item out of the pack's list).</summary>
        static List<Entity> Holdings(Entity actor)
        {
            var list = new List<Entity>(); var pack = actor?.GetPart<InventoryPart>(); if (pack == null) return list;
            foreach (var item in pack.Objects) if (item != null && !list.Contains(item)) list.Add(item);
            if (pack.EquippedItems != null) foreach (var item in pack.EquippedItems.Values) if (item != null && !list.Contains(item)) list.Add(item);
            return list;
        }

        /// <summary>A garment the actor holds (in the pack, worn or not): armor that is not a creature, held exactly once; a stack of identical garments counts (one unit is split off when it is treated).</summary>
        static bool Held(Entity actor, Entity item)
        {
            var physics = item?.GetPart<PhysicsPart>();
            if (item == null || string.IsNullOrEmpty(item.ID) || item.GetPart<ArmorPart>() == null || item.HasTag("Creature")
                || item.SpatialZone != null || physics?.ParentEntity != item || !physics.Takeable
                || Holdings(actor).Count(o => o == item || o.ID == item.ID) != 1 || !GarmentStacks.WholeOrSplittable(actor, item))
                return false;
            if (Worn(actor, item))
                return physics.Equipped == actor && physics.InInventory == null && actor.GetPart<InventoryPart>().FindEquippedBodyPart(item) != null;
            return WorldResourceActions.Carried(actor, item, single: false);
        }

        static bool Worn(Entity actor, Entity item) => actor.GetPart<InventoryPart>()?.EquippedItems?.ContainsValue(item) == true;

        static EnhancementSteeped CoatOf(Entity garment) => garment.Parts.OfType<EnhancementSteeped>().FirstOrDefault();

        static bool SameCoat(EnhancementSteeped coat, ProofingElement element)
            => coat != null && ProofingRegistry.Canonical(coat.Kind) == element.Id;

        static int ExtendedTurns(int turns)
            => turns >= ProofingRules.CoatMaxTurns - ProofingRules.CoatTurns
                ? ProofingRules.CoatMaxTurns : turns + ProofingRules.CoatTurns;

        static string Selection(Entity actor, Entity flask, Entity garment, ProofingElement element, EnhancementSteeped coat)
        {
            bool worn = Worn(actor, garment);
            bool active = worn && EnhancementSteeped.FindEffect(actor, garment.ID) != null;
            return $"{Prefix}{Uri.EscapeDataString(flask.ID)}|{Uri.EscapeDataString(element.Id)}|"
                + $"{Uri.EscapeDataString(coat?.Kind ?? "")}|{coat?.Amount}|{coat?.TurnsLeft}|{worn}|{active}|"
                + $"{GarmentStacks.Count(garment)}|{Uri.EscapeDataString(garment.ID)}";
        }

        static Entity SelectedGarment(Entity actor, string command)
        {
            var id = WorldResourceActions.Decode(command.Substring(command.LastIndexOf('|') + 1));
            return Holdings(actor).FirstOrDefault(item => item.ID == id);
        }

        /// <summary>The element a flask holds proofing for, with a unit to spend; null for any other flask.</summary>
        static ProofingElement Element(Entity actor, Entity flask, out LiquidVesselPart vessel)
        {
            vessel = flask?.GetPart<LiquidVesselPart>(); var stack = flask?.GetPart<StackerPart>();
            if (vessel == null || vessel.ParentEntity != flask || flask.HasPart<WaterskinPart>() || !WorldResourceActions.Carried(actor, flask) || (stack != null && stack.StackCount != 1)) return null;
            if (vessel.Capacity <= 0 || vessel.Volume < 1 || vessel.Volume > vessel.Capacity) return null;
            return ProofingRegistry.ByLiquid(vessel.LiquidId);
        }

        /// <summary>Null when this garment could be coated with this element now; otherwise the refusal code and the sentence that says why.</summary>
        static string Refusal(Entity garment, ProofingElement element, out string why)
        {
            why = null; var coat = CoatOf(garment);
            if (coat == null && ItemEnhancing.CountEnhancements(garment) >= ItemEnhancing.MAX_ENHANCEMENTS_PER_ITEM) { why = "This piece already holds two treatments."; return "slot-cap"; }
            if (SameCoat(coat, element) && coat.TurnsLeft >= ProofingRules.CoatMaxTurns) { why = "It already holds as much " + element.Label + " coat as it can (" + ProofingRules.CoatMaxTurns + " turns)."; return "max-coat"; }
            return null;
        }

        static string DescribeCoat(Entity actor, Entity garment, ProofingElement element, EnhancementSteeped coat, string seen)
        {
            string text = $"Spends one unit of {element.Label}-proofing. ";
            bool alreadyCounted = false;
            int amount = ProofingRules.CoatAmount;
            if (SameCoat(coat, element))
            {
                int after = ExtendedTurns(coat.TurnsLeft);
                amount = coat.Amount;
                bool worn = Worn(actor, garment);
                alreadyCounted = worn && EnhancementSteeped.FindEffect(actor, garment.ID) != null;
                text += $"Adds {after - coat.TurnsLeft} worn turns ({coat.TurnsLeft} to {after}). ";
                text += worn && !alreadyCounted
                    ? $"Restores +{amount} {element.Label} resistance while worn."
                    : $"The coat stays at +{amount} {element.Label} resistance while worn.";
            }
            else
            {
                if (coat != null) text += $"Replaces {coat.TurnsLeft} worn turns of {coat.Label} coat. ";
                text += $"+{amount} {element.Label} resistance for {ProofingRules.CoatTurns} worn turns. Blunts {element.Status}.";
            }
            return text + " Pauses when taken off." + seen
                + ProofingPressActions.ResistanceNote(actor, garment, element, amount, alreadyCounted);
        }

        internal static string DescribeSelection(Entity actor, Entity flask, Zone zone, string command)
        {
            if (!IsCommand(command) || !WorldResourceActions.ActorCurrent(actor, zone)) return null;
            var element = Element(actor, flask, out _);
            if (element == null) return null;
            var garment = SelectedGarment(actor, command);
            if (garment == flask || !Held(actor, garment)) return null;
            var existing = CoatOf(garment);
            if (command != Selection(actor, flask, garment, element, existing)) return null;
            string coat = Refusal(garment, element, out var reason) == null
                ? DescribeCoat(actor, garment, element, existing, ProofingPressActions.SeenNote(zone, actor, element))
                : reason;
            return $"Coat {garment.GetDisplayName()}\n\n{coat}";
        }

        internal static void AddActions(Entity actor, Entity flask, Zone zone, InventoryActionList actions)
        {
            if (actions == null || actor == null || !WorldResourceActions.ActorCurrent(actor, zone)) return;
            var element = Element(actor, flask, out var vessel); if (element == null) return;
            var garments = Holdings(actor).Where(o => o != flask && Held(actor, o)).ToList();
            // What you wear first (the pieces you are about to rely on), then by name; every held garment remains reachable in the scrolling menu.
            garments.Sort((a, b) => Worn(actor, a) != Worn(actor, b) ? (Worn(actor, a) ? -1 : 1) : string.CompareOrdinal(a.GetDisplayName(), b.GetDisplayName()) is int c && c != 0 ? c : string.CompareOrdinal(a.ID, b.ID));
            if (garments.Count == 0) { actions.AddDisabled("CoatGarment", "coat a garment", "no-garment", "Nothing you carry fits: armor or clothing.", '\0', FirstUsePriority); return; }
            string seen = ProofingPressActions.SeenNote(zone, actor, element);
            for (int i = 0; i < garments.Count; i++)
            {
                var garment = garments[i]; var coat = CoatOf(garment); string refusal = Refusal(garment, element, out string why);
                string note = coat == null ? "" : SameCoat(coat, element)
                    ? $" (adds {Math.Max(0, ExtendedTurns(coat.TurnsLeft) - coat.TurnsLeft)} turns to {coat.TurnsLeft})"
                    : $" (replaces {coat.TurnsLeft} turns of {coat.Label} coat)";
                string label = "coat " + garment.GetDisplayName() + GarmentStacks.Suffix(garment) + (Worn(actor, garment) ? " (worn)" : "") + note;
                int priority = FirstUsePriority + (garments.Count - 1 - i);
                if (refusal == null) actions.AddActionWithHint("CoatGarment", label, Selection(actor, flask, garment, element, coat),
                    DescribeCoat(actor, garment, element, coat, seen), '\0', priority, false, ActionTime.OneAction);
                else actions.AddDisabled("CoatGarment", label, refusal, why, '\0', priority);
            }
        }

        internal static bool TryAct(Entity actor, Entity flask, Zone zone, string command, InventoryTransaction tx)
        {
            if (!IsCommand(command)) return false;
            var element = Element(actor, flask, out var vessel); var pack = actor?.GetPart<InventoryPart>();
            if (element == null || pack == null || !WorldResourceActions.ActorCurrent(actor, zone)) return Reject(actor, flask, "unavailable");
            var garment = SelectedGarment(actor, command);
            if (garment == null || garment == flask || !Held(actor, garment)) return Reject(actor, flask, "garment-unavailable");
            string refusal = Refusal(garment, element, out string why); if (refusal != null) { MessageLog.Add(why); return Reject(actor, flask, refusal); }
            if (command != Selection(actor, flask, garment, element, CoatOf(garment))) return Reject(actor, flask, "selection-changed");
            bool own = tx == null; tx ??= new InventoryTransaction();
            try
            {
                if (!tx.TryClaim(actor, actor, command) || !tx.TryClaim(flask, actor, command) || !tx.TryClaim(garment, actor, command)) return Reject(actor, flask, "in-progress");
                bool worn = Worn(actor, garment); int volumeBefore = vessel.Volume; string liquidBefore = vessel.LiquidId; string garmentName = garment.GetDisplayName();
                var prior = CoatOf(garment); bool hadPrior = prior != null; string priorKind = prior?.Kind; int priorLeft = prior?.TurnsLeft ?? 0, priorTotal = prior?.TurnsTotal ?? 0, priorAmount = prior?.Amount ?? 0;
                bool extend = SameCoat(prior, element); int newLeft = 0;
                bool hadLive = worn && EnhancementSteeped.FindEffect(actor, garment.ID) != null;
                // A stack of identical garments gives up one unit, which is treated and put back as its own single item (never stacked with the plain ones).
                var stack = garment.GetPart<StackerPart>(); bool split = !worn && !hadPrior && stack != null && stack.StackCount > 1; int stackBefore = stack?.StackCount ?? 1; Entity target = garment; bool added = false;

                void Restore()
                {
                    // Back to exactly what was there: no coat, or the prior one (kind, amount, turns), on the wearer too when worn.
                    var current = CoatOf(target);
                    if (current != null) ItemEnhancing.Remove(target, "EnhancementSteeped", worn ? actor : null);
                    if (split)
                    {
                        if (added) pack.Objects.Remove(target);
                        if (stack != null) stack.StackCount = stackBefore;
                        pack.RefreshHandlingCarryPenalty();
                    }
                    if (!hadPrior) return;
                    if (!ItemEnhancing.Apply(garment, "EnhancementSteeped")) return;
                    var again = CoatOf(garment); if (again == null) return;
                    again.Kind = priorKind; again.Amount = priorAmount; again.TurnsTotal = priorTotal; again.TurnsLeft = priorLeft;
                    if (worn) again.OnEquipped(actor, garment);
                }

                tx.Do(() =>
                {
                    vessel.Volume = volumeBefore - 1; vessel.LiquidId = vessel.Volume == 0 ? "" : liquidBefore;
                    if (extend)
                    {
                        newLeft = ExtendedTurns(priorLeft);
                        prior.TurnsLeft = newLeft; prior.TurnsTotal = Math.Max(prior.TurnsTotal, newLeft);
                        var live = worn ? EnhancementSteeped.FindEffect(actor, garment.ID) : null; if (live != null) live.Duration = newLeft; else if (worn) prior.OnEquipped(actor, garment);   // a worn coat whose effect was dispelled gets it back
                        return;
                    }
                    if (hadPrior) ItemEnhancing.Remove(garment, "EnhancementSteeped", worn ? actor : null);
                    if (split) { target = stack.RemoveOne(); if (target == null) { target = garment; return; } }   // one unit off the stack, not yet in the pack
                    if (!ItemEnhancing.Apply(target, "EnhancementSteeped")) return;
                    var fresh = CoatOf(target); if (fresh == null) return;
                    fresh.Kind = element.Id; fresh.Amount = ProofingRules.CoatAmount; fresh.TurnsTotal = ProofingRules.CoatTurns; fresh.TurnsLeft = ProofingRules.CoatTurns; newLeft = fresh.TurnsLeft;
                    if (worn) fresh.OnEquipped(actor, garment);   // applied with the kind and turns already set, so it works at once
                    if (split) added = pack.AddObject(target);   // enhanced first, so it never merges back into the plain stack
                },
                () =>
                {
                    vessel.Volume = volumeBefore; vessel.LiquidId = liquidBefore;
                    if (extend)
                    {
                        prior.TurnsLeft = priorLeft; prior.TurnsTotal = priorTotal;
                        var live = worn ? EnhancementSteeped.FindEffect(actor, garment.ID) : null;
                        if (live != null) { if (hadLive) live.Duration = priorLeft; else prior.OnUnequipped(actor, garment); }
                        return;
                    }
                    Restore();
                });
                var after = CoatOf(target); if (after == null || ProofingRegistry.Canonical(after.Kind) != element.Id || (split && !added)) return Reject(actor, flask, "not-applied");
                tx.AfterCommit(() =>
                {
                    MessageLog.Add(extend ? "You work another coat of " + element.Label + "-proofing into " + garmentName + ": " + newLeft + " turns of wear now."
                        : "You coat " + garmentName + " with " + element.Label + "-proofing. It will turn " + element.Label + " for " + ProofingRules.CoatTurns + " turns of wear." + (hadPrior ? " The " + SteepedAcidEffect.ElementLabel(priorKind) + " coat is gone." : ""));
                    Diag.Record("liquid", "GarmentCoated", actor, target, new { element = element.Id, extended = extend, turns = newLeft, replaced = hadPrior && !extend, flaskLeft = volumeBefore - 1, worn });
                });
                if (own) tx.Commit();
                return true;
            }
            finally { if (own) tx.Rollback(); }
        }

        static bool Reject(Entity actor, Entity target, string reason)
        {
            Diag.Record("liquid", "GarmentCoatRefused", actor, target, new { reason });
            if (actor?.HasTag("Player") == true && reason != "slot-cap" && reason != "max-coat") MessageLog.Add("You cannot coat that now; nothing is spent.");
            return false;
        }
    }
}
