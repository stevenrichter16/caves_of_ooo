using System;

namespace CavesOfOoo.Core
{
    // Stable material identities. Do not persist atlas offsets or the
    // temporary caps where a shore or walkway leaves the field of view.
    internal enum SeenTerrain : byte
    {
        Unknown = 0, Grass = 1, StoneFloor = 2, StoneWall = 3, PeatBank = 4,
        Duckboard = 5, Mire = 6, Track = 7,
        Yard = 8, QuayRoad = 9, Canal = 10, Sandstone = 11, CaveBasin = 12,
        Sand = 13, SaltPlate = 14, SaltWater = 15, DesertWall = 16, RuinStone = 17,
        PackedTrail = 18, DryClay = 19, Shingle = 20, SaltFlat = 21,
        Paving = 22, Court = 23, Dune = 24, GuestLane = 25, GuestRoom = 26, GuestWall = 27, OathWall = 28,
        FrontierDust = 29, FreightLane = 30, StoreFloor = 31, CounterWall = 32, ArchiveFloor = 33, ArchiveWall = 34, VaultRiver = 35, PeatShelf = 36, OasisPool = 37
    }

    // One optional entry per visited district site in the existing world dictionary.
    // No live object lookup, entity identities, hazards, quantities or light.
    internal static class PeatWorksMap
    {
        private const int Size = Zone.Width * Zone.Height;
        private const string SaltKey = "Beating.SeenTerrain.v1.";
        private const string GorgeKey = "Stump.SeenTerrain.v1.";
        private const string GroveKey = "Grove.SeenTerrain.v1.";
        private const string CaveKey = "Cave.SeenTerrain.v1.";
        private static readonly (string id, string key)[] Sites = {
            (SoddenDistrictPlan.WorksZoneID, "PeatWorks.SeenTerrain.v1"),
            (SoddenDistrictPlan.CrossingZoneID, "Cutbank.SeenTerrain.v1"),
            (SoddenDistrictPlan.StopZoneID, "DressingShelter.SeenTerrain.v1"),
            (SettlementSiteDefinitions.StartingVillageZoneId, "Sill.SeenTerrain.v1"),
            (TineCompositionPlan.ZoneID, "Tine.SeenTerrain.v1"),
            (CinderholdCompositionPlan.ZoneID, "Cinderhold.SeenTerrain.v1"),
            ("Overworld.5.9.0", "Posy.SeenTerrain.v1"),
            (SlipEastLighting.ZoneId, "Slip.SeenTerrain.v1"),
            (MarrowstyeCompositionPlan.ZoneID, "Marrowstye.SeenTerrain.v1"),
            (QuillholdCompositionPlan.ZoneID, "Quillhold.SeenTerrain.v1"),
            (TallyCompositionPlan.ZoneID, "Tally.SeenTerrain.v1"),
            (GantryCompositionPlan.ZoneID, "Gantry.SeenTerrain.v1"),
            (SumpholdCompositionPlan.ZoneID, "Sumphold.SeenTerrain.v1"),
            (DrownedLedgerCompositionPlan.ZoneID, "DrownedLedger.SeenTerrain.v1")
        };

        private static Zone Cached(OverworldZoneManager manager, string id)
            => manager?.CachedZones != null && manager.CachedZones.TryGetValue(id,out var zone)
                && zone?.ZoneID == id ? zone : null;

        internal static Entity BindForSave(OverworldZoneManager manager, Entity world)
        {
            foreach (var site in Sites)
            {
                var zone = Cached(manager,site.id);
                if (zone?.LastSeenTerrain == null)
                {
                    world?.Properties.Remove(site.key);
                    continue;
                }
                world = Store(zone,world,site.key);
            }
            // Cave floors can occupy many columns. Store only zones that
            // actually presented a map, using the existing optional fields.
            if (manager?.CachedZones != null)
                foreach (var entry in manager.CachedZones)
                    if (entry.Value?.LastSeenTerrain != null && entry.Key == entry.Value.ZoneID
                        && WorldMap.IsOverworldZoneID(entry.Key) && WorldMap.GetDepth(entry.Key)>0)
                        world = Store(entry.Value,world,CaveKey+entry.Key);
                    else if (entry.Value?.LastSeenTerrain != null && entry.Value.ZoneID == entry.Key
                        && BeatingSurface(entry.Key))
                        world = Store(entry.Value,world,SaltKey+entry.Key);
                    else if (entry.Value?.LastSeenTerrain != null && entry.Value.ZoneID == entry.Key
                        && GrovelandsCompositionPlan.IsWildernessZone(entry.Key))
                        world = Store(entry.Value,world,GroveKey+entry.Key);
                    else if (entry.Value?.LastSeenTerrain != null && entry.Key==entry.Value.ZoneID && StumpCompositionPlan.IsWildernessZone(entry.Key))
                        world = Store(entry.Value,world,GorgeKey+entry.Key);
            return world;
        }

