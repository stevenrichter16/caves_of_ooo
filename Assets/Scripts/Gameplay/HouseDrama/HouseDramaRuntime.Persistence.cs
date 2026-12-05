using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CavesOfOoo.Core
{
    public static partial class HouseDramaRuntime
    {
        private const string ProgressKey = "HouseDrama.Runtime.v1";
        private const int MaxWireLength = 1024 * 1024;

        internal static Entity BindForSave(OverworldZoneManager manager, Entity world)
        {
            if (manager == null && world == null) return null; // No world to write.
            if (world == null)
            {
                world = new Entity { BlueprintName = "World", ID = Guid.NewGuid().ToString("N") };
                world.SetTag("WorldEntity");
            }
            // Object properties follow registration order, used to choose a house
            // when a previously ungenerated village is eventually visited.
            string saved = JsonConvert.SerializeObject(_dramas);
            if (saved.Length > MaxWireLength) throw new System.IO.InvalidDataException("House drama progress exceeds its save envelope.");
            world.Properties[ProgressKey] = saved;
            return world;
        }

        internal static void Restore(OverworldZoneManager manager, Entity world)
        {
            Reset();
            if (world != null && world.Properties.TryGetValue(ProgressKey, out string saved))
            {
                try
                {
                    if (string.IsNullOrEmpty(saved) || saved.Length > MaxWireLength)
                    {
                        RegisterMissingHouses();
                        return;
                    }
                    var houses = JObject.Parse(saved, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
                    foreach (var entry in houses.Properties())
                    {
                        var data = HouseDramaLoader.Get(entry.Name);
                        if (data == null) continue;
                        RegisterDrama(data);
                        try
                        {
                            if (!(entry.Value is JObject row) || row[nameof(ActiveDrama.IsActive)]?.Type != JTokenType.Boolean
                                || row[nameof(ActiveDrama.CorruptionScore)]?.Type != JTokenType.Integer) continue;
                            var progress = row.ToObject<ActiveDrama>();
                            if (!ValidProgress(progress)) continue;
                            progress.Data = data;
                            _dramas[data.ID] = progress;
                        }
                        catch (JsonException) { /* Leave this house at its authored starting state. */ }
                    }
                }
                catch (JsonException) { /* Malformed progress establishes no activation. */ }
                RegisterMissingHouses();
                return;
            }

            RegisterMissingHouses();
            RecoverSeededHouseholds(manager);
        }

        private static bool ValidProgress(ActiveDrama house)
            => house != null && house.CorruptionScore >= 0 && house.CorruptionScore <= 1_000_000
                && house.PressurePoints != null && house.PressurePoints.All(p => !string.IsNullOrEmpty(p.Key)
                    && p.Value?.State is "dormant" or "active" or "resolved" or "failed")
                && ValidSets(house.WitnessKnowledge) && ValidSets(house.ClosedPaths);

        private static bool ValidSets(Dictionary<string, HashSet<string>> rows)
            => rows != null && rows.All(p => !string.IsNullOrEmpty(p.Key) && p.Value != null && !p.Value.Any(string.IsNullOrEmpty));

        private static void RegisterMissingHouses()
        {
            foreach (var data in HouseDramaLoader.GetAll())
                if (!IsDramaRegistered(data.ID)) RegisterDrama(data);
        }

        private static void RecoverSeededHouseholds(OverworldZoneManager manager)
        {
            if (manager?.WorldMap == null) return;
            foreach (var pair in manager.CachedZones)
            {
                var zone = pair.Value;
                if (zone == null || zone.ZoneID != pair.Key || !SpreadDiscoveryNotes.CanonicalSurface(zone.ZoneID)) continue;
                var (x, y, _) = WorldMap.FromZoneID(zone.ZoneID);
                if (manager.WorldMap.GetPOI(x, y)?.Type != POIType.Village
                    || (zone != manager.ActiveZone && !manager.WorldMap.IsVisited(x, y) && !SpreadMapReadout.HasExploredGround(zone))) continue;

                var unplaced = new Dictionary<string, string>();
                foreach (var npc in zone.GetReadOnlyEntitiesWithPart<HouseDramaPart>())
                {
                    var identity = npc.GetPart<HouseDramaPart>();
                    var drama = identity?.DramaID;
                    if (string.IsNullOrEmpty(drama) || !_dramas.TryGetValue(drama, out var house) || house.IsActive) continue;
                    var role = house.Data.GetNpc(identity.NpcId);
                    if (role?.Alive != true || role.Role != identity.NpcRole || identity.ParentEntity != npc
                        || identity.IsTravelling || (identity.HomeZone != null && identity.HomeZone != zone.ZoneID)
                        || !WorldResourceActions.Ground(npc, zone) || !npc.HasTag("Creature") || npc.GetStatValue("Hitpoints") <= 0
                        || CombatSystem.IsDeathHandled(npc) || !npc.HasPart<BrainPart>()
                        || npc.GetPart<ConversationPart>()?.ConversationID != "Drama_" + drama + "_" + role.Role) continue;
                    // Earlier releases did not stamp the home on every family. Require two
                    // distinct authored members in the same visited village in that case.
                    if (identity.HomeZone == zone.ZoneID || (unplaced.TryGetValue(drama, out var first) && first != role.Id))
                        ActivateDrama(drama);
                    else unplaced[drama] = role.Id;
                }
            }
        }
    }
}
