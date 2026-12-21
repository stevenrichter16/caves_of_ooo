using System;

namespace CavesOfOoo.Core
{
    public static class SettlementRuntime
    {
        public static Zone ActiveZone { get; set; }
        public static Action ZoneDirtyCallback { get; set; }

        // Recruited villagers keep their original settlement. They cannot speak for
        // it from the road or take over another town's work. Detached dialogue
        // still resolves the speaker's own settlement when neither actor is placed.
        internal static string SpeakerSettlement(Entity speaker, Zone zone)
        {
            string home = speaker?.GetProperty("SettlementId");
            if (string.IsNullOrEmpty(home) || speaker.SpatialZone != zone
                || (zone != null && zone.ZoneID != home)
                || speaker.GetStatValue("Hitpoints", 1) <= 0 || CombatSystem.IsDeathHandled(speaker)) return null;
            return home;
        }

        public static void MarkZoneDirty()
        {
            ZoneDirtyCallback?.Invoke();
        }

        internal static void ReconcileActiveStructurePatches(Zone zone, TurnManager clock)
        {
            if (zone == null || clock == null || clock != TurnManager.Active) return;
            var manager = WorldLocationContext.For(zone);
            if (manager?.ActiveZone == zone && manager.SettlementManager.AdvanceActiveStructureWork(zone.ZoneID, clock.TickCount))
                MarkZoneDirty();
        }

        public static void Reset()
        {
            ActiveZone = null;
            ZoneDirtyCallback = null;
        }
    }
}