        private static Entity Store(Zone zone, Entity world, string key)
        {
            var bytes = new byte[Size];
            for (int i=0; i<Size; i++)
                if (zone.GetCell(i % Zone.Width,i / Zone.Width).Explored)
                    bytes[i] = (byte)zone.LastSeenTerrain[i];

            if (world == null)
            {
                world = new Entity { BlueprintName = "World", ID = Guid.NewGuid().ToString("N") };
                world.SetTag("WorldEntity");
            }
            world.Properties[key] = Convert.ToBase64String(bytes);
            return world;
        }

        internal static void Restore(OverworldZoneManager manager, Entity world)
        {
            foreach (var site in Sites)
                Decode(Cached(manager,site.id),world?.GetProperty(site.key));
            if (world == null || manager?.CachedZones == null) return;
            foreach (var entry in manager.CachedZones)
                if (entry.Value?.ZoneID == entry.Key && WorldMap.IsOverworldZoneID(entry.Key)
                    && WorldMap.GetDepth(entry.Key)>0)
                    Decode(entry.Value,world.GetProperty(CaveKey+entry.Key),true);
                else if (entry.Value?.ZoneID == entry.Key && BeatingSurface(entry.Key))
                    Decode(entry.Value,world.GetProperty(SaltKey+entry.Key),salt:true);
                else if (entry.Value?.ZoneID == entry.Key && GrovelandsCompositionPlan.IsWildernessZone(entry.Key))
                    Decode(entry.Value,world.GetProperty(GroveKey+entry.Key));
                else if(entry.Value?.ZoneID==entry.Key && StumpCompositionPlan.IsWildernessZone(entry.Key))
                    Decode(entry.Value,world.GetProperty(GorgeKey+entry.Key),cave:true);
        }

        private static bool BeatingSurface(string id)
            => id is WellmeetCompositionPlan.ZoneID or FirstTentCompositionPlan.ZoneID
                or LastCounterCompositionPlan.ZoneID or StillleafSaltVault.ZoneId
                or OverworldZoneManager.AbandonedCounterZoneA or OverworldZoneManager.AbandonedCounterZoneB
                or OverworldZoneManager.TenthFireZoneID
                || BeatingCompositionPlan.IsWildernessZone(id);

