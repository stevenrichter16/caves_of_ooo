using System;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>A traveler can take a flame from an accessible, working oil wick.
    /// The lamp stays installed and the torch keeps its own finite fuel.</summary>
    internal static class PublicLampWicks
    {
        private const string Prefix = "BorrowLampFlame|";
        internal static bool Owns(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true;

        private static bool Available(Entity actor, Entity lamp, Zone zone, Cell cell)
        {
            if (lamp == null || !WorldResourceActions.DisclosedGroundOccupant(lamp, zone, cell)
                || !WorldResourceActions.Nearby(actor, lamp, zone)
                || lamp.GetPart<DestructiblePart>() is { Gone: true } or { HP: <= 0 }
                || lamp.HasEffect<FrozenEffect>() || lamp.GetEffect<WetEffect>()?.Moisture > 0.35f) return false;
            return lamp.GetPart<PlaceConditionLightPart>()?.WickAvailable(actor, zone) == true
                || QuillholdDeskLighting.HasLitWick(lamp, zone, cell);
        }

        internal static void AddActions(Entity actor, Entity torch, InventoryActionList actions)
        {
            var zone = actor?.SpatialZone;
            if (actions == null || !PortableKindling.CanLightFromWick(actor, torch, zone)) return;
            var at = zone.GetEntityCell(actor);
            for (int y = at.Y - 1; y <= at.Y + 1; y++)
                for (int x = at.X - 1; x <= at.X + 1; x++)
                {
                    var cell = zone.GetCell(x, y);
                    if (cell == null) continue;
                    foreach (var lamp in cell.Objects)
                    {
                        if (!Available(actor, lamp, zone, cell)) continue;
                        string command = FireStarting.CellCommand(Prefix, zone, at, x, y, torch)
                            + "|" + Uri.EscapeDataString(lamp.ID);
                        bool hasOwnMenu = lamp.HasPart<PlaceConditionLightPart>();
                        string name = hasOwnMenu ? lamp.GetDisplayName() : "desk lamp";
                        string light = TorchLightPart.LightName(torch);
                        var row = actions.AddActionWithHint("LightTorchAtWick", $"light {light} from the {name}", command,
                            "The lamp stays lit. The item uses its own fuel.", '\0', 25, false, ActionTime.OneAction);
                        if (!hasOwnMenu) row.AtEntity(zone, lamp);
                    }
                }
        }

        internal static bool LightTorch(Entity actor, Entity torch, Zone zone, string command, InventoryTransaction tx)
        {
            if (zone == null || tx == null || !Owns(command)) return false;
            int split = command.LastIndexOf('|');
            if (split <= Prefix.Length || !FireStarting.ParseCell(command.Substring(0, split), out string zoneId,
                out int ox, out int oy, out int x, out int y, out string torchId)
                || zoneId != zone.ZoneID || torchId != torch?.ID) return false;
            string lampId = command.Substring(split + 1);
            var cell = zone.GetCell(x, y);
            var lamp = WorldResourceActions.ExactGround(zone, lampId);
            var origin = zone.GetCell(ox, oy);
            bool Current() => origin != null && zone.GetEntityCell(actor) == origin
                && cell != null && zone.GetEntityCell(lamp) == cell && WorldResourceActions.ExactGround(zone, lampId) == lamp
                && Available(actor, lamp, zone, cell);
            return lamp != null && Current() && PortableKindling.LightFromWick(actor, torch, zone, lamp, command, tx, Current);
        }
    }
}
