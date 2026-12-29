using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using CavesOfOoo.Core.Inventory;
namespace CavesOfOoo.Core
{
    internal static class WaterTransferActions
    {
        const string Prefix = "TransferWater|";
        // Quotes live only as long as a menu. A replacement part with the same saved ID is a new choice.
        sealed class Token { internal readonly string Value = Guid.NewGuid().ToString("N"); }
        static readonly ConditionalWeakTable<object, Token> Tokens = new ConditionalWeakTable<object, Token>();
        internal static string Identity(object value) => Tokens.GetValue(value, _ => new Token()).Value;

        static string Stamp(Entity item, int units, int capacity)
        {
            var vessel = (Part)item.GetPart<WaterskinPart>() ?? item.GetPart<LiquidVesselPart>();
            return FormattableString.Invariant($"{Identity(item)}:{Identity(vessel)}:{Uri.EscapeDataString(item.ID)}:{units}:{capacity}");
        }
        static string TransferQuote(Entity actor, Zone zone, string from, Entity target, int units, int capacity)
            => Prefix + Identity(actor) + "|" + Identity(zone) + "|" + from + "|" + Stamp(target, units, capacity)
                + "|" + Uri.EscapeDataString(target.ID);

        internal static bool IsCommand(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true;
        internal static bool Vessel(Entity actor, Entity owner, out int units, out int capacity)
        {
            units = capacity = 0; if (!WorldResourceActions.Carried(actor, owner)) return false;
            return WaterLevel(owner, out units, out capacity);
        }

        // Custody belongs to the caller. A stored source follows exactly the
        // same water-only, capacity and empty-vessel rules as a carried one.
        internal static bool WaterLevel(Entity owner, out int units, out int capacity)
        {
            units = capacity = 0;
            var skin = owner.GetPart<WaterskinPart>(); var liquid = owner.GetPart<LiquidVesselPart>();
            if ((skin == null) == (liquid == null)) return false;
            if (skin != null) { if (skin.ParentEntity != owner) return false; units = skin.Charges; capacity = skin.Capacity; }
            else { if (liquid.ParentEntity != owner || (liquid.Volume == 0 ? liquid.LiquidId != "" : liquid.LiquidId != "water")) return false; units = liquid.Volume; capacity = liquid.Capacity; }
            return capacity > 0 && units >= 0 && units <= capacity;
        }
        internal static void SetUnits(Entity owner, int units)
        {
            var skin = owner.GetPart<WaterskinPart>(); if (skin != null) skin.Charges = units;
            else { var liquid = owner.GetPart<LiquidVesselPart>(); liquid.Volume = units; liquid.LiquidId = units == 0 ? "" : "water"; }
        }
        // Name only the vessels in the choice. Keep labels, and number otherwise identical receivers.
        internal static IEnumerable<(Entity Vessel, int Initial, int Capacity, string Name, int Number)> NameVessels(
            IEnumerable<(Entity Vessel, int Initial, int Capacity)> vessels)
        {
            var candidates = vessels.Select(v => (v.Vessel, v.Initial, v.Capacity,
                Name: StorageLabels.WithMark(v.Vessel, InventoryPart.GetUnitDisplayName(v.Vessel))));
            // The world menu collapses rows with identical titles. Preserve an exact choice for every receiver.
            foreach (var sameTitle in candidates.GroupBy(candidate => (candidate.Name, candidate.Initial, candidate.Capacity)))
            {
                int number = 0;
                bool repeated = sameTitle.Count() > 1;
                foreach (var candidate in sameTitle)
                {
                    string name = repeated
                        ? StorageLabels.WithMark(candidate.Vessel, InventoryPart.GetUnitDisplayName(candidate.Vessel) + " " + ++number)
                        : candidate.Name;
                    yield return (candidate.Vessel, candidate.Initial, candidate.Capacity, name, number);
                }
            }
        }

        internal static void AddActions(Entity actor, Entity source, Zone zone, InventoryActionList actions)
        {
            if (actions == null || !WorldResourceActions.ActorCurrent(actor, zone) || !Vessel(actor, source, out int amount, out int sourceCapacity) || amount == 0) return;
            var receivers = new List<(Entity, int, int)>();
            foreach (var other in actor.GetPart<InventoryPart>().Objects)
                if (other != source && Vessel(actor, other, out int filled, out int capacity) && filled < capacity)
                    receivers.Add((other, filled, capacity));

            if (receivers.Count == 0) return;
            string from = Stamp(source, amount, sourceCapacity);
            foreach (var receiver in NameVessels(receivers))
            {
                int before = receiver.Initial, cap = receiver.Capacity;
                int move = Math.Min(amount, cap - before);
                actions.AddActionWithHint("TransferWater", $"transfer water to {receiver.Name} ({before}/{cap} to {before + move}/{cap})",
                    TransferQuote(actor, zone, from, receiver.Vessel, before, cap),
                    $"Move {move} water. This vessel will have {amount - move} left.", priority: before > 0 ? 18 : 17);
            }
        }
        internal static bool TryAct(Entity actor, Entity source, Zone zone, string command, InventoryTransaction tx)
        {
            if (!IsCommand(command)) return false;
            if (!WorldResourceActions.ActorCurrent(actor, zone)) return WorldResourceActions.Reject(actor, source, command, "invalid_actor_context");
            // Immediate engine callers can still transfer by exact ID. Player menus always supply the full quote.
            var fields = command.Split('|');
            if (fields.Length != 2 && fields.Length != 6) return WorldResourceActions.Reject(actor, source, command, "malformed_selection");
            var target = WorldResourceActions.ExactCarried(actor, fields[fields.Length - 1]);
            if (source == target || !Vessel(actor, source, out int from, out int sourceCapacity) || !Vessel(actor, target, out int to, out int cap) || from == 0 || to == cap) return WorldResourceActions.Reject(actor, target, command, "invalid_or_unavailable_vessels");
            if (fields.Length == 6 && command != TransferQuote(actor, zone, Stamp(source, from, sourceCapacity), target, to, cap))
                return WorldResourceActions.Reject(actor, source, command, "changed_water_transfer");
            bool own = tx == null; tx ??= new InventoryTransaction();
            try
            {
                if (!tx.TryClaim(actor, actor, command) || !tx.TryClaim(source, actor, command) || !tx.TryClaim(target, actor, command)) return false;
                int amount = Math.Min(from, cap - to);
                tx.Do(() => { SetUnits(source, from - amount); SetUnits(target, to + amount); }, () => { SetUnits(source, from); SetUnits(target, to); });
                Part sourcePart=(Part)source.GetPart<WaterskinPart>()??source.GetPart<LiquidVesselPart>();
                Part targetPart=(Part)target.GetPart<WaterskinPart>()??target.GetPart<LiquidVesselPart>();
                var audio=WorldAudioUtility.Take(actor,source,zone,WorldAudioCue.WaterPour,target,true,
                    ()=>sourcePart?.ParentEntity==source&&((Part)source.GetPart<WaterskinPart>()??source.GetPart<LiquidVesselPart>())==sourcePart
                        &&targetPart?.ParentEntity==target&&((Part)target.GetPart<WaterskinPart>()??target.GetPart<LiquidVesselPart>())==targetPart
                        &&Vessel(actor,source,out int currentFrom,out int currentSourceCap)&&currentFrom==from-amount&&currentSourceCap==sourceCapacity
                        &&Vessel(actor,target,out int currentTo,out int currentCap)&&currentTo==to+amount&&currentCap==cap);
                tx.AfterCommit(()=>audio?.Publish());
                tx.AfterCommit(() => MessageLog.Add("You transfer " + amount + " water to " + target.GetDisplayName() + "."));
                if (own) tx.Commit(); return true;
            }
            finally { if (own) tx.Rollback(); }
        }
    }
}
