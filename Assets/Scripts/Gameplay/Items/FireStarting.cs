using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Lighting what is beside you from the interact (C) menu of the thing you are lighting, without opening the pack. A cell offers a "light it" row when one point of heat there would
    /// ignite a visible combustible coating (<see cref="TileReactionSystem.HeatWouldIgnite"/>), you are next to it, and you carry a way to light it.
    /// Each row names the exact carried item that performs it (<see cref="InventoryAction.Via"/>).
    /// Fires and torches already light from their own menus through <see cref="IgnitionSources"/>; this is the same idea for a tile that has no object to hang a row on.
    /// </summary>
    internal static class FireStarting
    {
        internal const string SurfaceHint = "Lights the coating. Expect embers and smoke. Fire can spread.";

        /// <summary>A visible cell beside the actor (not their own) where a spark would light something.</summary>
        internal static bool Ignitable(Entity actor, Zone zone, int x, int y)
        {
            var target = zone?.GetCell(x, y);
            if (actor == null || !RouteWorkMenu.Visible(target) || target.ParentZone != zone) return false;
            var origin = zone.GetEntityCell(actor);
            if (origin == null) return false;
            return Math.Abs((long)x - origin.X) <= 1 && Math.Abs((long)y - origin.Y) <= 1 && !(x == origin.X && y == origin.Y) && TileReactionSystem.HeatWouldIgnite(zone, x, y);
        }

        internal static string CellCommand(string prefix, Zone zone, Cell origin, int x, int y, Entity tool)
            => prefix + Uri.EscapeDataString(zone.ZoneID ?? "") + "|" + N(origin.X) + "|" + N(origin.Y) + "|" + N(x) + "|" + N(y) + "|" + tool.ID;

        internal static bool ParseCell(string command, out string zoneId, out int ox, out int oy, out int x, out int y, out string toolId)
        {
            zoneId = null; toolId = null; ox = oy = x = y = 0;
            string[] f = command.Split('|');
            if (f.Length != 7 || !Int(f[2], out ox) || !Int(f[3], out oy) || !Int(f[4], out x) || !Int(f[5], out y)) return false;
            zoneId = Uri.UnescapeDataString(f[1]); toolId = f[6]; return true;
        }

        static string N(int value) => value.ToString(CultureInfo.InvariantCulture);
        static bool Int(string text, out int value) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);

        internal static bool TorchAccessible(Entity actor, Entity torch)
            => WorldResourceActions.Carried(actor, torch) || EquipmentUtilityActions.Equipped(actor, torch, "Hand");

        static bool HasUsableFlame(Entity torch)
            => torch?.GetPart<TorchLightPart>()?.ControlledFlameActive == true
                && !torch.HasEffect<BrokenEffect>()
                && !(torch.GetEffect<WetEffect>() is WetEffect wet && !WorldResourceActions.Finite(wet.Moisture));

        internal static bool UsableTorch(Entity actor, Entity torch)
            => HasUsableFlame(torch) && TorchAccessible(actor, torch);

        // Passing a flame leaves the source untouched. Spending fuel or changing a
        // light still requires a single torch through TorchAccessible.
        internal static bool CanLendFlame(Entity actor, Entity torch)
        {
            if (!HasUsableFlame(torch) || LocalPorterReservationPart.Blocks(torch)) return false;
            var stack = torch.GetPart<StackerPart>();
            return (stack == null || stack.StackCount <= stack.MaxStack)
                && (WorldResourceActions.Carried(actor, torch, single: false)
                    || EquipmentUtilityActions.Equipped(actor, torch, "Hand"));
        }

        /// <summary>Prefer a hand-held torch, then an accessible torch in the pack.</summary>
        internal static Entity LitTorch(Entity actor, Entity exclude = null)
        {
            var pack = actor?.GetPart<InventoryPart>(); if (pack == null) return null;
            return pack.EquippedItems.Values.Concat(pack.Objects).FirstOrDefault(item => item != exclude && CanLendFlame(actor, item));
        }

        /// <summary>Queues the spark: heat goes into the cell through the routine every fire ability uses, once, after the action commits (tile heat cannot be undone).</summary>
        internal static void QueueIgnite(Entity actor, Zone zone, int x, int y, InventoryTransaction tx, Entity tool, string message, string source, string diagKind, Func<object> payload)
        {
            tx.AfterCommit(() =>
            {
                MessageLog.Add(message);
                ZoneTileStateSystem.ApplyFireToTile(zone, x, y, actor, source);
                ZoneTileStateSystem.ResolveAfterAbility(zone, actor);
                Diag.Record("event", diagKind, actor, tool, payload());
            });
        }

        /// <summary>Warn about a visible camp kit beside the cell.</summary>
        internal static string Warning(Zone zone, Cell cell)
        {
            for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++)
            {
                var around = zone.GetCell(cell.X + dx, cell.Y + dy); if (around == null) continue;
                foreach (var e in around.Objects)
                    if (e?.HasPart<PackableFixturePart>() == true
                        && WorldResourceActions.DisclosedGroundOccupant(e, zone, around))
                        return " - next to the " + e.GetDisplayName();
            }
            return "";
        }

        /// <summary>The menu's own target would burn, and the actor carries a flame that
        /// could be put to it, but not as it is now: list the attempt with the reason
        /// instead of leaving it out (Docs/SYSTEMIC-DEPTH.md §S16).</summary>
        internal static void AddRefusal(List<InventoryAction> rows, Entity target, Cell cell, Entity actor)
        {
            var zone = cell?.ParentZone;
            if (rows == null || target == null || target == actor || zone == null || !EquipmentUtilityActions.ActorReady(actor, zone)
                || rows.Any(row => row.Group == ToolGroups.Ignite)
                || MaterialFieldActions.KindleRefusal(target) is not string why
                || !MaterialFieldActions.Touchable(actor, target, zone)) return;
            var pack = actor.GetPart<InventoryPart>();
            if (pack == null || !pack.EquippedItems.Values.Concat(pack.Objects).Any(item => EquipmentUtilityActions.TorchReady(actor, item)
                    || item?.BlueprintName == "FireMoss" && WorldResourceActions.Carried(actor, item, false))) return;
            rows.Add(new InventoryAction("WontLight", "set " + target.GetDisplayName() + " ablaze", InventoryAction.DisabledCommandPrefix + "wont-light", '\0', 0)
                { DisabledCode = "wont-light", DisabledReason = why });
        }

        /// <summary>Adds the "light it" row for <paramref name="cell"/> to a world menu's rows.</summary>
        internal static void AddCellRows(List<InventoryAction> rows, Cell cell, Entity actor)
        {
            var zone = cell?.ParentZone;
            if (rows == null || zone == null || zone.GetCell(cell.X, cell.Y) != cell
                || !WorldResourceActions.ActorCurrent(actor, zone) || !Ignitable(actor, zone, cell.X, cell.Y)) return;
            var origin = zone.GetEntityCell(actor);
            string warning = Warning(zone, cell);
            Entity unusableStriker = null;
            bool offered = false;
            var pack = actor.GetPart<InventoryPart>();
            if (pack == null || !EquipmentUtilityActions.ActorReady(actor, zone)) return;
            foreach (var item in pack.EquippedItems.Values.Concat(pack.Objects).Distinct())
            {
                string command, aside;
                if (EquipmentUtilityActions.TorchReady(actor, item))
                {
                    command = EquipmentUtilityActions.TorchCommand(actor, item, zone, cell.X, cell.Y);
                    aside = "Ground coating · 1 fuel";
                }
                else if (item?.GetPart<FlintStrikerPart>() != null && WorldResourceActions.Carried(actor, item, false))
                {
                    if (!FlintStrikerPart.Usable(actor, item)) { unusableStriker ??= item; continue; }
                    command = FlintStrikerPart.SparkCommand(zone, origin, cell.X, cell.Y, item);
                    aside = "Ground coating · 1 strike";
                }
                else continue;
                string cost = item.HasPart<TorchLightPart>() ? " · 1 fuel" : "";
                rows.Add(new InventoryAction("LightCell", "light the surface with " + IgnitionSources.Label(item) + cost + warning, command, '\0', 40)
                    { Time = ActionTime.OneAction, Via = item, Group = ToolGroups.Ignite, WorldMenuItemAside = aside, Hint = SurfaceHint });
                offered = true;
            }
            if (!offered && unusableStriker != null)
                rows.Add(new InventoryAction("LightCell", "light it with the flint striker", InventoryAction.DisabledCommandPrefix + "striker_unusable", '\0', 40)
                { DisabledCode = "striker_unusable", DisabledReason = unusableStriker.GetPart<FlintStrikerPart>().Strikes <= 0 ? "The flint is worn smooth." : "The flint will not spark while it is wet or frozen." });
        }
    }
}
