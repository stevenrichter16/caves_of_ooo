using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// In the dark, a light shows whoever holds it (Docs/SYSTEMIC-DEPTH.md §S51). Anyone hunting by eye makes them out from as many more cells away as the light itself reaches, up to
    /// <see cref="Most"/>. Animals see it as well and want no part of it.
    /// </summary>
    internal static class SeenByLight
    {
        internal const int Most = 6;

        internal static bool Dark(Zone zone) => zone.AmbientLevel < Zone.DefaultAmbientLevel || WorldClock.GetBand(WorldClock.CurrentTick) == DayBand.Dark;

        /// <summary>How many cells past its ordinary sight this observer can make them out. No allocation.</summary>
        internal static int Extra(Entity observer, Entity other, Zone zone)
        {
            if (observer == null || other == null || zone == null || observer.HasTag(FireShy.Tag) || !Dark(zone) || CreatureBehaviors.PerceptionOf(observer) != null) return 0;
            var at = zone.GetEntityCell(other);
            if (at == null) return 0;
            int light = 0;
            var worn = other.GetPart<InventoryPart>()?.EquippedItems;
            if (worn != null)
                foreach (var held in worn)
                    if (held.Value?.GetPart<LightSourcePart>() is LightSourcePart { Enabled: true } lamp && lamp.Radius > light) light = lamp.Radius;
            if (light < Most && OpenFlame.Near(zone, at.X, at.Y, FireShy.Clearance, null) != OpenFlame.None) light = Most;
            return light < Most ? light : Most;
        }

        /// <summary>Is someone this far off within sight after all, for the light they stand in?</summary>
        internal static bool Shows(Entity observer, Entity other, Zone zone, int distance, int sight)
            => distance <= sight + Most && distance <= sight + Extra(observer, other, zone);

        /// <summary>Tells the player what gave them away. They may never see who saw them, but they can know that something did.</summary>
        internal static void Tell(Entity observer, Entity other, Zone zone, int sight)
        {
            if (!other.HasTag("Player")) return;
            var from = zone.GetEntityCell(observer); var at = zone.GetEntityCell(other);
            if (from == null || at == null) return;
            int distance = AIHelpers.ChebyshevDistance(from.X, from.Y, at.X, at.Y);
            if (distance <= sight) return;
            MessageLog.Add((MessageLog.CanObserve(observer) ? observer.GetDisplayName() : "Something in the dark") + " has seen your light.");
            if (Diag.IsChannelEnabled("ai")) Diag.Record("ai", "LightSpotted", observer, other, new { distance, sight });
        }
    }
}
