using System;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Spend just the cooling dose from one carried vessel. No ground
    /// transfer occurs here. Ordinary one/all pours also use FireDouse.</summary>
    internal static class HearthDousing
    {
        const string Prefix = "CoolFire|";
        internal static bool IsCommand(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true;

        readonly struct Supply
        {
            internal readonly Part Part;
            internal readonly string Liquid;
            internal readonly int Units, Capacity;

            internal Supply(Part part, string liquid, int units, int capacity)
            {
                Part = part; Liquid = liquid; Units = units; Capacity = capacity;
            }

            internal void Set(int amount)
            {
                if (Part is WaterskinPart skin) skin.Charges = amount;
                else if (Part is LiquidVesselPart flask)
                {
                    flask.Volume = amount;
                    flask.LiquidId = amount == 0 ? "" : Liquid;
                }
            }
        }

        static bool Read(Entity actor, Entity vessel, Zone zone, out Supply supply)
        {
            supply = default;
            if (!WorldResourceActions.ActorCurrent(actor, zone) || vessel == null
                || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || LocalPorterReservationPart.Blocks(vessel) || ConcernItems.IsConsignment(vessel)
                || MaterialProcessService.IsProtected(vessel) || ContainedLiquidSourcePart.IsRecoveryCustodyProtected(vessel))
                return false;
            if (vessel.HasPart<WaterskinPart>())
            {
                if (vessel.HasPart<LiquidVesselPart>() || !WaterVesselService.RecipientCurrent(actor, vessel, zone, out var skin)
                    || vessel.Parts.OfType<WaterskinPart>().Count() != 1) return false;
                supply = new Supply(skin, "water", skin.Charges, skin.Capacity);
            }
            else if (LiquidTransferActions.Vessel(actor, vessel, out var flask))
                supply = new Supply(flask, flask.LiquidId, flask.Volume, flask.Capacity);
            return supply.Units > 0 && FireDouse.Douses(supply.Liquid);
        }

        static string Command(Zone zone, Cell cell, Supply supply, FireDouse.Quote quote)
            => Prefix + Uri.EscapeDataString(quote.Hearth.ID) + "|" + Uri.EscapeDataString(zone.ZoneID ?? "")
                + "|" + Uri.EscapeDataString(supply.Part.ParentEntity.ID) + "|" + Uri.EscapeDataString(supply.Liquid)
                + FormattableString.Invariant($"|{cell.X}|{cell.Y}|{supply.Units}|{supply.Capacity}|") + Uri.EscapeDataString(quote.Key);

        // A spreading fire is also an emergency target, just like a burning cart.
        // Keep its existing fresh-water action instead of offering two prices for it.
        static bool Emergency(Entity actor, Entity fire, Zone zone, Supply supply)
            => supply.Liquid == "water" && DouseWorldActions.Target(actor, fire, zone);

        internal static void AddActions(Entity actor, Entity vessel, Zone zone, InventoryActionList rows)
        {
            if (rows == null || !Read(actor, vessel, zone, out var supply)) return;
            var origin = zone.GetEntityCell(actor);
            for (int x = origin.X - 1; x <= origin.X + 1; x++)
            for (int y = origin.Y - 1; y <= origin.Y + 1; y++)
            {
                var cell = zone.GetCell(x, y);
                if (cell?.IsVisible != true || !FireDouse.TryDose(zone, cell, supply.Liquid, supply.Units, out var quote, out int needed)
                    || !WorldResourceActions.Nearby(actor, quote.Hearth, zone) || Emergency(actor, quote.Hearth, zone, supply)) continue;
                string liquid = LiquidRegistry.Get(supply.Liquid)?.DisplayName ?? supply.Liquid;
                string verb = quote.PutsOut ? "put out" : "cool";
                string hint = quote.PutsOut
                    ? $"Uses {quote.Used} {liquid} and keeps the fuel. {supply.Units - quote.Used} left in the vessel."
                    : $"Uses all {quote.Used} {liquid}. It takes {needed} to put the fire out immediately.";
                var row = rows.AddActionWithHint("CoolFire", $"{verb} {quote.Hearth.GetDisplayName()} ({quote.Used} {liquid})",
                        Command(zone, cell, supply, quote), hint, '\0', 19, time: ActionTime.OneAction)
                    .AtVisibleEntity(zone, quote.Hearth).InGroup(ToolGroups.CoolFire);
                row.WorldMenuItemAside = $"{verb} · {quote.Used} {liquid}";
            }
        }

        internal static bool TryAct(Entity actor, Entity vessel, Zone zone, string command, InventoryTransaction tx)
        {
            if (tx == null || !IsCommand(command) || !Read(actor, vessel, zone, out var supply)) return false;
            var fields = command.Split('|');
            if (fields.Length != 10) return false;
            var fire = WorldResourceActions.ExactGround(zone, fields[1]);
            if (!WorldResourceActions.Nearby(actor, fire, zone) || Emergency(actor, fire, zone, supply)) return false;
            var cell = zone.GetEntityCell(fire);
            var from = zone.GetEntityCell(actor);
            if (!FireDouse.TryDose(zone, cell, supply.Liquid, supply.Units, out var quote, out _)
                || quote.Hearth != fire || command != Command(zone, cell, supply, quote)
                || !tx.TryClaim(actor, actor, command) || !tx.TryClaim(vessel, actor, command)
                || !tx.TryClaim(fire, actor, command)) return false;

            // No heat, wetness or quantity change before the inventory vetoes finish.
            tx.BeforeCommit(() => zone.GetEntityCell(actor) == from && WorldResourceActions.Nearby(actor, fire, zone)
                && WorldResourceActions.DisclosedGroundOccupant(fire, zone, cell)
                && Read(actor, vessel, zone, out var now) && now.Part == supply.Part
                && now.Liquid == supply.Liquid && now.Units == supply.Units && now.Capacity == supply.Capacity
                && !Emergency(actor, fire, zone, now) && quote.Current() && command == Command(zone, cell, now, quote));
            tx.ApplyAtCommit(() => supply.Set(supply.Units - quote.Used), () => supply.Set(supply.Units));
            tx.AfterCommit(() => quote.Publish(actor));
            return true;
        }
    }
}
