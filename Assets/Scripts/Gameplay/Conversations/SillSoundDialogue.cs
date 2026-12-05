using System.Collections.Generic;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    internal static class SillSoundDialogue
    {
        // This is a conversation with Sill's residents. The same dialogue assets are
        // used by speakers elsewhere; a remembered line alone cannot authorize a filing.
        internal static bool Available(Entity speaker, Entity player, string topic)
        {
            var zone = SettlementRuntime.ActiveZone;
            if (zone?.ZoneID != SillCourtComposition.ZoneID || player?.HasTag("Player") != true
                || speaker == null || ConversationManager.Speaker != speaker || ConversationManager.Listener != player
                || (StoryletPart.LocalPlayer != null && StoryletPart.LocalPlayer != player)
                || !WorldResourceActions.Nearby(player, speaker, zone) || !SecondExplorationActions.Live(speaker)
                || FactionManager.IsHostile(speaker, player)) return false;
            var manager = WorldLocationContext.For(zone);
            var part = speaker.GetPart<ConversationPart>();
            if (manager?.ActiveZone != zone || !manager.CachedZones.TryGetValue(zone.ZoneID, out var cached) || cached != zone
                || !SillCourtComposition.MatchesSite(manager, zone.ZoneID) || part?.ParentEntity != speaker
                || part.ConversationID != ConversationManager.CurrentConversation?.ID) return false;

            string node = ConversationManager.CurrentNode?.ID;
            bool heardAtSill = (NarrativeStatePart.Current?.GetFact("sill_sari_heard") ?? 0) > 0;
            if (topic == "elder" || topic == "scribe-directions")
                return heardAtSill && speaker.BlueprintName == "Elder" && speaker.GetProperty("SettlementId") == zone.ZoneID
                    && speaker.HasTag("Creature") && speaker.HasPart<BrainPart>() && FactionManager.GetFaction(speaker) == "Villagers"
                    && (part.ConversationID == "Elder_1" || part.ConversationID == "Elder_Well_1")
                    && (topic == "elder" ? node == "Start" : node == "SillRiverStory" && ScribeToVisit(player, zone, manager) != null);

            if (topic == "house-referral")
            {
                var house = speaker.GetPart<HouseDramaPart>();
                if (node != "Start" || house?.DramaID != "Vex" || house.ParentEntity != speaker || house.IsTravelling
                    || !((speaker.BlueprintName, house.NpcId, house.NpcRole, part.ConversationID) is
                        ("Elder", "theron", "DiminishedHead", "Drama_Vex_DiminishedHead") or
                        ("Scribe", "sael", "SilencedHelper", "Drama_Vex_SilencedHelper"))
                    || !HouseWitnessDirections.IsResident(speaker, zone) || VexTestimony.Household(house) != zone.ZoneID)
                    return false;
                var scribe = ScribeToVisit(player, zone, manager);
                return scribe != null && (heardAtSill && SillSoundAccount.CanBegin(player)
                    || SillSoundAccount.IsOpenFor(player, scribe) || SillSoundAccount.IsFiledWith(player, scribe));
            }

            if (part.ConversationID != "Scribe_1" || CivilianAidPart.FindSillScribe(zone, manager) != speaker) return false;
            return topic switch
            {
                "offer" => node == "Start" && heardAtSill && SillSoundAccount.CanBegin(player, speaker),
                "begin" => node == "AboutTheSound" && heardAtSill && SillSoundAccount.CanBegin(player, speaker),
                "waiting" => node == "Start" && SillSoundAccount.IsOpenFor(player, speaker) && !SillSoundAccount.CanFile(player, speaker),
                "report" => node == "Start" && SillSoundAccount.CanFile(player, speaker),
                "file" => node == "SoundToFile" && SillSoundAccount.CanFile(player, speaker),
                "read" => node == "Start" && SillSoundAccount.IsFiledWith(player, speaker),
                _ => false
            };
        }

        internal static string Select(Entity speaker, Entity player, string topic)
        {
            if (!Available(speaker, player, topic)) return "account_unavailable";
            switch (topic)
            {
                case "elder":
                    var story = new NodeData { ID = "SillRiverStory", Text = "In the old river story six swung the axe and one held back. A piece of the tree slipped into the water. Sari, sari, goes the story. We tell the children to come inside when they hear it. I couldn't tell you what made the sound this time." };
                    story.Choices.Add(new ChoiceData { Text = "Who would keep an account of it here?",
                        Predicates = new List<ConversationParam> { new ConversationParam { Key = "IfSillSoundDialogue", Value = "scribe-directions" } },
                        Actions = new List<ConversationParam> { new ConversationParam { Key = "SillSoundDialogue", Value = "scribe-directions" } } });
                    Show(story);
                    break;
                case "house-referral":
                case "scribe-directions":
                    var town = speaker.SpatialZone;
                    var scribe = ScribeToVisit(player, town, WorldLocationContext.For(town));
                    Show(new NodeData { ID = "SillScribeDirections", Text = Directions(speaker, scribe, town) });
                    break;
                case "begin":
                    if (!SillSoundAccount.Begin(player, speaker)) return "account_unavailable";
                    break;
                case "report":
                    var report = new NodeData { ID = "SoundToFile", Text = "The scribe turns to a clean line. Your field note reads: “" + SillSoundAccount.Observation(player) + "”" };
                    report.Choices.Add(new ChoiceData { Text = "Yes. Put that down as my account.",
                        Actions = new List<ConversationParam> { new ConversationParam { Key = "SillSoundDialogue", Value = "file" } } });
                    Show(report, "I'll keep it to myself for now.");
                    break;
                case "file":
                    if (!SillSoundAccount.File(player, speaker)) return "account_unavailable";
                    ShowEntry(player);
                    break;
                case "read":
                    ShowEntry(player);
                    break;
            }
            return null;
        }

        private static void ShowEntry(Entity player)
        {
            Show(new NodeData { ID = "SillSoundEntry", Text = "The scribe reads your entry aloud. “" + SillSoundAccount.Observation(player)
                + "” Beneath it, in smaller letters: “The traveler heard this. The voice is unknown.”" });
        }

        private static void Show(NodeData page, string back = "Thank you.")
        {
            page.Choices.Add(new ChoiceData { Text = back, Target = "Start" });
            ConversationManager.CurrentNode = page;
        }

        private static Entity ScribeToVisit(Entity player, Zone zone, OverworldZoneManager manager)
        {
            var scribe = CivilianAidPart.FindSillScribe(zone, manager);
            return SecondExplorationActions.Live(scribe) && !FactionManager.IsHostile(scribe, player) ? scribe : null;
        }

        private static string Directions(Entity speaker, Entity scribe, Zone zone)
        {
            string lead = "Ask " + scribe.GetProperty("LocalPersonalName") + ", our scribe. ";
            var cell = zone.GetEntityCell(scribe);
            if (HouseDramaPart.CanWitness(speaker, scribe, cell))
            {
                var here = zone.GetEntityCell(speaker);
                return lead + (cell == here ? "Right here with us." : "I can see the scribe " + SoundingRodPart.Bearing(cell.X - here.X, cell.Y - here.Y) + " of here.");
            }
            var home = scribe.GetPart<BrainPart>();
            if (home.Staying && home.HasStartingCell && home.CurrentZone == zone && home.PartyLeader == null
                && !scribe.HasEffect<RecruitedEffect>() && zone.GetCell(home.StartingCellX, home.StartingCellY)?.IsInterior == true)
                return lead + "I'd try the houses " + HouseWitnessDirections.VillageArea(home.StartingCellX, home.StartingCellY) + ".";
            return lead + "I couldn't say where in town to look today.";
        }
    }
}
