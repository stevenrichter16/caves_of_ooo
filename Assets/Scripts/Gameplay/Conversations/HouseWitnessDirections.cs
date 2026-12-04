using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    internal static class HouseWitnessDirections
    {
        internal const string AskAction = "AskAfterHouseResident";

        internal static bool IsResident(Entity person, Zone zone) => person != null && zone != null
            && (person.GetProperty("SettlementId") == zone.ZoneID
                || person.GetPart<HouseDramaPart>() is { } household && (household.HomeZone == zone.ZoneID
                    || household.HomeZone == null && !household.IsTravelling));

        private static string SightingKey(Zone zone, string drama, string npc) =>
            "HouseWitnessLastStep:" + zone.ZoneID + "|" + drama + "|" + npc;

        internal static void RememberDeparture(Entity witness, Zone zone, HouseDramaPart person, string sighting)
        {
            if (person.HomeZone == zone.ZoneID)
                witness.Properties[SightingKey(zone, person.DramaID, person.NpcId)] = sighting;
        }

        internal static string VillageArea(int x, int y)
        {
            string northSouth = y < Zone.Height / 3 ? "north" : y >= 2 * Zone.Height / 3 ? "south" : "";
            string eastWest = x < Zone.Width / 3 ? "west" : x >= 2 * Zone.Width / 3 ? "east" : "";
            string quarter = northSouth + eastWest;
            return quarter.Length == 0 ? "near the middle of the village" : "in the " + quarter + " part of the village";
        }

        static bool CanAsk(Zone zone, Entity witness, Entity player)
        {
            return zone != null && player?.HasTag("Player") == true && witness != null
                && (IsResident(witness, zone) || witness.GetPart<HouseDramaPart>()?.HomeZone != null)
                && witness.GetStatValue("Hitpoints", 0) > 0 && !FactionManager.IsHostile(witness, player)
                && WorldResourceActions.Nearby(player, witness, zone);
        }

        internal static void AppendChoices(List<ChoiceData> choices)
        {
            var zone = SettlementRuntime.ActiveZone;
            var witness = ConversationManager.Speaker;
            var player = ConversationManager.Listener;
            if (ConversationManager.CurrentNode?.ID != "Start" || !CanAsk(zone, witness, player)) return;
            foreach (var lead in HouseWitnessNotes.Questions(player, zone, witness.GetPart<HouseDramaPart>()?.HomeZone))
            {
                if (Matches(witness, lead)) continue;
                choices.Add(new ChoiceData {
                    Text = "Have you seen " + lead.Name + "?", Target = "",
                    Actions = new List<ConversationParam> {
                        new ConversationParam { Key = AskAction, Value = lead.DramaId + ":" + lead.NpcId }
                    }
                });
            }
        }

        static bool Matches(Entity person, HouseWitnessLead lead)
        {
            var role = person.GetPart<HouseDramaPart>();
            return role?.DramaID == lead.DramaId && role.NpcId == lead.NpcId;
        }

        internal static string Ask(Entity witness, Entity player, string subject)
        {
            var zone = SettlementRuntime.ActiveZone;
            if (ConversationManager.CurrentNode?.ID != "Start" || witness != ConversationManager.Speaker
                || player != ConversationManager.Listener || !CanAsk(zone, witness, player)) return "directions_unavailable";
            var lead = HouseWitnessNotes.Questions(player, zone, witness.GetPart<HouseDramaPart>()?.HomeZone).FirstOrDefault(l => l.DramaId + ":" + l.NpcId == subject);
            if (lead == null || Matches(witness, lead)) return "directions_unavailable";
            var reply = Reply(zone, witness, lead, out string workArea, out string report);
            HouseWitnessNotes.RememberDirections(player, zone, lead, workArea, report);
            ConversationManager.CurrentNode = new NodeData {
                ID = "HouseWitnessDirections", Text = reply,
                Choices = new List<ChoiceData> { new ChoiceData { Text = "Thank you.", Target = "Start" } }
            };
            return null;
        }

        static string Reply(Zone zone, Entity witness, HouseWitnessLead lead, out string workArea, out string report)
        {
            workArea = null;
            report = null;
            var origin = zone.GetEntityCell(witness);
            string witnessHome = witness.GetPart<HouseDramaPart>()?.HomeZone;
            string subjectHome = witnessHome ?? zone.ZoneID;
            bool away = subjectHome != zone.ZoneID;
            string possibleSighting = null;
            foreach (var person in zone.GetReadOnlyEntitiesWithPart<HouseDramaPart>())
            {
                if (!Matches(person, lead)) continue;
                var identity = person.GetPart<HouseDramaPart>();
                if (identity.HomeZone != null && identity.HomeZone != subjectHome) continue;
                bool identified = lead.HeardAt == null && identity.HomeZone == subjectHome;
                var seen = zone.GetEntityCell(person);
                if (origin != null && !CombatSystem.IsDeathHandled(person)
                    && person.GetStatValue("Hitpoints", 0) > 0
                    && HouseDramaPart.CanWitness(witness, person, seen))
                {
                    int dx = seen.X - origin.X, dy = seen.Y - origin.Y;
                    if (!identified)
                    {
                        string where = dx == 0 && dy == 0 ? "beside me" : SoundingRodPart.Bearing(dx, dy) + " of me";
                        possibleSighting = "A " + lead.Description + "? There's someone who fits that description " + where
                            + ". I couldn't say if that's " + lead.Name + ".";
                        continue;
                    }
                    if (dx == 0 && dy == 0) return lead.Name + "? Right here beside me.";
                    return "I can see " + lead.Name + " from here. Look " + SoundingRodPart.Bearing(dx, dy) + " of me.";
                }
                // Members of a household can describe a relative's usual workplace.
                // Read the stationary worker's saved home, never their hidden current cell.
                var home = person.GetPart<BrainPart>();
                if (identified && !away && witnessHome == subjectHome && witness.GetPart<HouseDramaPart>()?.DramaID == lead.DramaId
                    && home?.Staying == true && home.HasStartingCell && zone.InBounds(home.StartingCellX, home.StartingCellY))
                {
                    workArea = VillageArea(home.StartingCellX, home.StartingCellY);
                }
            }
            if (possibleSighting != null) return possibleSighting;
            if (away)
                return "I'd look back home" + (PlaceSiteCatalog.PlaceAt(subjectHome) is string place ? " in " + place : "")
                    + ". I couldn't point out " + lead.Name + "'s workplace from here.";
            string seenStep = lead.HeardAt == null ? witness.GetProperty(SightingKey(zone, lead.DramaId, lead.NpcId)) : null;
            string homeHint = workArea == null ? null
                : lead.Name + " usually works " + workArea + ". That's where I'd start looking.";
            if (!string.IsNullOrEmpty(seenStep))
            {
                report = "A resident told me they last saw " + lead.Name + " " + seenStep + ".";
                string remembered = "I last saw " + lead.Name + " " + seenStep + ".";
                return homeHint == null ? remembered : remembered + " " + homeHint;
            }
            if (homeHint != null) return homeHint;
            string suggestion = witness.GetPart<HouseDramaPart>()?.DramaID == lead.DramaId
                ? "Someone else in the village may have seen them."
                : "Ask the household where " + lead.Name + " usually works.";
            return "I haven't seen " + lead.Name + " from here. " + suggestion;
        }
    }
}
