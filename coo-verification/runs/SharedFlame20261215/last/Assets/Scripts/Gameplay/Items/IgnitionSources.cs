using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CavesOfOoo.Core
{
    internal static class IgnitionSources
    {
        internal static IEnumerable<Entity> Choices(Entity actor, Zone zone, Entity exclude)
        {
            if (!WorldResourceActions.ActorCurrent(actor, zone)) yield break;
            foreach (var flame in GroundFiresBeside(actor, zone, exclude))
                yield return flame;
            var pack = actor.GetPart<InventoryPart>();
            if (pack == null) yield break;
            foreach (var item in pack.EquippedItems.Values.Concat(pack.Objects).Distinct())
                if (item != exclude && (FireStarting.CanLendFlame(actor, item) || FlintStrikerPart.Usable(actor, item)))
                    yield return item;
        }

        internal static string Label(Entity source)
        {
            string name = source.GetDisplayName();
            if (source.GetPart<FlintStrikerPart>() is { } striker)
                return name + " (1 strike, " + striker.Strikes + " left)";
            if (source.SpatialZone != null) return name + " (nearby)";
            if (source.GetPart<TorchLightPart>() != null && source.GetPart<FuelPart>() is { } fuel)
                return name + (source.GetPart<PhysicsPart>()?.Equipped == null ? " (pack, " : " (in hand, ")
                    + fuel.FuelMass.ToString("0.##", CultureInfo.InvariantCulture) + " fuel left)";
            return name;
        }

        internal static Entity Find(Entity actor, Zone zone, Entity exclude)
        {
            if (!WorldResourceActions.ActorCurrent(actor, zone)) return null;
            var groundFire = GroundFiresBeside(actor, zone, exclude).FirstOrDefault();
            if (groundFire != null) return groundFire;
            var pack = actor.GetPart<InventoryPart>(); if (pack == null) return null;
            var torch = FireStarting.LitTorch(actor, exclude);
            if (torch != null) return torch;
            // No flame in reach: a carried flint striker can make one. Real fires always win above, so a strike is never spent while a fire burns beside the actor. The most worn
            // usable striker is spent first (ties by ID), so a pack of them is used up in a stable order.
            Entity striker = null; int least = int.MaxValue;
            foreach (var item in pack.Objects)
            {
                if (item == exclude || !FlintStrikerPart.Usable(actor, item)) continue;
                int strikes = item.GetPart<FlintStrikerPart>().Strikes;
                if (strikes < least || (strikes == least && striker != null && string.CompareOrdinal(item.ID, striker.ID) < 0)) { striker = item; least = strikes; }
            }
            return striker;
        }

        /// <summary>
        /// Pays for the ignition source <see cref="Find"/> returned, inside the caller's transaction after the caller has claimed it. A burning fire costs nothing; a flint striker
        /// spends one strike, undone with the transaction. False means the source can no longer ignite and the caller must refuse.
        /// </summary>
        internal static bool Consume(Entity actor, Entity source, CavesOfOoo.Core.Inventory.InventoryTransaction tx, string use)
        {
            var striker = source?.GetPart<FlintStrikerPart>();
            if (striker != null) return striker.Spend(actor, tx, use);
            if (source?.SpatialZone is Zone sourceZone)
            {
                var sourceCell = sourceZone.GetEntityCell(source);
                var actorCell = sourceZone.GetEntityCell(actor);
                bool Current() => actorCell != null && sourceZone.GetEntityCell(actor) == actorCell
                    && WorldResourceActions.DisclosedGroundOccupant(source, sourceZone, sourceCell)
                    && sourceZone.GetEntityCell(source) == sourceCell && SpatialQuery.Distance(sourceZone, actor, source) <= 1
                    && Hot(source);
                if (!Current()) return false;
                tx.BeforeCommit(Current);
                return true;
            }
            if (!FireStarting.CanLendFlame(actor, source)) return false;
            var zone = actor.SpatialZone;
            var origin = zone?.GetEntityCell(actor);
            string id = source.ID;
            var stack = source.GetPart<StackerPart>();
            int count = stack?.StackCount ?? 1;
            var torch = source.GetPart<TorchLightPart>();
            var light = source.GetPart<LightSourcePart>();
            var fuel = source.GetPart<FuelPart>();
            var thermal = source.GetPart<ThermalPart>();
            tx.BeforeCommit(() => origin != null && zone.GetEntityCell(actor) == origin
                && source.ID == id && source.GetPart<StackerPart>() == stack && (stack?.StackCount ?? 1) == count
                && source.GetPart<TorchLightPart>() == torch && source.GetPart<LightSourcePart>() == light
                && source.GetPart<FuelPart>() == fuel && source.GetPart<ThermalPart>() == thermal
                && FireStarting.CanLendFlame(actor, source));
            return true;
        }

        /// <summary>Every visible burning fire on the ground beside or under the actor.</summary>
        internal static System.Collections.Generic.List<Entity> GroundFiresBeside(Entity actor, Zone zone, Entity exclude)
        {
            var found = new System.Collections.Generic.List<Entity>(); var at = zone == null || actor == null ? null : zone.GetEntityCell(actor);
            if (at == null || !WorldResourceActions.ActorCurrent(actor, zone)) return found;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            {
                var cell = zone.GetCell(at.X + dx, at.Y + dy); if (cell == null) continue;
                foreach (var source in cell.Occupants)
                    if (source != null && source != exclude && !found.Contains(source)
                        && WorldResourceActions.DisclosedGroundOccupant(source, zone, zone.GetEntityCell(source))
                        && SpatialQuery.Distance(zone, actor, source) <= 1 && Hot(source)) found.Add(source);
            }
            return found;
        }

        internal static bool Hot(Entity source)
        {
            var heat = source.GetPart<ThermalPart>(); var fuel = source.GetPart<FuelPart>();
            return heat?.ParentEntity == source && WorldResourceActions.Finite(heat.Temperature) && heat.IsAflame
                && !(source.GetEffect<FrozenEffect>()?.Cold > 0) && !(source.GetEffect<WetEffect>()?.Moisture > 0.35f)
                && (fuel == null || fuel.ParentEntity == source && WorldResourceActions.Finite(fuel.FuelMass) && fuel.FuelMass > 0
                    && WorldResourceActions.Finite(fuel.BurnRate) && fuel.BurnRate > 0)
                && (!source.HasPart<TorchLightPart>() || source.GetPart<LightSourcePart>()?.Enabled == true);
        }
    }
}
