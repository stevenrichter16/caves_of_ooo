using System;
using System.Collections.Generic;
using CavesOfOoo.Data;
using UnityEngine;

namespace CavesOfOoo.Core
{
    [Serializable]
    public sealed class HouseWitnessLead
    {
        public int DetailLevel;
        // A legacy account can suggest a local question without establishing which household it names.
        public string HeardAt;
        // The saved property key distinguishes an unplaced account. JsonUtility turns null strings into "".
        [NonSerialized] internal bool IsUnplaced;
        public string DramaId, NpcId, Name, Description, Note, WorkArea, LastReport;
    }

    /// <summary>Testimony belongs to the listener. Reading it never queries the named person's whereabouts.</summary>
    public static class HouseWitnessNotes
    {
        private const string Prefix = "HouseWitnessNote:";

        private const string Unplaced = "HouseWitnessUnplaced:";
        private static string PlacePrefix(string zoneId) => Prefix + zoneId + "|";
        private static string Key(string zoneId, string drama, string npc) => PlacePrefix(zoneId) + drama + "|" + npc;

        internal static void Hear(Entity listener, Entity speaker, string conversation, WitnessLeadData words)
        {
            var zone = listener?.SpatialZone;
            var witness = speaker?.GetPart<HouseDramaPart>();
            if (words == null || string.IsNullOrWhiteSpace(words.Note) || string.IsNullOrWhiteSpace(words.NpcId)
                || string.IsNullOrWhiteSpace(words.Name) || string.IsNullOrWhiteSpace(words.Description)
                || listener?.HasTag("Player") != true || !WorldResourceActions.Nearby(listener, speaker, zone)
                || witness == null || string.IsNullOrEmpty(witness.DramaID)
                || conversation != $"Drama_{witness.DramaID}_{witness.NpcRole}") return;

            string home = witness.HomeZone;
            if (string.IsNullOrEmpty(home) && string.IsNullOrEmpty(speaker.ID)) return;
            string key = string.IsNullOrEmpty(home) ? Unplaced + speaker.ID + "|" + witness.DramaID + "|" + words.NpcId
                : Key(home, witness.DramaID, words.NpcId);
            var lead = listener.Properties.TryGetValue(key, out var saved)
                ? JsonUtility.FromJson<HouseWitnessLead>(saved) : null;
            int detail = words.DetailLevel == 0 ? WitnessLeadData.FullAccount : words.DetailLevel;
            // Unranked notes in older saves were all heard in full.
            if (lead != null && (lead.DetailLevel == 0 ? WitnessLeadData.FullAccount : lead.DetailLevel) >= detail)
                return;
            string place = PlaceSiteCatalog.PlaceAt(home);
            if (lead == null) lead = new HouseWitnessLead { DramaId = witness.DramaID, NpcId = words.NpcId };
            lead.HeardAt = string.IsNullOrEmpty(home) && !witness.IsTravelling ? zone.ZoneID : null;
            lead.DetailLevel = detail;
            lead.Name = words.Name;
            lead.Description = words.Description;
            lead.Note = string.IsNullOrEmpty(place) ? words.Note : place + " — " + words.Note;
            listener.Properties[key] = JsonUtility.ToJson(lead);
            MessageLog.Add("Recorded in [Q], [Tab] Field Notes: " + words.Name + ", " + words.Description + ".");
        }

        internal static void RememberDirections(Entity player, Zone zone, HouseWitnessLead lead, string area, string report)
        {
            if (lead.IsUnplaced || (area == null && report == null)) return;
            if (area != null) lead.WorkArea = area;
            if (report != null) lead.LastReport = report;
            player.Properties[Key(zone.ZoneID, lead.DramaId, lead.NpcId)] = JsonUtility.ToJson(lead);
        }

        public static IReadOnlyList<string> Read(Entity player)
        {
            var notes = new List<string>();
            var recorded = ReadPrefix(player, Prefix);
            recorded.AddRange(ReadPrefix(player, Unplaced));
            foreach (var lead in recorded)
            {
                string text = lead.Note;
                if (!string.IsNullOrEmpty(lead.WorkArea))
                    text += " The household says " + lead.Name + " usually works " + lead.WorkArea + ".";
                if (!string.IsNullOrEmpty(lead.LastReport)) text += " " + lead.LastReport;
                notes.Add(text);
            }
            return notes;
        }

        public static IReadOnlyList<HouseWitnessLead> ForZone(Entity player, Zone zone)
        {
            return WorldResourceActions.Ground(player, zone)
                ? ReadPrefix(player, PlacePrefix(zone.ZoneID)) : Array.Empty<HouseWitnessLead>();
        }

        internal static List<HouseWitnessLead> Questions(Entity player, Zone zone, string home)
        {
            // An away relative can answer about the home household. A local witness can also
            // help look for a description heard here without claiming the family as local.
            var leads = ReadPrefix(player, PlacePrefix(home ?? zone.ZoneID));
            if (home == null || home == zone.ZoneID)
                foreach (var lead in ReadPrefix(player, Unplaced))
                    if (lead.HeardAt == zone.ZoneID && !leads.Exists(l => l.DramaId == lead.DramaId && l.NpcId == lead.NpcId))
                        leads.Add(lead);
            return leads;
        }

        private static List<HouseWitnessLead> ReadPrefix(Entity player, string prefix)
        {
            var leads = new List<HouseWitnessLead>();
            if (player == null) return leads;
            foreach (var property in player.Properties)
                if (property.Key.StartsWith(prefix, StringComparison.Ordinal))
                {
                    var lead = JsonUtility.FromJson<HouseWitnessLead>(property.Value);
                    if (lead == null) continue;
                    lead.IsUnplaced = prefix == Unplaced;
                    leads.Add(lead);
                }
            leads.Sort((a, b) => string.CompareOrdinal(a.Note, b.Note));
            return leads;
        }

        public static HouseWitnessLead Recognized(Entity player, Zone zone, Entity target)
        {
            var identity = target?.GetPart<HouseDramaPart>();
            if (identity == null || !WorldResourceActions.Ground(player, zone)
                || !WorldResourceActions.DisclosedGroundOccupant(target, zone, zone.GetEntityCell(target))
                || CombatSystem.IsDeathHandled(target) || target.GetStatValue("Hitpoints", 0) <= 0) return null;
            if (string.IsNullOrEmpty(identity.HomeZone)) return null;
            string saved = player.GetProperty(Key(identity.HomeZone, identity.DramaID, identity.NpcId));
            return saved == null ? null : JsonUtility.FromJson<HouseWitnessLead>(saved);
        }
    }
}
