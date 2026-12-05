using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    internal static class PosyMessageDirections
    {
        internal const string Action = "AskPosyMessageDirections";
        const string Posy = "Overworld.5.9.0", Quest = "MessageForHermit";
        const string Baker = "Baker_Quest", Hermit = "Hermit_Quest";
        const string WhoAsked = "Who wanted to send a message to the hermit?";

        internal static void AppendChoice(List<ChoiceData> choices)
        {
            var subject = Question(ConversationManager.Speaker, ConversationManager.Listener, out string question);
            if (subject == null) return;
            var row = new ChoiceData { Text = question, Actions = new List<ConversationParam> { new ConversationParam { Key = Action, Value = question + "|" + subject.ID } } };
            // Leave the speaker's first authored reply in place. A remembered question should be
            // visible alongside it even at an innkeeper with several pages of services.
            choices.Insert(System.Math.Min(1, choices.Count), row);
        }

        internal static string Ask(Entity speaker, Entity player, string offer)
        {
            var subject = Question(speaker, player, out string question);
            if (subject == null || offer != question + "|" + subject.ID) return "directions_unavailable";
            string back = ConversationManager.CurrentNode.ID;
            ConversationManager.CurrentNode = new NodeData
            {
                ID = "PosyMessageDirections", Text = (question == WhoAsked ? "The worried baker wanted to send it. " : "")
                    + Directions(SettlementRuntime.ActiveZone, speaker, subject),
                Choices = { new ChoiceData { Text = "Thank you.", Target = back } }
            };
            return null;
        }

        static Entity Question(Entity speaker, Entity player, out string question)
        {
            question = null;
            string node = ConversationManager.CurrentNode?.ID;
            bool hermitReply = node == "Received" || node == "Reply";
            if (node != "Start" && node != "Words" && node != "Accepted" && node != "Waiting" && !hermitReply) return null;
            var zone = SettlementRuntime.ActiveZone;
            if (zone?.ZoneID != Posy || speaker == null || player?.HasTag("Player") != true
                || ConversationManager.Speaker != speaker || ConversationManager.Listener != player
                || (StoryletPart.LocalPlayer != null && StoryletPart.LocalPlayer != player)
                || !WorldResourceActions.Nearby(player, speaker, zone) || !Living(speaker) || !Living(player)
                || FactionManager.IsHostile(speaker, player)) return null;
            var manager = WorldLocationContext.For(zone);
            if (manager?.ActiveZone != zone || !manager.CachedZones.TryGetValue(Posy, out var current) || current != zone
                || manager.WorldMap?.GetPOI(5, 9) is not { Type: POIType.Village, Name: "Posy" }
                || VillagePopulationBuilder.PickVillageQuest(Posy) != Quest) return null;

            var localConversation = speaker.GetPart<ConversationPart>();
            if (localConversation == null || localConversation.ParentEntity != speaker
                || localConversation.ConversationID != ConversationManager.CurrentConversation?.ID
                || !speaker.HasTag("Creature") || !speaker.HasPart<BrainPart>()) return null;
            bool isBaker = localConversation.ConversationID == Baker;
            bool isHermit = localConversation.ConversationID == Hermit;
            if (!isBaker && !isHermit && !LocalWitness(speaker, manager, localConversation.ConversationID)) return null;
            if ((hermitReply && !isHermit) || (node != "Start" && !hermitReply && !isBaker)) return null;
            var ledger = StoryletPart.Current;
            if (ledger == null || ledger.IsQuestCompleted(Quest)) return null;
            var closure = ledger.GetClosure(Quest);
            bool active = ledger.IsQuestActive(Quest);
            var baker = FindRole(zone, Baker);
            if (baker == null || (isBaker && speaker != baker)
                || (active && !string.IsNullOrEmpty(closure?.GiverId) && (closure.GiverId != baker.ID || closure.Where != Posy))) return null;

            if (!active && !isBaker)
            {
                bool releasedHere = closure?.State == ClosureState.Refused && closure.Spoken && closure.Where == Posy && closure.GiverId == baker.ID;
                if (isHermit || node != "Start" || !(releasedHere || RegionalTravelNotes.HasWorkLead(player, Posy, "Posy", Quest))) return null;
                question = releasedHere ? "Where would I find the baker again?" : WhoAsked;
                return baker;
            }

            var hermit = FindRole(zone, Hermit);
            if (isHermit && speaker != hermit) return null;
            bool delivered = NarrativeStatePart.Current?.GetFact("hermit_message_delivered") >= 1;
            if (active && (ConversationPredicates.Evaluate("IfQuestStage", speaker, player, Quest + ":report") || delivered))
            {
                if (isBaker || (node != "Start" && !hermitReply)) return null;
                question = "Where would I find the baker again?";
                return baker;
            }
            if (isHermit || (active && !ConversationPredicates.Evaluate("IfQuestStage", speaker, player, Quest + ":deliver"))) return null;
            if (!active && node != "Start" && node != "Words") return null;
            question = isBaker ? "Where would I look for him?" : "Where would I look for the hermit?";
            return hermit;
        }

        static bool LocalWitness(Entity speaker, OverworldZoneManager manager, string conversation)
        {
            var household = speaker.GetPart<HouseDramaPart>();
            if (household != null)
            {
                if (household.ParentEntity != speaker || household.HomeZone != Posy || household.IsTravelling
                    || string.IsNullOrEmpty(household.DramaID) || string.IsNullOrEmpty(household.NpcId)) return false;
                var role = HouseDramaLoader.Get(household.DramaID)?.GetNpc(household.NpcId);
                if (role == null || !role.Alive || role.Role != household.NpcRole) return false;
                if (conversation == $"Drama_{household.DramaID}_{role.Role}") return true;
                // Households without an authored conversation retain the resident's ordinary speech.
            }
            else if (speaker.GetProperty("SettlementId") != Posy) return false;

            if (speaker.BlueprintName == "Elder" && conversation == "Elder_Well_1") return true;
            return manager.Factory != null && speaker.BlueprintName != null
                && manager.Factory.Blueprints.TryGetValue(speaker.BlueprintName, out var blueprint)
                && blueprint.Parts.TryGetValue("Conversation", out var part)
                && part.TryGetValue("ConversationID", out var authored) && authored == conversation;
        }

        static bool Living(Entity actor) => actor != null && actor.GetStatValue("Hitpoints", 0) > 0 && !CombatSystem.IsDeathHandled(actor);

        static Entity FindRole(Zone zone, string role)
        {
            Entity result = null;
            foreach (var local in zone.GetReadOnlyEntitiesWithPart<ConversationPart>())
            {
                if (local.GetPart<ConversationPart>()?.ConversationID != role || local.GetProperty("SettlementId") != Posy) continue;
                if (result != null || !Living(local) || local.BlueprintName != "Villager" || !local.HasTag("Creature")
                    || !WorldResourceActions.Ground(local, zone) || local.GetPart<ConversationPart>().ParentEntity != local
                    || local.Parts.OfType<ConversationPart>().Count() != 1) return null;
                var beacon = local.GetPart<QuestBeaconPart>();
                var render = local.GetPart<RenderPart>();
                if (render?.ParentEntity != local || render.RenderString != (role == Baker ? "b" : "h")
                    || (role == Baker ? beacon?.ParentEntity != local || beacon.Quest != Quest || local.Parts.OfType<QuestBeaconPart>().Count() != 1
                                      : beacon != null)) return null;
                result = local;
            }
            return result;
        }

        static string Directions(Zone zone, Entity speaker, Entity subject)
        {
            bool baker = subject.GetPart<ConversationPart>().ConversationID == Baker;
            string who = baker ? "the worried baker" : "the hermit";
            string name = baker ? "The worried baker" : "The hermit";
            var seen = zone.GetEntityCell(subject);
            if (HouseDramaPart.CanWitness(speaker, subject, seen))
            {
                var eye = zone.GetEntityCell(speaker);
                int dx = seen.X - eye.X, dy = seen.Y - eye.Y;
                return dx == 0 && dy == 0 ? name + " is right beside me." : "I can see " + who + " " + SoundingRodPart.Bearing(dx, dy) + " of me.";
            }
            // This is the indoor station the resident returns to when idle, independent of their hidden position today.
            var brain = subject.GetPart<BrainPart>();
            if (brain?.ParentEntity != subject || !brain.Staying || !brain.HasStartingCell || brain.PartyLeader != null
                || subject.HasEffect<RecruitedEffect>()
                || brain.CurrentZone != zone || zone.GetCell(brain.StartingCellX, brain.StartingCellY)?.IsInterior != true)
                return name + " lives here in Posy. I couldn't tell you where to look today.";
            var wells = zone.GetReadOnlyEntitiesWithPart<WellPart>().Where(w => w.BlueprintName == "Well"
                && w.GetPart<WellPart>().ParentEntity == w && WorldResourceActions.Ground(w, zone)).Take(2).ToArray();
            string area = HouseWitnessDirections.VillageArea(brain.StartingCellX, brain.StartingCellY);
            if (wells.Length == 1)
            {
                var well = zone.GetEntityCell(wells[0]);
                int dx = brain.StartingCellX - well.X, dy = brain.StartingCellY - well.Y;
                area = dx == 0 && dy == 0 ? "near the well" : SoundingRodPart.Bearing(dx, dy) + " of the well";
            }
            return "For " + who + ", I'd try the houses " + area + ".";
        }
    }
}
