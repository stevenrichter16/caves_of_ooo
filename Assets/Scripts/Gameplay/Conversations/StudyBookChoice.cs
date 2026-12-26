using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    // Per-conversation choices. An authored node is shared by all speakers.
    internal sealed class StudyBookChoice : ChoiceData
    {
        readonly Entity item;
        readonly RepairMethodId lesson;
        readonly string id, title, knowledge, skill;

        StudyBookChoice(ChoiceData template, RepairMethodId lesson, Entity item)
        {
            this.item = item;
            this.lesson = lesson;
            id = item.ID;
            title = item.GetDisplayName(false);
            var book = item.GetPart<GrimoirePart>();
            knowledge = book.KnowledgeProperty;
            skill = book.SkillClassName;

            bool copy = lesson == RepairMethodId.None;
            Text = copy ? "Copy " + title + "."
                : GrimoirePart.IsBlankCopy(item) ? "Write the steps in the " + title + " and leave it."
                : "Walk through it and leave the " + title + ".";
            Target = template.Target;
            Predicates = template.Predicates;
            var action = template.Actions[0];
            Actions = new List<ConversationParam> { new ConversationParam
                { Key = action.Key, Value = copy ? id : action.Value + ":" + id } };
        }

        internal bool IsCurrent(Entity player)
        {
            if (Find(player, lesson, id) != item || title != item.GetDisplayName(false)) return false;
            var book = item.GetPart<GrimoirePart>();
            return knowledge == book.KnowledgeProperty && skill == book.SkillClassName;
        }

        internal static bool Expand(List<ChoiceData> choices, ChoiceData template, Entity player)
        {
            if (template?.Actions?.Count != 1) return false;
            var action = template.Actions[0];
            RepairMethodId lesson;
            if (action.Key == "CopyGrimoire" && string.IsNullOrEmpty(action.Value))
                lesson = RepairMethodId.None;
            else if (action.Key == "ResolveSettlementSite" && action.Value == "VillageOven:TeachBaker")
                lesson = RepairMethodId.TeachBaker;
            else if (action.Key == "ResolveSettlementSite" && action.Value == "VillageLantern:TeachWarden")
                lesson = RepairMethodId.TeachWarden;
            else return false;

            foreach (var candidate in Eligible(player, lesson))
                choices.Add(new StudyBookChoice(template, lesson, candidate));
            return true;
        }

        internal static Entity Find(Entity player, RepairMethodId lesson, string id = null)
        {
            foreach (var candidate in Eligible(player, lesson))
                if (string.IsNullOrEmpty(id) || candidate.ID == id) return candidate;
            return null;
        }

        static IEnumerable<Entity> Eligible(Entity player, RepairMethodId lesson)
        {
            var pack = player?.GetPart<InventoryPart>();
            if (pack == null) yield break;
            foreach (var candidate in pack.Objects)
            {
                var book = candidate?.GetPart<GrimoirePart>();
                if (book == null || book.ParentEntity != candidate || !pack.CanConsumeOne(candidate)
                    || LocalPorterReservationPart.Blocks(candidate) || !WorldResourceActions.Carried(player, candidate, false))
                    continue;

                if (lesson == RepairMethodId.None)
                {
                    if (candidate.HasTag("Grimoire") && !candidate.HasTag("GrimoireCopy")
                        && candidate.BlueprintName != "GrimoireCopy"
                        && (!string.IsNullOrEmpty(book.KnowledgeProperty) || !string.IsNullOrEmpty(book.SkillClassName)))
                        yield return candidate;
                    continue;
                }

                string topic = lesson == RepairMethodId.TeachBaker ? SettlementSiteDefinitions.OvenKnowledgeProperty
                    : lesson == RepairMethodId.TeachWarden ? SettlementSiteDefinitions.LanternKnowledgeProperty : null;
                if (topic != null && candidate.BlueprintName == "GrimoireCopy" && candidate.HasTag("GrimoireCopy")
                    && string.IsNullOrEmpty(book.SkillClassName)
                    && (GrimoirePart.IsBlankCopy(candidate) || book.KnowledgeProperty == topic))
                    yield return candidate;
            }
        }
    }
}