        private static void Decode(Zone zone, string encoded, bool cave=false, bool salt=false)
        {
            if (zone == null || encoded == null || encoded.Length != (Size+2)/3*4) return;
            byte[] bytes;
            try { bytes = Convert.FromBase64String(encoded); }
            catch (FormatException) { return; }
            if (bytes.Length != Size) return;
            var map = new SeenTerrain[Size];
            bool grove=GrovelandsCompositionPlan.IsWildernessZone(zone.ZoneID);
            for (int i=0; i<Size; i++)
            {
                byte b = bytes[i];
                if (grove)
                {
                    // No tree, fruit, wildlife or nest information in memory.
                    if (b != (byte)SeenTerrain.Grass) continue;
                }
                else if (salt)
                {
                    if (zone.ZoneID is WellmeetCompositionPlan.ZoneID or FirstTentCompositionPlan.ZoneID)
                    {
                        var cloth = zone.ZoneID == FirstTentCompositionPlan.ZoneID ? SeenTerrain.OathWall : SeenTerrain.GuestWall;
                        if ((SeenTerrain)b != cloth && (SeenTerrain)b is not
                            (SeenTerrain.Sand or SeenTerrain.GuestLane or SeenTerrain.GuestRoom)) continue;
                    }
                    else if (zone.ZoneID == LastCounterCompositionPlan.ZoneID)
                    {
                        if ((SeenTerrain)b is not (SeenTerrain.FrontierDust or SeenTerrain.FreightLane
                            or SeenTerrain.StoreFloor or SeenTerrain.CounterWall)) continue;
                    }
                    else if (zone.ZoneID == StillleafSaltVault.ZoneId)
                    {
                        if ((SeenTerrain)b is not (SeenTerrain.Sand or SeenTerrain.ArchiveFloor
                            or SeenTerrain.ArchiveWall or SeenTerrain.VaultRiver)) continue;
                    }
                    else if ((b < (byte)SeenTerrain.Sand || b > (byte)SeenTerrain.Dune)
                        && !(b==(byte)SeenTerrain.OasisPool && BeatingOasis.Site(zone.ZoneID)!=0)
                        && !(b==(byte)SeenTerrain.GuestWall && BeatingCompositionPlan.IsWildernessZone(zone.ZoneID))) continue;
                }
                else if (cave)
                {
                    if ((SeenTerrain)b is not (SeenTerrain.StoneFloor or SeenTerrain.StoneWall or SeenTerrain.CaveBasin)) continue;
                }
                else if (zone.ZoneID==SettlementSiteDefinitions.StartingVillageZoneId)
                {
                    if ((SeenTerrain)b is not (SeenTerrain.Grass or SeenTerrain.StoneFloor or SeenTerrain.StoneWall
                        or SeenTerrain.GuestWall or SeenTerrain.Canal)) continue;
                }
                // Opt in only the static materials the named place can
                // disclose. The generic peat limit would lose the town
                // yard, roads and archive masonry on the first reload.
                else if (zone.ZoneID == GantryCompositionPlan.ZoneID)
                {
                    if ((SeenTerrain)b is not (SeenTerrain.Grass or SeenTerrain.StoneFloor
                        or SeenTerrain.StoneWall or SeenTerrain.GuestWall or SeenTerrain.QuayRoad)) continue;
                }
                else if (zone.ZoneID == TineCompositionPlan.ZoneID)
                {
                    if ((SeenTerrain)b is not (SeenTerrain.Yard or SeenTerrain.StoneFloor or SeenTerrain.Sandstone
                        or SeenTerrain.QuayRoad or SeenTerrain.Canal or SeenTerrain.Duckboard)) continue;
                }
                else if (zone.ZoneID == CinderholdCompositionPlan.ZoneID)
                {
                    if ((SeenTerrain)b is not (SeenTerrain.Grass or SeenTerrain.StoneFloor
                        or SeenTerrain.QuayRoad or SeenTerrain.Sandstone)) continue;
                }
                else if (zone.ZoneID is "Overworld.5.9.0" or SlipEastLighting.ZoneId)
                {
                    if ((SeenTerrain)b is not (SeenTerrain.Yard or SeenTerrain.StoneFloor
                        or SeenTerrain.GuestWall or SeenTerrain.Canal)) continue;
                }
                else if (zone.ZoneID == MarrowstyeCompositionPlan.ZoneID)
                {
                    if ((SeenTerrain)b is not (SeenTerrain.Yard or SeenTerrain.QuayRoad
                        or SeenTerrain.StoneFloor or SeenTerrain.Sandstone)) continue;
                }
                else if (zone.ZoneID == TallyCompositionPlan.ZoneID)
                {
                    if ((SeenTerrain)b is not (SeenTerrain.Yard or SeenTerrain.QuayRoad
                        or SeenTerrain.StoneFloor or SeenTerrain.GuestWall)) continue;
                }
                else if (zone.ZoneID == QuillholdCompositionPlan.ZoneID)
                {
                    if ((SeenTerrain)b is not (SeenTerrain.Yard or SeenTerrain.QuayRoad
                        or SeenTerrain.ArchiveFloor or SeenTerrain.ArchiveWall)) continue;
                }
                else if (zone.ZoneID is SumpholdCompositionPlan.ZoneID or DrownedLedgerCompositionPlan.ZoneID)
                {
                    bool readingCloth=zone.ZoneID==DrownedLedgerCompositionPlan.ZoneID && b==(byte)SeenTerrain.GuestWall;
                    if (!readingCloth && (b > (byte)SeenTerrain.Sandstone || b is (byte)SeenTerrain.Mire or (byte)SeenTerrain.Grass
                        or (byte)SeenTerrain.Track or (byte)SeenTerrain.StoneWall)) continue;
                }
                else if (b==(byte)SeenTerrain.PeatShelf)
                {
                    if(zone.ZoneID!=SoddenDistrictPlan.WorksZoneID)continue;
                }
                else if (b > (byte)SeenTerrain.Track || (b == (byte)SeenTerrain.Track && zone.ZoneID == SoddenDistrictPlan.WorksZoneID)) continue;
                if (zone.GetCell(i % Zone.Width,i / Zone.Width).Explored) map[i] = (SeenTerrain)b;
            }
            zone.LastSeenTerrain = map;
        }
    }
}
