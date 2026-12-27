using System.Collections.Generic;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    // A conversation is another way into the recipient's normal actions.
    // Never bind a selection to a later speaker or a different request.
    internal sealed class RegionalWorkChoice : ChoiceData
    {
        private readonly RegionalRequestPart request;
        private readonly Entity visitor;
        private readonly Zone zone;
        private readonly string instance, verb;
        internal readonly string Tag;

        private RegionalWorkChoice(RegionalRequestPart owner, Entity actor, string text, string tag, string action = null)
        {
            request = owner;
            zone = owner.ParentEntity.SpatialZone;
            visitor = actor;
            instance = owner.InstanceId;
            Text = text;
            Tag = tag;
            verb = action;
        }

        private static bool Here(RegionalRequestPart owner, Entity speaker, Entity actor, Zone place)
            => speaker != null && actor != null && place != null && place == SettlementRuntime.ActiveZone
                && place == WorldLocationContext.For(place)?.ActiveZone
                && owner?.ParentEntity == speaker && speaker.GetPart<RegionalRequestPart>() == owner
                && speaker.GetPart<ConversationPart>()?.ConversationID == ConversationManager.CurrentConversation?.ID
                && RouteWorkMenu.ActorReady(actor, place) && RouteWorkMenu.ActorReady(speaker, place)
                && WorldResourceActions.Nearby(actor, speaker, place)
                && WorldResourceActions.DisclosedGroundOccupant(speaker, place, place.GetEntityCell(speaker))
                && owner.CanAct(actor, place, "read");

        internal static void Append(List<ChoiceData> choices, Entity speaker, Entity actor)
        {
            if (speaker?.GetPart<RegionalRequestPart>() is not { } owner || !Here(owner, speaker, actor, speaker.SpatialZone))
                return;
            var state = owner.GetCueState(actor, speaker.SpatialZone);
            if (state == QuestCueState.None) return;
            string title = RegionalSituations.Find(owner.DefinitionId).Title;
            choices.Add(new RegionalWorkChoice(owner, actor, title, owner.Accepted ? "[Active]" : "[Work]"));
        }

        private static NodeData Reply(string text)
        {
            var node = new NodeData { ID = "RegionalWork", Text = text };
            node.Choices.Add(new ChoiceData { Text = "Back to other matters.", Target = "Start" });
            return node;
        }

        internal NodeData Answer(Entity speaker, Entity actor)
        {
            if (actor != visitor || request.InstanceId != instance || !Here(request, speaker, actor, zone))
                return null;

            if (verb != null)
            {
                if (!request.CanAct(actor, zone, verb) || !request.TryAct(actor, zone, verb))
                    return Reply("The exchange fell through. Check the request again.");
                if (verb == "release")
                    return Reply("Released. No goods or payment changed hands.");
                if (verb == "deliver")
                    return Reply(actor.GetProperty(RegionalSituationNotes.NoteKey(instance), "Delivered. See your field notes."));
            }
            string terms = request.TalkTerms(actor, zone, out string deliver);
            if (terms == null) return null;
            var offer = Reply((verb == "accept" ? "Accepted. Recorded in your field notes.\n" : "") + terms);
            if (request.Accepted)
            {
                if (deliver != null)
                    offer.Choices.Add(new RegionalWorkChoice(request, actor, deliver, "[Hand over]", "deliver"));
                offer.Choices.Add(new RegionalWorkChoice(request, actor, "Release this request.", "[Cancel]", "release"));
            }
            else if (request.CanAct(actor, zone, "accept"))
                offer.Choices.Add(new RegionalWorkChoice(request, actor, "Accept this request.", "[Work]", "accept"));
            return offer;
        }
    }
}
