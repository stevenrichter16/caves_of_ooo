using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    internal static class VexTestimony
    {
        private const string Prefix = "HouseVexTestimony:";
        private const int Heard = 1, ToldTheron = 2;

        // A travelling speaker still belongs to their original household. An old save with no
        // home can retain Sael's words without giving another household a claim to them.
        private static HouseDramaPart Speaker(Entity person, Entity player)
        {
            var house = person?.GetPart<HouseDramaPart>();
            var zone = player?.SpatialZone;
            if (house?.DramaID != "Vex" || player?.HasTag("Player") != true
                || person != ConversationManager.Speaker || player != ConversationManager.Listener
                || ConversationManager.CurrentConversation?.ID != "Drama_Vex_" + house.NpcRole
                || !WorldResourceActions.Nearby(player, person, zone) || !WorldResourceActions.ActorCurrent(person, zone)
                || FactionManager.IsHostile(person, player)) return null;
            return (house.NpcId, house.NpcRole) switch
            {
                ("sael", "SilencedHelper") or ("theron", "DiminishedHead")
                    or ("kess", "NamedAntagonist") or ("nyla", "RisingInheritor") => house,
                _ => null
            };
        }

        private static bool Stationed(Entity person, Zone zone)
        {
            var brain = person.GetPart<BrainPart>();
            return brain?.Staying == true && brain.HasStartingCell && zone.InBounds(brain.StartingCellX, brain.StartingCellY)
                && person.HasTag("Creature") && WorldResourceActions.ActorCurrent(person, zone);
        }

        internal static string Household(HouseDramaPart speaker)
        {
            if (speaker == null) return null;
            if (!string.IsNullOrEmpty(speaker.HomeZone)) return speaker.HomeZone;
            var zone = speaker.ParentEntity.SpatialZone;
            var manager = WorldLocationContext.For(zone);
            if (manager?.ActiveZone != zone || manager?.WorldMap == null || !SpreadDiscoveryNotes.CanonicalSurface(zone.ZoneID)
                || speaker.IsTravelling || !Stationed(speaker.ParentEntity, zone)) return null;
            var (x, y, _) = WorldMap.FromZoneID(zone.ZoneID);
            if (manager.WorldMap.GetPOI(x, y)?.Type != POIType.Village) return null;

            // Pre-home-marker saves: a stationary loader and elder in this saved village
            // corroborate one another. A lone traveller or two competing identities cannot.
            int loaders = 0, elders = 0;
            foreach (var person in zone.GetReadOnlyEntitiesWithPart<HouseDramaPart>())
            {
                var member = person.GetPart<HouseDramaPart>();
                if (member.DramaID != "Vex" || member.IsTravelling
                    || (!string.IsNullOrEmpty(member.HomeZone) && member.HomeZone != zone.ZoneID)
                    || person.GetPart<ConversationPart>()?.ConversationID != "Drama_Vex_" + member.NpcRole
                    || !Stationed(person, zone)) continue;
                if (member.NpcId == "sael" && member.NpcRole == "SilencedHelper") loaders++;
                if (member.NpcId == "theron" && member.NpcRole == "DiminishedHead") elders++;
            }
            return loaders == 1 && elders == 1 ? zone.ZoneID : null;
        }

        private static string Key(string topic, string home) => Prefix + topic + "|" + home;

        internal static string Hear(Entity person, Entity player, string topic)
        {
            var house = Speaker(person, player);
            string node = ConversationManager.CurrentNode?.ID;
            bool hearsWords = (topic, node) is ("cargo", "Opening") or ("valdris", "Breaks");
            if (house?.NpcId != "sael" || !hearsWords)
                return "vex_account_unavailable";

            string home = Household(house);
            string key = Key(topic, string.IsNullOrEmpty(home) ? "?" + person.ID : home);
            if (player.GetIntProperty(key) == 0)
            {
                player.SetIntProperty(key, Heard);
                MessageLog.Add("Recorded in [Q], [Tab] Field Notes: " + (topic == "cargo" ? "Sael's river cargo." : "Sael's southern buyer."));
            }
            return null;
        }

        internal static bool Check(Entity person, Entity player, string question)
            => HouseholdForQuestion(person, player, question) != null;

        private static string HouseholdForQuestion(Entity person, Entity player, string question)
        {
            var house = Speaker(person, player);
            string home = Household(house);
            if (home == null) return null;
            int cargo = player.GetIntProperty(Key("cargo", home));
            int valdris = player.GetIntProperty(Key("valdris", home));
            bool available = question switch
            {
                "offer-cargo" => house.NpcId == "theron" && cargo == Heard,
                "offer-valdris" => house.NpcId == "theron" && valdris == Heard,
                "told-cargo" => house.NpcId == "theron" && cargo == ToldTheron,
                "heard-cargo" => (house.NpcId == "kess" || house.NpcId == "nyla") && cargo is Heard or ToldTheron,
                "heard-valdris" => (house.NpcId == "kess" || house.NpcId == "nyla") && valdris is Heard or ToldTheron,
                _ => false
            };
            return available ? home : null;
        }

        internal static string TellTheron(Entity person, Entity player, string topic)
        {
            if (ConversationManager.CurrentNode?.ID != "Start") return "vex_report_unavailable";
            string home = HouseholdForQuestion(person, player, "offer-" + topic);
            if (home == null) return "vex_report_unavailable";

            player.SetIntProperty(Key(topic, home), ToldTheron);
            if (topic == "cargo")
            {
                HouseDramaRuntime.RevealWitnessFact("Vex", "theron", "poisons_reach_warlords");
                HouseDramaRuntime.RevealWitnessFact("Vex", "theron", "kess_uses_poisons_for_murder");
            }
            else HouseDramaRuntime.RevealWitnessFact("Vex", "theron", "competing_merchant_valdris");
            MessageLog.Add("Recorded in [Q], [Tab] Field Notes: what I told Theron.");
            return null;
        }

        internal static void AppendNotes(Entity player, List<string> notes)
        {
            if (player == null) return;
            foreach (var entry in player.IntProperties)
            {
                if (!entry.Key.StartsWith(Prefix, StringComparison.Ordinal) || entry.Value is not (Heard or ToldTheron)) continue;
                int separator = entry.Key.IndexOf('|', Prefix.Length);
                if (separator < 0) continue;
                string home = entry.Key.Substring(separator + 1);
                string topic = entry.Key.Substring(Prefix.Length, separator - Prefix.Length);
                if (topic != "cargo" && topic != "valdris") continue;
                bool cargo = topic == "cargo";
                string text = cargo
                    ? "Sael said she saw Vex seals broken open on spear racks in the upriver camps, under warcolors. She heard them laughing about which village would be next."
                    : "Sael said a southern merchant named Valdris twice asked her about buying healing draughts at honest rates.";
                if (entry.Value == ToldTheron)
                    text += cargo ? " I told Theron what Sael saw." : " I told Theron about Valdris's inquiry.";
                else if (HouseWitnessNotes.HasLead(player, home, "Vex", "sael"))
                    text += " Theron asked me to speak with her. I could take her words back to him.";
                string place = PlaceSiteCatalog.PlaceAt(home);
                notes.Add(string.IsNullOrEmpty(place) ? text : place + " — " + text);
            }
        }
    }
}
