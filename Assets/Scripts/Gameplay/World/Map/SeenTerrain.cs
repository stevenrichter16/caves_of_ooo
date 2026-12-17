using System;

namespace CavesOfOoo.Core
{
    // Stable material identities. Do not persist atlas offsets or the
    // temporary caps where a shore or walkway leaves the field of view.
    internal enum SeenTerrain : byte
    {
        Unknown = 0, Grass = 1, StoneFloor = 2, StoneWall = 3, PeatBank = 4,
        Duckboard = 5, Mire = 6
    }

    // One optional entry for the Peat Works in the existing world dictionary.
    // No live object lookup, entity identities, hazards, quantities or light.
    internal static class PeatWorksMap
    {
        private const string Key = "PeatWorks.SeenTerrain.v1";
        private const int Size = Zone.Width * Zone.Height;

        private static Zone Works(OverworldZoneManager manager)
            => manager?.CachedZones != null
                && manager.CachedZones.TryGetValue(SoddenDistrictPlan.WorksZoneID,out var zone)
                && zone?.ZoneID == SoddenDistrictPlan.WorksZoneID ? zone : null;

        internal static Entity BindForSave(OverworldZoneManager manager, Entity world)
        {
            var zone = Works(manager);
            if (zone?.LastSeenTerrain == null)
            {
                world?.Properties.Remove(Key);
                return world;
            }
            var bytes = new byte[Size];
            for (int i=0; i<Size; i++)
                if (zone.GetCell(i % Zone.Width,i / Zone.Width).Explored)
                    bytes[i] = (byte)zone.LastSeenTerrain[i];

            if (world == null)
            {
                world = new Entity { BlueprintName = "World", ID = Guid.NewGuid().ToString("N") };
                world.SetTag("WorldEntity");
            }
            world.Properties[Key] = Convert.ToBase64String(bytes);
            return world;
        }

        internal static void Restore(OverworldZoneManager manager, Entity world)
        {
            var zone = Works(manager);
            var encoded = world?.GetProperty(Key);
            if (zone == null || encoded == null || encoded.Length != (Size+2)/3*4) return;
            byte[] bytes;
            try { bytes = Convert.FromBase64String(encoded); }
            catch (FormatException) { return; }
            if (bytes.Length != Size) return;
            var map = new SeenTerrain[Size];
            for (int i=0; i<Size; i++)
            {
                byte b = bytes[i];
                if (b > (byte)SeenTerrain.Mire) continue;
                if (zone.GetCell(i % Zone.Width,i / Zone.Width).Explored) map[i] = (SeenTerrain)b;
            }
            zone.LastSeenTerrain = map;
        }
    }
}
