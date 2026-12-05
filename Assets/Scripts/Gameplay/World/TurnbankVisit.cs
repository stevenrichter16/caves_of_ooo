using System;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    internal static class TurnbankVisit
    {
        private const string Memory = "TurnbankVisit.NoticeRead.v1";
        private const string Inscription = "Turnbank wayhouse.";

        internal static bool HasWitnessed(Entity player, string worldKey, string zoneID)
            => player != null && SpreadDiscoveryNotes.ValidWorldKey(worldKey)
                && SpreadDiscoveryNotes.CanonicalSurface(zoneID)
                && player.GetProperty(Memory) == worldKey + "|" + zoneID;

        // Call only when an explicit world reader publishes the notice to its reader.
        internal static void RememberReading(Entity player, Entity sign, Zone zone, Cell cell, string shownText)
        {
            if (sign?.BlueprintName != "Signpost" || sign.GetProperty(SpreadWayhouseBuilder.RoleKey) != "notice"
                || sign.GetPart<ExaminablePart>()?.Text?.StartsWith(Inscription, StringComparison.Ordinal) != true
                || shownText == null || shownText.IndexOf(Inscription, StringComparison.Ordinal) < 0) return;

            var manager = WorldLocationContext.For(zone);
            string worldKey = manager?.Exploration?.WorldKey;
            if (!SpreadDiscoveryNotes.ValidWorldKey(worldKey)
                || player == null || player != StoryletPart.LocalPlayer || !player.HasTag("Player")
                || player.GetStatValue("Hitpoints", 0) <= 0 || CombatSystem.IsDeathHandled(player) || player.SpatialZone != zone
                || zone.GetEntityCell(player)?.Objects.Contains(player) != true
                || cell == null || !cell.Explored || !cell.IsVisible || cell.ParentZone != zone
                || sign.SpatialZone != zone || zone.GetEntityCell(sign) != cell || !cell.Objects.Contains(sign)
                || sign.GetPart<RenderPart>()?.Visible != true) return;

            // Version-one wayhouses already stored their anchor and notice four cells apart.
            // Only the sign at that station can identify this place, even in an older save.
            foreach (var owner in cell.Objects)
                if (owner != sign && owner.GetProperty(SpreadWayhouseBuilder.RoleKey) == "notice") return;
            if (AnchorAt(zone, cell.X, cell.Y - 4) != null)
                player.Properties[Memory] = worldKey + "|" + zone.ZoneID;
        }

        internal static Entity AnchorAt(Zone zone, int x, int y)
        {
            var manager = WorldLocationContext.For(zone);
            if (manager == null || manager.ActiveZone != zone
                || manager.Wayhouse?.Retain(manager, zone.ZoneID) != true) return null;
            var origin = zone.GetCell(x, y);
            if (origin == null) return null;
            Entity match = null;
            foreach (var anchor in origin.Objects)
            {
                if (anchor.BlueprintName == "SpreadWayhouseState" && anchor.SpatialZone == zone
                    && zone.GetEntityCell(anchor) == origin
                    && anchor.GetProperty(SpreadWayhouseBuilder.RoleKey) == "anchor"
                    && anchor.GetIntProperty("SpreadWayhouse.Version") == 1
                    && anchor.GetIntProperty("SpreadWayhouse.X", -1) == origin.X
                    && anchor.GetIntProperty("SpreadWayhouse.Y", -1) == origin.Y)
                {
                    if (match != null) return null;
                    match = anchor;
                }
            }
            return match;
        }
    }
}
