using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    internal static class TallyCarriageForm
    {
        internal const string Action = "DiscussTallyCarriageForm";
        const string Show = "TallyForm", Clause = "TallyClause", Posts = "TallyPosts";

        static bool AtScribe(Entity scribe, Entity reader)
        {
            var zone = SettlementRuntime.ActiveZone;
            if (zone?.ZoneID != TallyCompositionPlan.ZoneID || scribe?.BlueprintName != "Scribe"
                || scribe.GetProperty("SettlementId") != zone.ZoneID || scribe.GetTag("Faction") != ConcordAccount.Faction
                || scribe.GetPart<ConversationPart>()?.ConversationID != "Scribe_1" || reader?.HasTag("Player") != true
                || ConversationManager.CurrentConversation?.ID != "Scribe_1"
                || ConversationManager.Speaker != scribe || ConversationManager.Listener != reader
                || !WorldResourceActions.Nearby(reader, scribe, zone)
                || scribe.GetStatValue("Hitpoints") <= 0 || CombatSystem.IsDeathHandled(scribe)
                || FactionManager.IsHostile(scribe, reader)) return false;
            var manager = WorldLocationContext.For(zone);
            var (x, y, _) = WorldMap.FromZoneID(zone.ZoneID);
            return manager?.ActiveZone == zone && AreaCompositionScope.IsTallySite(manager.WorldMap?.GetPOI(x, y));
        }

        static bool IsForm(Entity reader, Entity item) => item?.BlueprintName == "Codex06"
            && item.GetPart<ReadableDocumentPart>() is { DocumentId: "codex-06" } document
            && document.ParentEntity == item && WorldResourceActions.Carried(reader, item, single: false);

        internal static void AppendChoice(List<ChoiceData> choices)
        {
            var reader = ConversationManager.Listener;
            string node = ConversationManager.CurrentNode?.ID;
            if (node == null || !AtScribe(ConversationManager.Speaker, reader)) return;
            if (node == "Start")
            {
                var form = reader.GetPart<InventoryPart>()?.Objects.FirstOrDefault(item => IsForm(reader, item));
                if (form != null)
                    AddChoice(choices, "Show the scribe my copy of the standard carriage form.", Show, Uri.EscapeDataString(form.ID));
                return;
            }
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

        internal static string Open(Entity scribe, Entity reader, string requested)
        {
            var parts = requested?.Split('|');
            if (parts?.Length != 2 || !AtScribe(scribe, reader)
                || !IsForm(reader, WorldResourceActions.ExactCarried(reader, parts[1]))) return "form_unavailable";
            string node = ConversationManager.CurrentNode?.ID;
            string text;
            switch (parts[0])
            {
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
                : string.Join(" ", directions) + " Take the goods along. You can hear the rate and the travel time before deciding whether to send them.";
        }
    }
}
