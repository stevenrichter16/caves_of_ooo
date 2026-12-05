using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    internal static class TallyCarriageForm
    {
        internal const string Action = "DiscussTallyCarriageForm";
        const string Show = "TallyForm", Clause = "TallyClause", Posts = "TallyPosts", Refer = "TallyCopyist";

        static bool AtDesk(Entity speaker, Entity reader)
        {
            var zone = SettlementRuntime.ActiveZone;
            if (zone?.ZoneID != TallyCompositionPlan.ZoneID || speaker == null || reader?.HasTag("Player") != true
                || ConversationManager.CurrentConversation == null
                || ConversationManager.CurrentConversation.ID != speaker.GetPart<ConversationPart>()?.ConversationID
                || ConversationManager.Speaker != speaker || ConversationManager.Listener != reader
                || !WorldResourceActions.Nearby(reader, speaker, zone)
                || speaker.GetStatValue("Hitpoints") <= 0 || CombatSystem.IsDeathHandled(speaker)
                || FactionManager.IsHostile(speaker, reader)) return false;
            var manager = WorldLocationContext.For(zone);
            var (x, y, _) = WorldMap.FromZoneID(zone.ZoneID);
            return manager?.ActiveZone == zone && AreaCompositionScope.IsTallySite(manager.WorldMap?.GetPOI(x, y));
        }

        static bool ConcordResident(Entity person) => person.GetProperty("SettlementId") == TallyCompositionPlan.ZoneID
            && person.GetTag("Faction") == ConcordAccount.Faction && !person.HasPart<HouseDramaPart>();

        static bool IsCopyist(Entity person) => person.BlueprintName == "Scribe" && ConcordResident(person)
            && person.GetPart<ConversationPart>()?.ConversationID == "Scribe_1";

        static bool CanRefer(Entity speaker)
        {
            string conversation = speaker.GetPart<ConversationPart>()?.ConversationID;
            if (speaker.GetPart<HouseDramaPart>() is { } house)
            {
                return speaker.BlueprintName == "Scribe" && house.HomeZone == TallyCompositionPlan.ZoneID
                    && !house.IsTravelling && house.DramaID == "Vex" && house.NpcRole == "SilencedHelper"
                    && house.NpcId == "sael" && conversation == "Drama_Vex_SilencedHelper";
            }
            return speaker.BlueprintName == "Quartermaster" && conversation == "Quartermaster_1" && ConcordResident(speaker);
        }

        static Entity FindCopyist(Zone town, Entity reader)
        {
            var matches = town.GetReadOnlyEntitiesWithPart<ConversationPart>().Where(person => IsCopyist(person)
                && WorldResourceActions.Ground(person, town) && person.GetStatValue("Hitpoints") > 0
                && !CombatSystem.IsDeathHandled(person) && !FactionManager.IsHostile(person, reader)).Take(2).ToArray();
            return matches.Length == 1 ? matches[0] : null;
        }

        static string Referral(Entity copyist, Zone town)
        {
            string name = copyist.GetProperty("LocalPersonalName");
            string reply = string.IsNullOrWhiteSpace(name) ? "Ask the town copyist, the scribe who copies grimoires."
                : "Ask " + name + ", the town copyist. That's who copies grimoires here.";
            // A resident can describe a colleague's usual workplace without seeing where they are now.
            var brain = copyist.GetPart<BrainPart>();
            if (brain?.Staying == true && brain.HasStartingCell && brain.PartyLeader == null
                && town.GetCell(brain.StartingCellX, brain.StartingCellY)?.IsInterior == true)
                reply += " The copyist usually works " + HouseWitnessDirections.VillageArea(brain.StartingCellX, brain.StartingCellY) + ".";
            return reply;
        }

        static bool IsForm(Entity reader, Entity item) => item?.BlueprintName == "Codex06"
            && item.GetPart<ReadableDocumentPart>() is { DocumentId: "codex-06" } document
            && document.ParentEntity == item && WorldResourceActions.Carried(reader, item, single: false);

        internal static void AppendChoice(List<ChoiceData> choices)
        {
            var reader = ConversationManager.Listener;
            string node = ConversationManager.CurrentNode?.ID;
            var speaker = ConversationManager.Speaker;
            if (node == null || !AtDesk(speaker, reader)) return;
            bool official = IsCopyist(speaker);
            if (node == "Start")
            {
                if (!official && !CanRefer(speaker)) return;
                var form = reader.GetPart<InventoryPart>()?.Objects.FirstOrDefault(item => IsForm(reader, item));
                if (form == null) return;
                if (official)
                    AddChoice(choices, "Show the scribe my copy of the standard carriage form.", Show, Uri.EscapeDataString(form.ID));
                else if (FindCopyist(SettlementRuntime.ActiveZone, reader) != null)
                    AddChoice(choices, "Who in Tally can look at this carriage form?", Refer, Uri.EscapeDataString(form.ID));
                return;
            }
            if (!official) return;
            var parts = node.Split('|');
            if (parts.Length != 2 || (parts[0] != Show && parts[0] != Clause)
                || !IsForm(reader, WorldResourceActions.ExactCarried(reader, parts[1]))) return;
            if (parts[0] == Show)
                AddChoice(choices, "What was scraped out of clause eight?", Clause, parts[1]);
            AddChoice(choices, "Where can I get a rate for a parcel?", Posts, parts[1]);
        }

        static void AddChoice(List<ChoiceData> choices, string text, string next, string id)
        {
            var row = new ChoiceData { Text = text, Target = "", Actions = new List<ConversationParam>
                { new ConversationParam { Key = Action, Value = next + "|" + id } } };
            int exit = choices.FindIndex(choice => choice.Target == "End" || choice.Target == "Start");
            choices.Insert(exit < 0 ? choices.Count : exit, row);
        }

        internal static string Open(Entity speaker, Entity reader, string requested)
        {
            var parts = requested?.Split('|');
            if (parts?.Length != 2 || !AtDesk(speaker, reader)
                || !IsForm(reader, WorldResourceActions.ExactCarried(reader, parts[1]))) return "form_unavailable";
            string node = ConversationManager.CurrentNode?.ID;
            if (parts[0] != Refer && !IsCopyist(speaker)) return "form_unavailable";
            string text;
            switch (parts[0])
            {
                case Refer when node == "Start" && CanRefer(speaker):
                    var town = SettlementRuntime.ActiveZone;
                    var copyist = FindCopyist(town, reader);
                    if (copyist == null) return "form_unavailable";
                    text = Referral(copyist, town);
                    break;
                case Show when node == "Start":
                    text = "The scribe looks over the form in your hands. “Sixth revision. The signature line is still blank. What would you like to ask?”";
                    break;
                case Clause when node == Show + "|" + parts[1]:
                    text = "The scribe runs a finger down the margin to the patch of smooth vellum, then back up to the first clause. “For the eighth, we refer the reader to the first. The rate is the rate.”";
                    break;
                case Posts when node == Show + "|" + parts[1] || node == Clause + "|" + parts[1]:
                    text = DescribePosts(WorldLocationContext.For(SettlementRuntime.ActiveZone).WorldMap);
                    break;
                default: return "form_unavailable";
            }
            var page = new NodeData { ID = requested, Text = text };
            page.Choices.Add(new ChoiceData { Text = "Put the form away.", Target = "Start" });
            page.Choices.Add(new ChoiceData { Text = "Farewell.", Target = "End" });
            ConversationManager.CurrentNode = page;
            return null;
        }

        static string DescribePosts(WorldMap map)
        {
            var directions = new List<string>();
            foreach (var post in ConcordCarriage.Posts)
            {
                var poi = map.GetPOI(post.X, post.Y);
                if (poi?.Type != POIType.Village || poi.Profile != post.Profile || poi.Name != post.Name
                    || poi.Faction != ConcordAccount.Faction) continue;
                if (post.Profile != "PruningPost" && post.Profile != ConcordCarriage.LastCounterProfile) continue;
                string role = post.Profile == "PruningPost" ? "the factor" : "the envoy";
                directions.Add("At " + post.Name + " (world map " + post.X + "," + post.Y + "), look for " + role + ".");
            }
            return directions.Count == 0 ? "I have no parcel post to direct you to."
                : string.Join(" ", directions) + " Take the goods along and ask for the rate and travel time before you decide.";
        }
    }
}
