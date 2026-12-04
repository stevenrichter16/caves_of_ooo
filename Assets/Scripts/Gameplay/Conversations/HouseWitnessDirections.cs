using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    internal static class HouseWitnessDirections
    {
        internal const string AskAction = "AskAfterHouseResident";

        static bool CanAsk(Zone zone, Entity witness, Entity player)
        {
            return zone != null && player?.HasTag("Player") == true && witness != null
                && (witness.HasPart<HouseDramaPart>() || witness.GetProperty("SettlementId") == zone.ZoneID)
                && witness.GetStatValue("Hitpoints", 0) > 0 && !FactionManager.IsHostile(witness, player)
                && WorldResourceActions.Nearby(player, witness, zone);
        }

        internal static void AppendChoices(List<ChoiceData> choices)
        {
            var zone = SettlementRuntime.ActiveZone;
            var witness = ConversationManager.Speaker;
            var player = ConversationManager.Listener;
            if (ConversationManager.CurrentNode?.ID != "Start" || !CanAsk(zone, witness, player)) return;
            foreach (var lead in HouseWitnessNotes.ForZone(player, zone))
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
            var lead = HouseWitnessNotes.ForZone(player, zone).FirstOrDefault(l => l.DramaId + ":" + l.NpcId == subject);
            if (lead == null || Matches(witness, lead)) return "directions_unavailable";
            var reply = Reply(zone, witness, lead, out string workArea);
            if (workArea != null) HouseWitnessNotes.RememberWorkArea(player, zone, lead, workArea);
            ConversationManager.CurrentNode = new NodeData {
                ID = "HouseWitnessDirections", Text = reply,
                Choices = new List<ChoiceData> { new ChoiceData { Text = "Thank you.", Target = "Start" } }
            };
            return null;
        }

        internal static string Reply(Zone zone, Entity witness, HouseWitnessLead lead)
            => Reply(zone, witness, lead, out _);

        static string Reply(Zone zone, Entity witness, HouseWitnessLead lead, out string workArea)
        {
            workArea = null;
            var origin = zone.GetEntityCell(witness);
            var eye = witness.GetPart<BrainPart>();
            foreach (var person in zone.GetReadOnlyEntitiesWithPart<HouseDramaPart>())
            {
                if (!Matches(person, lead)) continue;
                if (origin != null && eye != null && !CombatSystem.IsDeathHandled(person)
                    && person.GetStatValue("Hitpoints", 0) > 0
                    && AIHelpers.TryGetVisibleTargetCell(witness, person, zone, eye.SightRadius, out var seen))
                {
                    int dx = seen.X - origin.X, dy = seen.Y - origin.Y;
                    if (dx == 0 && dy == 0) return lead.Name + "? Right here beside me.";
                    return "I can see " + lead.Name + " from here. Look " + SoundingRodPart.Bearing(dx, dy) + " of me.";
                }
                // Members of a household can describe a relative's usual workplace.
                // Read the stationary worker's saved home, never their hidden current cell.
                var home = person.GetPart<BrainPart>();
                if (witness.GetPart<HouseDramaPart>()?.DramaID == lead.DramaId
                    && home?.Staying == true && home.HasStartingCell && zone.InBounds(home.StartingCellX, home.StartingCellY))
                {
                    string northSouth = home.StartingCellY < Zone.Height / 3 ? "north" : home.StartingCellY >= 2 * Zone.Height / 3 ? "south" : "";
                    string eastWest = home.StartingCellX < Zone.Width / 3 ? "west" : home.StartingCellX >= 2 * Zone.Width / 3 ? "east" : "";
                    string quarter = northSouth + eastWest;
                    workArea = quarter.Length == 0 ? "near the middle of the village" : "in the " + quarter + " part of the village";
                    return lead.Name + " usually works " + workArea + ". That's where I'd start looking.";
                }
            }
            return "I haven't seen " + lead.Name + " from here. Try asking someone across the village.";
        }
    }
}
