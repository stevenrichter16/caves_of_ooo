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
        public string StoreClarification, TallyObservation, TallyDisclosure;
    }

    /// <summary>Testimony belongs to the listener. Reading it never queries the named person's whereabouts.</summary>
    public static class HouseWitnessNotes
    {
        private const string Prefix = "HouseWitnessNote:";

        private const string Unplaced = "HouseWitnessUnplaced:";
        private const string SaltTallyPermission = "HouseSaltTallyOfferedTo:";
        private static string PlacePrefix(string zoneId) => Prefix + zoneId + "|";
        private static string Key(string zoneId, string drama, string npc) => PlacePrefix(zoneId) + drama + "|" + npc;

        internal static bool HasLead(Entity listener, string home, string drama, string npc)
            => listener.Properties.ContainsKey(Key(home, drama, npc));

        internal static void Hear(Entity listener, Entity speaker, string conversation, WitnessLeadData words)
        {
            var zone = listener?.SpatialZone;
            var witness = speaker?.GetPart<HouseDramaPart>();
            if (words == null || string.IsNullOrWhiteSpace(words.Note) || string.IsNullOrWhiteSpace(words.NpcId)
                || string.IsNullOrWhiteSpace(words.Name) || string.IsNullOrWhiteSpace(words.Description)
                || listener?.HasTag("Player") != true || !WorldResourceActions.Nearby(listener, speaker, zone)
                || witness == null || string.IsNullOrEmpty(witness.DramaID)
                || conversation != $"Drama_{witness.DramaID}_{witness.NpcRole}") return;
            if (witness.DramaID == "Thresker" && words.NpcId == "maren"
                && (witness.NpcRole != "SilencedHelper" || witness.NpcId != "holt")) return;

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
                if (!string.IsNullOrEmpty(lead.StoreClarification)) notes.Add(lead.StoreClarification);
                if (!string.IsNullOrEmpty(lead.TallyObservation)) notes.Add(lead.TallyObservation);
                if (!string.IsNullOrEmpty(lead.TallyDisclosure)) notes.Add(lead.TallyDisclosure);
            }
            VexTestimony.AppendNotes(player, notes);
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

        private static string SaltRole(string npc) => npc switch
        {
            "holt" => "SilencedHelper",
            "maren" => "NamedAntagonist",
            "corvin" => "DiminishedHead",
            _ => null
        };

        // Only Holt's account from this household identifies whose dispatch the traveler can ask about.
        private static HouseWitnessLead SaltAccount(Entity player, Entity speaker, Zone zone, string npc)
        {
            var house = speaker?.GetPart<HouseDramaPart>();
            if (zone == null || house?.DramaID != "Thresker" || house.HomeZone != zone.ZoneID
                || house.NpcId != npc || house.NpcRole != SaltRole(npc)
                || player?.HasTag("Player") != true || string.IsNullOrEmpty(player.ID)
                || !WorldResourceActions.Nearby(player, speaker, zone) || !WorldResourceActions.ActorCurrent(speaker, zone)
                || speaker.GetStatValue("Hitpoints") <= 0 || FactionManager.IsHostile(speaker, player)) return null;
            var saved = player.GetProperty(Key(zone.ZoneID, "Thresker", "maren"));
            if (string.IsNullOrEmpty(saved)) return null;
            var lead = JsonUtility.FromJson<HouseWitnessLead>(saved);
            // Before ranks were added, every placed account was a full disclosure.
            return lead?.DramaId == "Thresker" && lead.NpcId == "maren"
                && (lead.DetailLevel == 0 || lead.DetailLevel == WitnessLeadData.FullAccount) ? lead : null;
        }

        private static HouseWitnessLead SpokenSaltAccount(Entity speaker, Entity listener, string npc)
        {
            string conversation = "Drama_Thresker_" + SaltRole(npc);
            if (ConversationManager.CurrentConversation?.ID != conversation || ConversationManager.Speaker != speaker
                || ConversationManager.Listener != listener) return null;
            return SaltAccount(listener, speaker, SettlementRuntime.ActiveZone, npc);
        }

        private static bool HasTallyPermission(Entity listener, Entity maren, Zone zone) =>
            maren.GetProperty(SaltTallyPermission + listener.ID) == zone.ZoneID;

        internal static bool HasSaltAccountState(Entity speaker, Entity listener, string state)
        {
            string npc = state switch
            {
                "source" => "holt",
                "heard" or "offered" or "read" => "maren",
                "unreported" or "reported" => "corvin",
                _ => null
            };
            if (npc == null) return false;
            var lead = SpokenSaltAccount(speaker, listener, npc);
            if (lead == null) return false;
            bool read = !string.IsNullOrEmpty(lead.TallyObservation);
            bool reported = !string.IsNullOrEmpty(lead.TallyDisclosure);
            switch (state)
            {
                case "source": return true;
                case "heard": return !read && !HasTallyPermission(listener, speaker, SettlementRuntime.ActiveZone);
                case "offered": return !read && HasTallyPermission(listener, speaker, SettlementRuntime.ActiveZone);
                case "read": return read;
                case "unreported": return read && !reported;
                case "reported": return read && reported;
                default: return false;
            }
        }

        internal static string ClarifySaltStore(Entity holt, Entity reader, string argument)
        {
            var lead = SpokenSaltAccount(holt, reader, "holt");
            if (ConversationManager.CurrentNode?.ID != "Start" || lead == null) return "salt_store_unknown";
            if (!string.IsNullOrEmpty(lead.StoreClarification)) return null;
            var zone = SettlementRuntime.ActiveZone;
            lead.StoreClarification = SaltNote(zone, "Holt clarified that his count was at the old store three seasons ago. He has no current count. Maren handled the last dispatch he saw.");
            reader.Properties[Key(zone.ZoneID, "Thresker", "maren")] = JsonUtility.ToJson(lead);
            MessageLog.Add("Recorded in [Q], [Tab] Field Notes: Holt’s old count.");
            return null;
        }

        internal static string OfferSaltTally(Entity maren, Entity reader, string argument)
        {
            var lead = SpokenSaltAccount(maren, reader, "maren");
            if (ConversationManager.CurrentNode?.ID != "MarenTallyOffer" || lead == null || !string.IsNullOrEmpty(lead.TallyObservation))
                return "salt_tally_unavailable";
            maren.Properties[SaltTallyPermission + reader.ID] = SettlementRuntime.ActiveZone.ZoneID;
            return null;
        }

        internal static string FoldSaltTally(Entity maren, Entity reader, string argument)
        {
            if (ConversationManager.CurrentNode?.ID != "MarenTallyOffer" || SpokenSaltAccount(maren, reader, "maren") == null)
                return "salt_tally_unavailable";
            maren.Properties.Remove(SaltTallyPermission + reader.ID);
            return null;
        }

        private static HouseWitnessLead OfferedSaltTally(Entity reader, Entity maren, Zone zone)
        {
            if (ConversationManager.IsActive || zone == null || maren == null || reader == null
                || !HasTallyPermission(reader, maren, zone) || zone != SettlementRuntime.ActiveZone
                || !WorldResourceActions.DisclosedGroundOccupant(maren, zone, zone.GetEntityCell(maren))) return null;
            return SaltAccount(reader, maren, zone, "maren");
        }

        public static bool CanReadSaltTally(Entity reader, Entity maren, Zone zone) =>
            OfferedSaltTally(reader, maren, zone) != null;

        public static bool TryReadSaltTally(Entity reader, Entity maren, Zone zone)
        {
            var lead = OfferedSaltTally(reader, maren, zone);
            if (lead == null) return false;
            MessageLog.AddAnnouncement("House salt. One load dispatched on the upland route. Receipt marked paid. The balance column is blank.");
            if (string.IsNullOrEmpty(lead.TallyObservation))
            {
                lead.TallyObservation = SaltNote(zone, "I saw one dispatch of house salt to an upland buyer on Maren’s tally. It gives no count of the stores.");
                reader.Properties[Key(zone.ZoneID, "Thresker", "maren")] = JsonUtility.ToJson(lead);
                MessageLog.Add("Recorded in [Q], [Tab] Field Notes: Maren’s dispatch tally.");
            }
            return true;
        }

        internal static string ReportSaltTally(Entity corvin, Entity reader, string argument)
        {
            var lead = SpokenSaltAccount(corvin, reader, "corvin");
            if (ConversationManager.CurrentNode?.ID != "Start" || lead == null || string.IsNullOrEmpty(lead.TallyObservation)
                || !string.IsNullOrEmpty(lead.TallyDisclosure)) return "salt_tally_not_reportable";
            var zone = SettlementRuntime.ActiveZone;
            lead.TallyDisclosure = SaltNote(zone, "I told Corvin about that dispatch without naming Holt.");
            reader.Properties[Key(zone.ZoneID, "Thresker", "maren")] = JsonUtility.ToJson(lead);
            MessageLog.Add("Recorded in [Q], [Tab] Field Notes: what I told Corvin.");
            return null;
        }

        private static string SaltNote(Zone zone, string text)
        {
            string place = PlaceSiteCatalog.PlaceAt(zone.ZoneID);
            return string.IsNullOrEmpty(place) ? text : place + " — " + text;
        }
    }
}
