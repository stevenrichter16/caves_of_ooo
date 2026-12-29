using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static CavesOfOoo.Core.WaterTransferActions;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>One rinse can stop direct corrosion and wash off a limited amount
    /// of liquid acid. Only the exposures quoted before payment can be cleaned.</summary>
    public static class AcidRinseActions
    {
        public const int WaterCost = 2, MaximumAmount = 20;
        const string Prefix = "RinseAcid|";
        public static bool IsCommand(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true;
        internal static string UseSummary => "Choose Rinse acid on the affected square or in your pack. Use 2 clean water from one vessel or 1 each from two.";
        public static string UseText => "Rinse yourself or a visible companion beside you. Two measures of clean water stop corrosion and wash off up to "
            + MaximumAmount + " measures of liquid acid. The target gets wet, which conducts electricity.";

        // Liquid contact and direct corrosion are independent. Pin presence as
        // well as identity so a later effect cannot be cleaned by an old choice.
        readonly struct Exposure
        {
            public readonly LiquidCoveredEffect Coat;
            public readonly AcidicEffect Direct;
            public readonly int Amount;
            public readonly string Quote;

            public Exposure(StatusEffectsPart status, LiquidCoveredEffect coat, AcidicEffect direct)
            {
                Coat = coat;
                Direct = direct;
                Amount = coat?.Amount ?? 0;
                string liquid = coat == null ? "-" : Identity(coat) + ":" + N(coat.Duration)
                    + ":" + Escape(coat.AppliedModsRaw) + ":" + Escape(coat.SourceActorId);
                string acid = direct == null ? "-" : Identity(direct) + ":" + N(direct.Duration)
                    + ":" + N(BitConverter.SingleToInt32Bits(direct.Corrosion));
                Quote = Identity(status) + ":" + liquid + ":" + acid;
            }

            public string Preview(bool self)
            {
                string result = Direct == null ? "" : "Stop corrosion. ";
                if (Coat != null) result += $"Remove {Math.Min(MaximumAmount, Amount)} of {Amount} acid. ";
                if (Amount > MaximumAmount) result += "The remaining acid can still hurt. ";
                return result + (self ? "You" : "They") + " will get wet.";
            }
        }

        // Only the last measure in a vessel needs a partner. Never dip into a fuller one as a side effect.
        static IEnumerable<(Entity Vessel, int Initial, int Capacity)> Singles(Entity actor, Zone zone)
        {
            foreach (var candidate in actor.GetPart<InventoryPart>().Objects)
                if (Source(actor, candidate, zone, out int amount, out int capacity, out _) && amount == 1)
                    yield return (candidate, amount, capacity);
        }

        public static void AddActions(Entity actor, Entity item, Zone zone, InventoryActionList actions)
        {
            if (actions == null || !Source(actor, item, zone, out int units, out int cap, out Part vessel)) return;
            var origin = zone.GetEntityCell(actor);
            foreach (var target in zone.GetReadOnlyEntities())
            {
                if (!target.HasTag("Creature") || (target.GetEffect<LiquidCoveredEffect>() == null && target.GetEffect<AcidicEffect>() == null)
                    || !Recipient(actor, target, zone, out var exposure)) continue;
                var cell = zone.GetEntityCell(target);
                string command = Prefix + Escape(zone.ZoneID) + "|" + N(origin.X) + "|" + N(origin.Y) + "|" + Escape(item.ID)
                    + "|" + N(units) + "|" + N(cap) + "|" + (vessel is WaterskinPart ? "skin" : "flask")
                    + "|" + Escape(target.ID) + "|" + N(cell.X) + "|" + N(cell.Y) + "|" + N(exposure.Amount)
                    + "|" + exposure.Quote + "|" + Context(actor, item, vessel, target, zone)
                    + "|" + Escape(item.BlueprintName);
                string title = "rinse acid from " + (target == actor ? "yourself" : target.GetDisplayName());
                string effect = exposure.Preview(target == actor);
                void AtTarget(InventoryAction row)
                {
                    if (target == actor) row.AtCell(origin.X, origin.Y);
                    else row.AtVisibleEntity(zone, target);
                    row.InGroup("rinse acid");
                }
                if (units >= WaterCost)
                {
                    AtTarget(actions.AddActionWithHint("RinseAcid", title + " (2 water)", command,
                        effect, priority: 30, time: ActionTime.OneAction));
                    continue;
                }

                var singles = WaterTransferActions.NameVessels(Singles(actor, zone)).ToList();
                if (singles.Count < 2)
                {
                    var blocked = actions.AddDisabled("RinseAcid", title, "more-clean-water",
                        "You need 1 more clean water. Refill this vessel or use one holding 2.", priority: 18);
                    // A fuller vessel already offers this action on the square.
                    if (!actor.GetPart<InventoryPart>().Objects.Any(other =>
                        Source(actor, other, zone, out int supply, out _, out _) && supply >= WaterCost))
                        AtTarget(blocked);
                    continue;
                }

                // Both flasks offer the same pair. Give it one name in either order so C shows it once.
                int index = singles.FindIndex(entry => entry.Vessel == item);
                if (index < 0) continue;
                for (int i = 0; i < singles.Count; i++)
                {
                    if (i == index) continue;
                    var other = singles[i];
                    string pair = singles[Math.Min(i, index)].Name + " and " + singles[Math.Max(i, index)].Name;
                    string choice = title + " (1 each)" + (singles.Count > 2 ? " " + pair : "");
                    string split = command + "|" + Escape(other.Vessel.ID) + "|" + SecondQuote(other.Vessel, other.Capacity);
                    var row = actions.AddActionWithHint("RinseAcid", choice, split,
                        "Use 1 water from each vessel (" + pair + "). " + effect, priority: 30, time: ActionTime.OneAction);
                    row.Shared = true;
                    AtTarget(row);
                }
            }
        }

        static Part Holder(Entity item) => (Part)item.GetPart<WaterskinPart>() ?? item.GetPart<LiquidVesselPart>();
        static string SecondQuote(Entity item, int capacity) => Identity(item) + ":" + Identity(Holder(item))
            + ":" + N(capacity) + ":" + Escape(item.BlueprintName);

        // One debit per exact physical vessel. A veto must not undo someone else's refill or change of liquid.
        static Func<bool> Debit(Entity actor, Entity item, int units, int cap, int cost, InventoryTransaction tx)
        {
            var vessel = Holder(item);
            var physics = item.GetPart<PhysicsPart>();
            var parts = item.Parts.ToArray();
            string id = Escape(item.ID), blueprint = item.BlueprintName;
            tx.Do(() => WaterTransferActions.SetUnits(item, units - cost), () => {
                if (vessel.ParentEntity != item || !item.Parts.Contains(vessel) || Holder(item) != vessel)
                { Diag.Record("event", "AcidRinseUndoVesselOwnerChanged", actor, item); return; }
                if (vessel is WaterskinPart skin)
                    skin.Charges = WaterQuantityUndo.Restore(skin.Charges, -cost, Math.Min(cap, Math.Max(0, skin.Capacity)));
                else if (vessel is LiquidVesselPart flask && (flask.LiquidId == "water"
                    || flask.Volume == 0 && string.IsNullOrEmpty(flask.LiquidId)))
                {
                    flask.Volume = WaterQuantityUndo.Restore(flask.Volume, -cost, Math.Min(cap, Math.Max(0, flask.Capacity)));
                    if (flask.Volume > 0) flask.LiquidId = "water";
                }
                else Diag.Record("event", "AcidRinseUndoLiquidChanged", actor, item);
            });
            return () => WorldResourceActions.ExactCarried(actor, id) == item && item.GetPart<PhysicsPart>() == physics
                && item.BlueprintName == blueprint && item.Parts.SequenceEqual(parts) && parts.All(p => p.ParentEntity == item)
                && Holder(item) == vessel && WaterTransferActions.Vessel(actor, item, out int now, out int capacity)
                && now == units - cost && capacity == cap;
        }

        internal static bool TryAct(Entity actor, Entity item, Zone zone, string command, InventoryTransaction tx)
        {
            if (!IsCommand(command) || tx == null || !Source(actor, item, zone, out int units, out int cap, out Part vessel))
                return Reject(actor, item, "source-unavailable");
            var f = command.Split('|');
            if (f.Length != (units == 1 ? 17 : 15) || !Number(f[2], out int ox) || !Number(f[3], out int oy)
                || !Number(f[5], out int quotedUnits) || !Number(f[6], out int quotedCap)
                || !Number(f[9], out int x) || !Number(f[10], out int y) || !Number(f[11], out int amount))
                return Reject(actor, item, "malformed-selection");
            var target = WorldResourceActions.ExactGround(zone, f[8]); var origin = zone.GetEntityCell(actor);
            var at = target == null ? null : zone.GetEntityCell(target);
            if (WorldResourceActions.Decode(f[1]) != zone.ZoneID || origin.X != ox || origin.Y != oy
                || WorldResourceActions.Decode(f[4]) != item.ID || units != quotedUnits || cap != quotedCap
                || f[7] != (vessel is WaterskinPart ? "skin" : "flask") || at == null || at.X != x || at.Y != y
                || !Recipient(actor, target, zone, out var exposure) || exposure.Amount != amount || exposure.Quote != f[12]
                || Context(actor, item, vessel, target, zone) != f[13] || WorldResourceActions.Decode(f[14]) != item.BlueprintName)
                return Reject(actor, item, "stale-selection");
            Entity second = null;
            int secondCapacity = 0;
            if (units == 1)
            {
                second = WorldResourceActions.ExactCarried(actor, f[15]);
                if (second == null || second == item
                    || !Source(actor, second, zone, out int supply, out secondCapacity, out _) || supply != 1
                    || SecondQuote(second, secondCapacity) != f[16])
                    return Reject(actor, item, "second-vessel-changed");
            }
            if (!tx.TryClaimAction(actor) || !tx.TryClaim(actor, actor, command) || !tx.TryClaim(item, actor, command)
                || second != null && !tx.TryClaim(second, actor, command)
                || !tx.TryClaim(target, actor, command)) return Reject(actor, item, "in-progress");

            var pack = actor.GetPart<InventoryPart>();
            var status = target.GetPart<StatusEffectsPart>();
            var oldWet = target.GetEffect<WetEffect>(); WetEffect appliedWet = oldWet;
            float oldMoisture = oldWet?.Moisture ?? 0; int oldWetDuration = oldWet?.Duration ?? 0, appliedDuration = 0;
            float addedMoisture = 0; bool stagedWet = false;
            var firstPaid = Debit(actor, item, units, cap, second == null ? WaterCost : 1, tx);
            var secondPaid = second == null ? null : Debit(actor, second, 1, secondCapacity, 1, tx);
            bool OwnsEffect(Effect effect) => effect?.Owner == target && status.ParentEntity == target
                && target.GetPart<StatusEffectsPart>() == status && target.Parts.Count(p => p is StatusEffectsPart) == 1
                && status.GetAllEffects().Count(e => ReferenceEquals(e, effect)) == 1;
            bool Current(bool requireWet)
            {
                return WorldResourceActions.ActorCurrent(actor, zone) && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
                    && zone.GetEntityCell(actor) == origin && actor.GetPart<InventoryPart>() == pack
                    && firstPaid() && (secondPaid == null || secondPaid())
                    && WorldResourceActions.ExactGround(zone, f[8]) == target && zone.GetEntityCell(target) == at
                    && Recipient(actor, target, zone, out var current) && current.Amount == amount && current.Quote == exposure.Quote
                    && (!requireWet || target.GetEffect<WetEffect>() == appliedWet && appliedWet.Owner == target
                        && appliedWet.Moisture == 1f && appliedWet.Duration == appliedDuration && appliedDuration != 0);
            }
            if (!Current(false)) return Reject(actor, item, "payment-changed");
            var incoming = new WetEffect(1);
            tx.Do(null, () => {
                if (!stagedWet) return;
                if (!OwnsEffect(oldWet ?? incoming))
                { Diag.Record("event", "AcidRinseUndoWetOwnerChanged", actor, target); return; }
                if (oldWet == null) status.RemoveAddedEffectForInventoryUndo(incoming);
                else
                {
                    // Keep independent evaporation/additions; remove only our added moisture.
                    if (WorldResourceActions.Finite(oldWet.Moisture)) oldWet.Moisture = Math.Max(0, oldWet.Moisture - addedMoisture);
                    if (oldWet.Duration == appliedDuration) oldWet.Duration = oldWetDuration;
                }
            });
            // An already saturated active Wet needs no redundant effect application.
            if (oldWet == null || oldMoisture < 1f || oldWetDuration == 0)
            {
                if (!status.ApplyEffectWithReceipt(incoming, actor, zone,
                    () => {
                        if (!Current(false) || target.GetEffect<WetEffect>() != oldWet
                            || oldWet != null && (oldWet.Moisture != oldMoisture || oldWet.Duration != oldWetDuration))
                            throw new InvalidOperationException("The rinse recipient changed before wetness was applied.");
                    },
                    () => { stagedWet = true; if (oldWet != null) addedMoisture = Math.Max(0, oldWet.Moisture - oldMoisture); }, tx.AfterCommit))
                    return Reject(actor, item, "wetness-refused");
            }
            appliedWet = target.GetEffect<WetEffect>();
            if (appliedWet != (oldWet ?? incoming) || appliedWet?.Owner != target || !WorldResourceActions.Finite(appliedWet.Moisture)
                || appliedWet.Moisture != 1f) return Reject(actor, item, "wetness-changed");
            if (appliedWet.Duration == 0) appliedWet.Duration = Effect.DURATION_INDEFINITE;
            appliedDuration = appliedWet.Duration;
            if (!Current(true)) return Reject(actor, item, "changed-during-rinse");
            tx.BeforeCommit(() => Current(true));
            string afterWash = exposure.Direct != null && amount > 0 && amount <= MaximumAmount
                ? new Exposure(status, null, exposure.Direct).Quote : exposure.Quote;
            bool cleaned = false, stopped = false;
            int removed = 0;
            tx.AfterCommit(() => {
                // Earlier committed observers may have moved or replaced either effect.
                if (!ReadExposure(target, out var current) || current.Amount != amount || current.Quote != exposure.Quote)
                {
                    Diag.Record("event", "AcidRinseCommittedCoatChanged", actor, target, new { water = WaterCost });
                    MessageLog.Add("The rinse water was spent, but the acid changed before it could be removed.");
                    return;
                }
                if (exposure.Coat != null)
                {
                    removed = Math.Min(amount, MaximumAmount);
                    exposure.Coat.Amount -= removed;
                    if (exposure.Coat.Amount == 0) status.RemoveEffect(exposure.Coat);
                }
                // Removing a coat fires callbacks too. Do not follow a moved
                // effect or remove fresh corrosion acquired during the rinse.
                if (exposure.Direct != null && ReadExposure(target, out var remaining)
                    && remaining.Amount == amount - removed
                    && remaining.Quote == afterWash)
                    stopped = status.RemoveEffect(exposure.Direct);
                cleaned = true;
            });
            tx.AfterCommit(() => { if (cleaned) ZoneRenderHooks.MarkCellDirty(at.X, at.Y, "AcidRinsed"); });
            tx.AfterCommit(() => { if (cleaned) Diag.Record("event", "AcidRinsed", actor, target,
                new { removed, remaining = amount - removed, stopped, water = WaterCost }); });
            tx.AfterCommit(() => {
                if (!cleaned) return;
                string who = target == actor ? "yourself" : target.GetDisplayName();
                string result = removed > 0 ? $"You rinse {removed} acid from {who}." : $"You rinse {who}.";
                if (exposure.Direct != null) result += stopped ? " Corrosion stopped." : " The corrosion changed during the rinse.";
                if (amount > removed) result += $" {amount - removed} acid remains.";
                MessageLog.Add(result + (target == actor ? " You are wet." : " They are wet."));
            });
            return true;
        }

        static bool Source(Entity actor, Entity item, Zone zone, out int units, out int cap, out Part vessel)
        {
            units = cap = 0; vessel = null;
            if (!WorldResourceActions.ActorCurrent(actor, zone) || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || !WaterTransferActions.Vessel(actor, item, out units, out cap) || units == 0
                || string.IsNullOrEmpty(item.ID) || WorldResourceActions.ExactCarried(actor, Escape(item.ID)) != item) return false;
            vessel = Holder(item);
            return vessel != null && item.Parts.Count(p => p is WaterskinPart || p is LiquidVesselPart) == 1;
        }
        static bool Recipient(Entity actor, Entity target, Zone zone, out Exposure exposure)
        {
            exposure = default;
            if (!WorldResourceActions.Nearby(actor, target, zone) || !target.HasTag("Creature") || CombatSystem.IsDeathHandled(target)
                || target.GetStatValue("Hitpoints", 0) <= 0
                || string.IsNullOrEmpty(target.ID) || WorldResourceActions.ExactGround(zone, Escape(target.ID)) != target
                || target != actor && (target.GetPart<RenderPart>()?.Visible != true
                    || !zone.GetOccupiedCells(target).Any(c => c.IsVisible && SpatialQuery.DistanceToCell(zone, actor, c.X, c.Y) <= 1))) return false;
            if (target != actor && (!BrainPart.ArePartyAligned(actor, target)
                || target.GetPart<BrainPart>()?.IsPersonallyHostileTo(actor) == true || actor.GetPart<BrainPart>()?.IsPersonallyHostileTo(target) == true)) return false;
            var status = target.GetPart<StatusEffectsPart>(); if (status?.ParentEntity != target) return false;
            var wets = status.GetAllEffects().OfType<WetEffect>().ToArray();
            if (wets.Length > 1 || wets.Length == 1 && (wets[0].GetType() != typeof(WetEffect) || wets[0].Owner != target
                || !WorldResourceActions.Finite(wets[0].Moisture) || wets[0].Moisture < 0 || wets[0].Moisture > 1)) return false;
            return ReadExposure(target, out exposure);
        }
        // A hint can explain the remedy without claiming enough water is in the pack.
        internal static bool HasRinsableAcid(Entity target) => target != null && ReadExposure(target, out _);

        static bool ReadExposure(Entity target, out Exposure exposure)
        {
            exposure = default;
            var status = target.GetPart<StatusEffectsPart>();
            if (status?.ParentEntity != target || target.Parts.Count(p => p is StatusEffectsPart) != 1) return false;
            LiquidCoveredEffect coat = null;
            AcidicEffect direct = null;
            foreach (var effect in status.GetAllEffects())
            {
                if (effect is LiquidCoveredEffect liquid)
                {
                    if (coat != null || liquid.GetType() != typeof(LiquidCoveredEffect) || liquid.Owner != target) return false;
                    coat = liquid;
                }
                if (effect is AcidicEffect acid)
                {
                    if (direct != null || acid.GetType() != typeof(AcidicEffect) || acid.Owner != target
                        || (acid.Duration <= 0 && acid.Duration != Effect.DURATION_INDEFINITE)
                        || !(acid.Corrosion > 0 && acid.Corrosion <= 1)) return false;
                    direct = acid;
                }
            }
            if (coat?.LiquidId != "acid") coat = null;
            if (coat == null && direct == null || coat != null && (coat.Amount <= 0 || coat.Duration == 0)) return false;
            exposure = new Exposure(status, coat, direct);
            return true;
        }
        static string Context(Entity actor, Entity item, Part vessel, Entity target, Zone zone)
            => Identity(zone) + ":" + Identity(actor) + ":" + Identity(item) + ":" + Identity(vessel) + ":" + Identity(target);
        static string Escape(string s) => Uri.EscapeDataString(s ?? "");
        static string N(int n) => n.ToString(CultureInfo.InvariantCulture);
        static bool Number(string s, out int n) => int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out n) && n >= 0;
        static bool Reject(Entity actor, Entity item, string reason)
        { Diag.Record("event", "AcidRinseRejected", actor, item, new { reason }); return false; }
    }
}
