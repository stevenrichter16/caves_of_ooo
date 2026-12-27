using System;
using System.Globalization;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>Nearby, paid uses of carried water and fire clay. The selection
    /// binds the actor, recipient and available quantity. Extinguishing is an
    /// immediate rescue, not a lasting defense against a burning environment.</summary>
    public static class EmergencyDousingActions
    {
        const string WaterPrefix = "DrenchCreature|", ClayPrefix = "SmotherFire|";
        public static bool IsCommand(string command) => command != null
            && (command.StartsWith(WaterPrefix, StringComparison.Ordinal) || command.StartsWith(ClayPrefix, StringComparison.Ordinal));

        public static void AddActions(Entity actor, Entity item, Zone zone, InventoryActionList actions, Cell worldToolCell = null)
        {
            if (actions == null || ValidateSource(actor, item, zone, out bool clay, out int amount) != null) return;
            foreach (var target in zone.GetReadOnlyEntities())
            {
                bool creature = target.HasTag("Creature");
                // On a creature's own menu both uses are bound to the face the player
                // chose. A soaking is its own row, in its own group: it says that it
                // provokes, and it is never listed under putting out a fire.
                bool besideCreature = creature && worldToolCell != null;
                if (besideCreature && (target == actor || !actor.HasTag("Player"))) continue;
                bool rescue = besideCreature && ActiveBurn(target) != null;
                if (ValidateTarget(actor, target, zone, clay, true) != null
                    || !TryContact(actor, target, zone, out var contact, worldToolCell)) continue;
                string command = BuildCommand(actor, target, zone, clay, amount, contact);
                bool provokes = !clay && Provokes(actor, target);
                var row = actions.AddAction(clay ? "SmotherFire" : besideCreature && !rescue ? "SoakCreature" : "DrenchCreature",
                    (clay ? "smother flames on " : "drench ") + Recipient(actor, target, zone.GetEntityCell(actor), contact)
                    + (clay ? " (1 clay)" : " (1 water" + (provokes ? "; provokes" : "") + ")"), command, '\0', 18);
                if (provokes && contact != null && row != null)
                    row.Drench = new DrenchIntent(actor, item, target, contact, command);
                if (rescue)
                {
                    row.Display = "put out fire on " + target.GetDisplayName() + (clay ? " (1 clay)" : " (1 water)");
                    row.Hint = clay ? "One action. Fire clay smothers the flames without adding water."
                        : "One action. Water puts out the flames but leaves the recipient wet and more vulnerable to electricity.";
                    row.WorldMenuItemAside = clay ? "1 clay · no water" : "1 water · wet";
                    row.VisibleWorldTarget = target;
                    row.AtCell(contact.X, contact.Y).InGroup(ToolGroups.Extinguish);
                }
                else if (besideCreature)
                {
                    row.Display = "drench " + target.GetDisplayName() + " (1 water" + (provokes ? "; provokes" : "") + ")";
                    row.Hint = provokes ? "One action. The water soaks them through, and they will not take it kindly."
                        : "One action. The water soaks them through.";
                    row.WorldMenuItemAside = provokes ? "1 water · provokes" : "1 water · wet";
                    row.VisibleWorldTarget = target;
                    row.AtCell(contact.X, contact.Y).InGroup(ToolGroups.Drench);
                }
                else if (!creature)
                {
                    row.Hint = "Uses one fire clay to smother the flames.";
                    row.AtVisibleEntity(zone, target).InGroup(ToolGroups.Extinguish);
                }
            }
        }

        // A visitor can step into the tile where the player was filling a skin.
        // Bind consent to the original recipient and vessel, even from the pack.
        internal sealed class DrenchIntent
        {
            readonly Entity actor;
            internal readonly Entity Item, Target;
            internal readonly Cell Contact;
            internal readonly string Command;

            internal DrenchIntent(Entity actor, Entity item, Entity target, Cell contact, string command)
            {
                this.actor = actor;
                Item = item;
                Target = target;
                Contact = contact;
                Command = command;
            }

            internal bool NeedsConfirmation => !FactionManager.IsHostile(actor, Target) || CompanionCombat.UnderCalm(Target);

            internal bool IsCurrent(Entity player, Zone zone) =>
                player != null && actor == player && zone != null && zone == Contact.ParentZone && zone.GetCell(Contact.X, Contact.Y) == Contact
                && ValidateSource(actor, Item, zone, out bool clay, out int amount) == null && !clay
                && ValidateTarget(actor, Target, zone, false, true) == null
                && TryContact(actor, Target, zone, out var contact, Contact) && contact == Contact
                && Command == BuildCommand(actor, Target, zone, false, amount, Contact);

            internal string Question =>
                $"Drench {Recipient(actor, Target, Contact.ParentZone.GetEntityCell(actor), Contact)}? This will provoke them.";
        }

        /// <summary>Construct the same native selection for a self-directed NPC
        /// use without enumerating the zone's player interaction menu.</summary>
        internal static bool TryBuildSelfDousingCommand(Entity actor, Entity item, Zone zone, out string command)
        {
            command = null;
            if (ValidateSource(actor, item, zone, out bool clay, out int amount) != null || clay
                || ValidateTarget(actor, actor, zone, false, true) != null) return false;
            command = BuildCommand(actor, actor, zone, false, amount);
            return true;
        }

        // Only the player's choice of another creature needs a visible contact.
        // A large creature's anchor may be out of sight while a closer cell is in reach.
        static bool TryContact(Entity actor, Entity target, Zone zone, out Cell contact, Cell requested = null)
        {
            contact = null;
            if (target == actor || !actor.HasTag("Player") || !target.HasTag("Creature")) return true;
            foreach (var cell in zone.GetOccupiedCells(target))
            {
                if (cell == null || (requested != null && requested != cell)
                    || SpatialQuery.DistanceToCell(zone, actor, cell.X, cell.Y) > 1
                    || !WorldResourceActions.DisclosedGroundOccupant(target, zone, cell)) continue;
                contact = cell;
                return true;
            }
            return false;
        }

        static string Recipient(Entity actor, Entity target, Cell origin, Cell contact)
        {
            if (target == actor) return "yourself";
            if (contact == null) return target.GetDisplayName();
            string direction = contact == origin ? "here" : SoundingRodPart.Bearing(contact.X - origin.X, contact.Y - origin.Y);
            return target.GetDisplayName() + " " + direction;
        }

        static string BuildCommand(Entity actor, Entity target, Zone zone, bool clay, int amount, Cell contact = null)
        {
            var origin = zone.GetEntityCell(actor); var cell = zone.GetEntityCell(target);
            string command = (clay ? ClayPrefix : WaterPrefix) + Uri.EscapeDataString(zone.ZoneID ?? "")
                + "|" + Number(origin.X) + "|" + Number(origin.Y) + "|" + Uri.EscapeDataString(target.ID)
                + "|" + Number(cell.X) + "|" + Number(cell.Y) + "|" + Number(amount);
            // If the flames go out, even a friendly drench needs a fresh decision.
            return contact == null ? command : command + "|" + Number(contact.X) + "|" + Number(contact.Y)
                + (ActiveBurn(target) != null ? "|rescue" : !clay && Provokes(actor, target) ? "|provoke" : "|safe");
        }

        /// <summary>Join the outer inventory receipt. Failure preserves payment
        /// and reverses only this operation's wetness, removed flame and cooling.</summary>
        internal static bool TryAct(Entity actor, Entity item, Zone zone, string command, InventoryTransaction tx)
        {
            if (!IsCommand(command)) return false;
            string invalid = ValidateSource(actor, item, zone, out bool clay, out int amount);
            if (invalid != null || tx == null) return Reject(actor, item, invalid ?? "missing-transaction");
            string[] fields = command.Split('|');
            if (fields.Length != 8 && fields.Length != 11) return Reject(actor, item, "malformed-selection");
            var origin = zone.GetEntityCell(actor);
            var target = WorldResourceActions.ExactGround(zone, fields[4]);
            var targetCell = target == null ? null : zone.GetEntityCell(target);
            Cell selected = null;
            if (fields.Length == 11 && (!int.TryParse(fields[8], out int x) || !int.TryParse(fields[9], out int y)
                || (selected = zone.GetCell(x, y)) == null)) return Reject(actor, item, "malformed-selection");
            if (targetCell == null || !TryContact(actor, target, zone, out var contact, selected)
                || command != BuildCommand(actor, target, zone, clay, amount, contact))
                return Reject(actor, item, "stale-selection");
            invalid = ValidateTarget(actor, target, zone, clay, true);
            if (invalid != null) return Reject(actor, item, invalid);
            if (!tx.TryClaim(actor, actor, command) || !tx.TryClaim(item, actor, command) || !tx.TryClaim(target, actor, command))
                return Reject(actor, item, "in-progress");

            var inventory = actor.GetPart<InventoryPart>(); var physics = item.GetPart<PhysicsPart>();
            var parts = item.Parts.ToArray(); string blueprint = item.BlueprintName;
            var skin = item.GetPart<WaterskinPart>(); var vessel = item.GetPart<LiquidVesselPart>();
            if (clay)
            {
                var payment = InventoryTransferSnapshot.Capture(inventory, item);
                tx.Do(null, payment.Restore);
                if (!payment.Apply(() => inventory.TryConsumeOne(item)) || !payment.ClaimChanges(tx, actor, command))
                    return Reject(actor, item, "payment-refused");
            }
            else
            {
                // Hold the exact Part for undo; do not overwrite a replacement
                // vessel installed by an independent callback.
                string oldLiquid = vessel?.LiquidId;
                tx.Do(null, () => { if (skin != null) skin.Charges = amount; else { vessel.Volume = amount; vessel.LiquidId = oldLiquid; } });
                WaterTransferActions.SetUnits(item, amount - 1);
            }
            Func<bool> unchanged = () => WorldResourceActions.ActorCurrent(actor, zone)
                && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
                && zone.GetEntityCell(actor) == origin && zone.GetEntityCell(target) == targetCell
                && TryContact(actor, target, zone, out var currentContact, contact) && currentContact == contact
                && ValidateTarget(actor, target, zone, clay, false) == null
                && actor.GetPart<InventoryPart>() == inventory && item.BlueprintName == blueprint && item.Parts.SequenceEqual(parts)
                && (clay ? (amount > 1 ? WorldResourceActions.Carried(actor, item, false) && Quantity(item) == amount - 1
                    : !inventory.Objects.Contains(item) && item.SpatialZone == null && physics.InInventory == null && physics.Equipped == null)
                    : WaterTransferActions.Vessel(actor, item, out int remaining, out _) && remaining == amount - 1);
            if (!unchanged()) return Reject(actor, item, "changed-during-payment");

            var effects = target.GetPart<StatusEffectsPart>();
            var burning = ActiveBurn(target);
            var wet = target.GetEffect<WetEffect>();
            var heat = target.GetPart<ThermalPart>();
            WetEffect appliedWet = wet;
            int appliedWetDuration = wet?.Duration ?? 0;
            float? cooledTemperature = null;
            if (!clay && effects == null)
            {
                // Retain the exact manager even if a callback later replaces it.
                // Entity.ApplyEffect ordinarily creates this same lazy manager.
                effects = new StatusEffectsPart();
                var created = effects;
                tx.Do(() => target.AddPart(created), () =>
                {
                    if (target.GetPart<StatusEffectsPart>() == created && created.EffectCount == 0)
                        target.RemovePart(created);
                });
            }
            bool provokes = !clay && burning == null && !BrainPart.ArePartyAligned(actor, target);
            bool removedBurn = false;
            if (burning != null)
            {
                int index = effects.GetAllEffects().ToList().IndexOf(burning);
                string cause = burning.LastRemovalCause;
                tx.Do(null, () =>
                {
                    if (!removedBurn || effects.GetAllEffects().Any(e => e is BurningEffect && e != burning)) return;
                    bool restoreAura = !effects.GetAllEffects().Contains(burning);
                    burning.LastRemovalCause = cause;
                    effects.RestoreRemovedEffectForInventoryUndo(burning, index);
                    if (restoreAura && target.GetPart<StatusEffectsPart>() == effects && target.SpatialZone != null
                        && target.SpatialZone.GetEntityCell(target)?.Objects.Contains(target) == true)
                        AsciiFxBus.StartAura(target.SpatialZone, target, burning.GetAuraTheme());
                });
            }
            if (!clay)
            {
                var incoming = new WetEffect(1);
                if (wet != null)
                {
                    float moisture = wet.Moisture; int duration = wet.Duration;
                    tx.Do(null, () =>
                    {
                        if (wet.Moisture == 1f) wet.Moisture = moisture;
                        if (wet.Duration == appliedWetDuration) wet.Duration = duration;
                    });
                }
                else
                {
                    // Wet has no intrinsic stat penalty to reverse. Removing its
                    // exact new record also works on a now-detached manager and
                    // never removes an independently installed replacement Wet.
                    tx.Do(null, () => effects.RemoveAddedEffectForInventoryUndo(incoming));
                }
                if (!target.ApplyEffectWithReceipt(incoming, actor, zone, null, null, tx.AfterCommit))
                    return Reject(actor, item, "wetness-refused");
                appliedWet = target.GetEffect<WetEffect>();
                if (target.GetPart<StatusEffectsPart>() != effects || appliedWet != (wet ?? incoming)
                    || !WorldResourceActions.Finite(appliedWet.Moisture) || appliedWet.Moisture < 1f)
                    return Reject(actor, item, "wetness-changed");
                // An expiring wet entry can still receive the stack callback.
                // Renew that same record instead of making a second wet effect.
                if (appliedWet.Duration == 0) appliedWet.Duration = Effect.DURATION_INDEFINITE;
                appliedWetDuration = appliedWet.Duration;
            }
            if (!unchanged() || ActiveBurn(target) != burning || target.GetPart<ThermalPart>() != heat)
                return Reject(actor, item, "changed-during-application");
            if (burning != null)
            {
                if (heat != null)
                {
                    float temperature = heat.Temperature;
                    cooledTemperature = Math.Min(temperature, Math.Min(heat.AmbientTemperature, IgnitionThreshold(target, heat) - 1f));
                    tx.Do(() => heat.Temperature = cooledTemperature.Value, () =>
                    {
                        if (heat.Temperature == cooledTemperature.Value) heat.Temperature = temperature;
                    });
                }
                removedBurn = true;
                if (!effects.RemoveEffect(burning) || ActiveBurn(target) != null) return Reject(actor, item, "flame-removal-refused");
            }
            if (!unchanged()) return Reject(actor, item, "changed-during-rescue");
            // AfterInventoryAction runs after this helper returns. Its callbacks
            // may succeed while invalidating the selected owner or rescue state.
            tx.BeforeCommit(() => unchanged() && target.GetPart<StatusEffectsPart>() == effects
                && target.GetPart<ThermalPart>() == heat && ActiveBurn(target) == null
                && (clay || target.GetEffect<WetEffect>() == appliedWet && appliedWet.Owner == target
                    && appliedWet.Moisture == 1f && appliedWet.Duration == appliedWetDuration && appliedWet.Duration != 0)
                && (!cooledTemperature.HasValue || heat.Temperature == cooledTemperature.Value));
            // After commit, one failing notification must
            // not suppress the remaining visual update or the paid-use receipt.
            if (provokes) tx.AfterCommit(() => target.GetPart<BrainPart>()?.SetPersonallyHostile(actor));
            if (removedBurn) tx.AfterCommit(() => target.FireEvent("Extinguished"));
            tx.AfterCommit(() => ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(target), clay ? "Smothered" : "Drenched"));
            tx.AfterCommit(() => Diag.Record("event", "EmergencyDousingUsed", actor, target,
                new { blueprint, clay, extinguished = removedBurn, provoked = provokes, spent = 1 }));
            string message = UseMessage(actor, target, clay, origin, contact);
            tx.AfterCommit(() => MessageLog.AddObserved(actor, message));
            return true;
        }

        static string ValidateSource(Entity actor, Entity item, Zone zone, out bool clay, out int amount)
        {
            clay = item?.BlueprintName == "FireClay"; amount = 0;
            if (!WorldResourceActions.ActorCurrent(actor, zone) || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true) return "actor-unavailable";
            if (clay)
            {
                if (!WorldResourceActions.Carried(actor, item, false)) return "clay-not-carried";
                amount = Quantity(item);
            }
            else if (!WaterTransferActions.Vessel(actor, item, out amount, out _) || amount == 0) return "no-carried-water";
            return null;
        }
        static string ValidateTarget(Entity actor, Entity target, Zone zone, bool clay, bool requireChange)
        {
            if (!WorldResourceActions.Nearby(actor, target, zone) || CombatSystem.IsDeathHandled(target)
                || target.GetStatValue("Hitpoints", 1) <= 0 || WorldResourceActions.ExactGround(zone, Uri.EscapeDataString(target.ID)) != target
                || target.GetPart<DestructiblePart>() is DestructiblePart structure && (structure.Gone || structure.HP <= 0)) return "recipient-unavailable";
            if (!clay && !target.HasTag("Creature")) return "recipient-not-a-creature";
            var effects = target.GetPart<StatusEffectsPart>();
            if (effects != null && (effects.ParentEntity != target || effects.GetAllEffects().Count(e => e is BurningEffect) > 1
                || effects.GetAllEffects().Count(e => e is WetEffect) > 1)) return "ambiguous-status";
            var burn = target.GetEffect<BurningEffect>(); var wet = target.GetEffect<WetEffect>();
            if (burn != null && (burn.GetType() != typeof(BurningEffect) || !WorldResourceActions.Finite(burn.Intensity))) return "unsupported-flame";
            if (wet != null && (wet.GetType() != typeof(WetEffect) || !WorldResourceActions.Finite(wet.Moisture) || wet.Moisture < 0 || wet.Moisture > 1)) return "unsupported-wetness";
            var heat = target.GetPart<ThermalPart>();
            if (heat != null && (heat.ParentEntity != target || !WorldResourceActions.Finite(heat.Temperature)
                || !WorldResourceActions.Finite(heat.AmbientTemperature) || !WorldResourceActions.Finite(heat.FlameTemperature)
                || !WorldResourceActions.Finite(IgnitionThreshold(target, heat)))) return "invalid-temperature";
            if (requireChange && (clay ? ActiveBurn(target) == null
                : ActiveBurn(target) == null && wet != null && wet.Duration != 0 && wet.Moisture >= 1f)) return "nothing-to-change";
            return null;
        }
        static BurningEffect ActiveBurn(Entity target)
        { var effect = target?.GetEffect<BurningEffect>(); return effect != null && effect.Intensity > 0 && effect.Duration != 0 ? effect : null; }
        static bool Provokes(Entity actor, Entity target) => ActiveBurn(target) == null && !BrainPart.ArePartyAligned(actor, target);
        static float IgnitionThreshold(Entity target, ThermalPart heat)
        { float volatility = target.GetPart<MaterialPart>()?.Volatility ?? 0; return heat.FlameTemperature - (volatility > 0 ? volatility * 100 : 0); }
        static int Quantity(Entity item) => item.GetPart<StackerPart>()?.StackCount ?? 1;
        static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);
        static string UseMessage(Entity actor, Entity target, bool clay, Cell origin, Cell contact)
        {
            if (actor.HasTag("Player"))
            {
                if (clay && contact == null) return "You smother the flames with fire clay. It leaves no protective coating.";
                string who = Recipient(actor, target, origin, contact);
                return clay ? "You smother the flames on " + who + " with fire clay. It leaves no protective coating."
                    : "You soak " + who + " with one water. Wetness conducts electricity.";
            }
            string recipient = target == actor ? "itself" : target.GetDisplayName();
            return actor.GetDisplayName() + (clay ? " smothers the flames on " + recipient + " with fire clay."
                : " douses " + recipient + " with one water. Wetness conducts electricity.");
        }
        static bool Reject(Entity actor, Entity item, string reason)
        {
            Diag.Record("event", "EmergencyDousingRejected", actor, item, new { reason });
            if (actor?.HasTag("Player") == true)
                MessageLog.Add("You cannot use that supply here (" + reason.Replace('-', ' ') + ").");
            return false;
        }
    }
}
