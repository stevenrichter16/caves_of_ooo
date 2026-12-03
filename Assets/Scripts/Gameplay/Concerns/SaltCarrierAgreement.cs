using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Concerns
{
    public static class SaltCarrierAgreement
    {
        public const string Action = "SaltCarrierAgreement";
        public const string ConcernId = "firsttent.clan";
        public const string OfferedFact = "concern.firsttent.clan.carriage.offered";
        public const string PerformedFact = "concern.firsttent.clan.carriage.done";
        public const string SponsorProperty = "SaltCarrierCarriageFor";
        public const string ReceiptProperty = "SaltCarrierCarriageReceipt";
        private const string GuestId = "concernguest:firsttent.clan:host";
        private const string GuestRole = "firsttent.clan|host";
        private static readonly RegionalSituationDefinition Job = RegionalSituations.Find("wellmeet-filters");

        internal const string HostThanks = "She brought the filter sand in, and Wellmeet paid her twelve drams and a piece of fire clay. My clan heard what she did. They have given up their claim on her and left my poles. She keeps what she earned.";

        private static bool Working(Entity player) =>
            NarrativeStatePart.Current != null && NarrativeStatePart.Current.GetFact(PerformedFact) == 0
            && ConcernConversation.StateOf(ConcernRegistry.Get(ConcernId), null, player) == ConcernConversation.State.Working;

        private static bool AvailableResident(Entity speaker, Entity player, Zone zone)
        {
            var manager = WorldLocationContext.For(zone);
            return player != null && !string.IsNullOrEmpty(player.ID) && ReferenceEquals(StoryletPart.LocalPlayer, player)
                && player.HasTag("Player") && speaker != null && speaker != player && speaker.HasTag("Creature")
                && manager != null && manager.CachedZones.TryGetValue(zone.ZoneID, out var live) && ReferenceEquals(live, zone)
                && WorldResourceActions.ActorCurrent(player, zone) && WorldResourceActions.ActorCurrent(speaker, zone)
                && speaker.GetStatValue("Hitpoints") > 0 && player.GetStatValue("Hitpoints") > 0
                && speaker.HasPart<ConversationPart>() && speaker.GetPart<RenderPart>()?.Visible == true
                && zone.GetEntityCell(speaker).IsVisible
                && !FactionManager.IsHostile(speaker, player) && !FactionManager.IsHostile(player, speaker);
        }

        private static bool AtConversation(Entity speaker, Entity player, Zone zone) =>
            AvailableResident(speaker, player, zone) && SpatialQuery.Distance(zone, speaker, player) <= 1;

        internal static bool AtHost(Entity speaker, Entity player) =>
            speaker?.BlueprintName == "TentRightHost" && speaker.SpatialZone?.ZoneID == PlaceSites.ZoneIdOf("the First Tent")
            && AtConversation(speaker, player, speaker.SpatialZone);

        private static bool JobOpen(Entity player)
        {
            var manager = WorldLocationContext.For(player?.SpatialZone);
            return RegionalSituations.SourceAllowed(Job, manager) && RegionalSituations.RecipientMapAllowed(Job, manager)
                && player.GetIntProperty(RegionalSituationNotes.CompletionKey(RegionalSituations.InstanceId(Job, manager.WorldSeed))) == 0;
        }

        private static bool GuestIdentity(Entity carrier) => carrier?.ID == GuestId && carrier.BlueprintName == "Villager"
            && carrier.GetProperty(ConcernWorld.GuestProperty) == GuestRole;

        // Only queried on a direct conversation or a matching merchant action. Use
        // the cached creature index, which includes the guest after a local transfer.
        private static bool UniqueGuest(Entity carrier, Zone zone)
        {
            if (!GuestIdentity(carrier) || WorldLocationContext.For(zone) is not OverworldZoneManager manager) return false;
            var creatures = new List<Entity>();
            foreach (var cached in manager.CachedZones.Values)
            {
                cached.GetEntitiesWithTagNonAlloc("Creature", creatures);
                foreach (var other in creatures)
                    if (!ReferenceEquals(other, carrier) && (other.ID == GuestId || other.GetProperty(ConcernWorld.GuestProperty) == GuestRole))
                        return false;
            }
            return true;
        }

        private static bool InParty(Entity carrier, Entity player)
        {
            var recruited = carrier?.GetEffect<RecruitedEffect>();
            return recruited != null && recruited.Owner == carrier && recruited.Duration != 0 && recruited.Recruiter == player
                && carrier.GetPart<BrainPart>()?.PartyLeader == player && player.GetPart<BrainPart>()?.PartyMembers.Contains(carrier) == true;
        }

        private static bool CanDiscuss(Entity carrier, Entity player)
        {
            return GuestIdentity(carrier) && AtConversation(carrier, player, carrier.SpatialZone) && UniqueGuest(carrier, carrier.SpatialZone);
        }

        private static bool HasReceipt(Entity carrier, Entity player)
        {
            var manager = WorldLocationContext.For(player?.SpatialZone);
            return manager != null && carrier.GetProperty(ReceiptProperty) == RegionalSituations.InstanceId(Job, manager.WorldSeed);
        }

        internal static void AppendHostChoice(NodeData node, Entity host, Entity player)
        {
            if (AtHost(host, player) && Working(player) && JobOpen(player))
                node.Choices.Add(OpenChoice("[What carriage would the clan accept?]", "carriage-offer"));
        }

        internal static void AppendCarrierChoice(List<ChoiceData> choices, Entity carrier, Entity player)
        {
            if (!CanDiscuss(carrier, player)) return;
            if (HasReceipt(carrier, player))
                choices.Add(OpenChoice("[How did the filter-sand run turn out?]", "carriage-worker"));
            else if (NarrativeStatePart.Current?.GetFact(OfferedFact) == 1 && Working(player) && JobOpen(player))
                choices.Add(OpenChoice("[Would you take the Wellmeet filter-sand run?]", "carriage-worker"));
        }

        private static ChoiceData OpenChoice(string text, string node) => new ChoiceData
        {
            Text = text, Target = "", Actions = new List<ConversationParam> {
                new ConversationParam { Key = ConcernConversation.OpenAction, Value = node + "|" + ConcernId } }
        };

        private static NodeData Response(string id, string text, string answer = null, string label = null)
        {
            var node = new NodeData { ID = ConcernConversation.NodePrefix + id + "|" + ConcernId, Text = text };
            if (answer != null)
                node.Choices.Add(new ChoiceData { Text = label, Target = "", Actions = new List<ConversationParam> {
                    new ConversationParam { Key = Action, Value = answer } } });
            node.Choices.Add(new ChoiceData { Text = "[Back]", Target = "Start" });
            return node;
        }

        internal static NodeData BuildNode(string id, Entity speaker, Entity player)
        {
            if (id == "carriage-offer")
            {
                if (!AtHost(speaker, player) || !Working(player) || !JobOpen(player)) return null;
                return Response(id, "My clan will let her go if she finishes a carriage in place of the one she broke. Wellmeet is short a load of filter sand. Its merchant will pay twelve drams and a piece of fire clay to bring the sealed sack in from the pan south of town. If she wants the work, the wage is hers. Bring me word when she has delivered it.",
                    "terms", "[I'll put those terms to her.]");
            }
            if (id != "carriage-worker" || !CanDiscuss(speaker, player)) return null;
            if (HasReceipt(speaker, player))
                return Response(id, "I put that sand into the merchant's hands myself. Twelve drams and a piece of fire clay for my run. I earned them.");
            if (!Working(player) || NarrativeStatePart.Current.GetFact(OfferedFact) != 1 || !JobOpen(player)) return null;
            if (!InParty(speaker, player))
                return Response(id, "That is a road for two. Ask me to travel with you first, and then we'll talk about whose work it is.");
            if (speaker.GetProperty(SponsorProperty) == player.ID)
                return Response(id, "I agreed to carry the sack. Ask the Wellmeet merchant about the job, then put the sealed filter sand in my pack and stand with me when I hand it over. The wage is mine.",
                    "withdraw", "[Let's leave that job open instead.]");
            return Response(id, "I know that pan. I'll take the road with you and carry the sealed sack. I want the merchant to see who brought it in. The twelve drams and the clay come to me. Will you tell my host those were my terms?",
                "agree", "[Yes. You carry it and collect the wage.]");
        }

        public static string Answer(Entity speaker, Entity player, string answer)
        {
            if (!Working(player) || !JobOpen(player)) return "carriage_unavailable";
            if (answer == "terms" && AtHost(speaker, player))
            {
                NarrativeStatePart.Current.SetFact(OfferedFact, 1);
                ConversationManager.CurrentNode = Response("carriage-heard", "Ask her yourself. She must agree to the road and to its wage.");
                return null;
            }
            if (NarrativeStatePart.Current.GetFact(OfferedFact) != 1 || !CanDiscuss(speaker, player) || !InParty(speaker, player))
                return "carrier_unavailable";
            if (answer == "agree" && string.IsNullOrEmpty(speaker.GetProperty(SponsorProperty)))
            {
                speaker.Properties[SponsorProperty] = player.ID;
                ConversationManager.CurrentNode = Response("carriage-agreed", "Then it's my run. Speak to the merchant at Wellmeet. Give me the sealed sack when we find it, and come to the counter with me.");
                return null;
            }
            if (answer == "withdraw" && speaker.GetProperty(SponsorProperty) == player.ID)
            {
                speaker.Properties.Remove(SponsorProperty);
                ConversationManager.CurrentNode = Response("carriage-withdrawn", "Very well. I won't lay claim to that run.");
                return null;
            }
            return "carriage_terms_changed";
        }

        public static Entity TryGetLocalRecruit(Entity player, Entity merchant, Zone zone)
        {
            if (zone?.ZoneID != Job.RecipientZoneId || !AtConversation(merchant, player, zone)
                || !ReferenceEquals(RegionalSituations.Recipient(zone, Job), merchant)) return null;
            var party = player.GetPart<BrainPart>()?.PartyMembers;
            if (party == null) return null;
            foreach (var member in party)
            {
                if (GuestIdentity(member) && member.SpatialZone == zone && InParty(member, player)
                    && AvailableResident(member, player, zone) && SpatialQuery.Distance(zone, member, merchant) <= 1
                    && UniqueGuest(member, zone))
                    return member;
            }
            return null;
        }

        public static Entity TryGetWillingCarrier(Entity player, Entity merchant, Zone zone)
        {
            if (NarrativeStatePart.Current?.GetFact(OfferedFact) != 1 || !Working(player)) return null;
            var carrier = TryGetLocalRecruit(player, merchant, zone);
            return carrier != null && carrier.GetProperty(SponsorProperty) == player.ID
                && string.IsNullOrEmpty(carrier.GetProperty(ReceiptProperty)) ? carrier : null;
        }

        public static bool RecordPerformed(InventoryTransaction tx, Entity player, Entity carrier, string requestInstance)
        {
            var zone = player?.SpatialZone;
            var manager = WorldLocationContext.For(zone);
            if (tx == null || manager == null || zone.ZoneID != Job.RecipientZoneId || carrier == null
                || requestInstance != RegionalSituations.InstanceId(Job, manager.WorldSeed)) return false;
            var merchant = RegionalSituations.Recipient(zone, Job);
            var narrative = NarrativeStatePart.Current;
            if (!ReferenceEquals(TryGetWillingCarrier(player, merchant, zone), carrier)) return false;
            tx.BeforeCommit(() => ReferenceEquals(NarrativeStatePart.Current, narrative)
                && ReferenceEquals(TryGetWillingCarrier(player, merchant, zone), carrier));
            tx.ApplyAtCommit(() =>
            {
                carrier.Properties[ReceiptProperty] = requestInstance;
                narrative.SetFact(PerformedFact, 1);
            }, () =>
            {
                carrier.Properties.Remove(ReceiptProperty);
                narrative.ClearFact(PerformedFact);
            });
            return true;
        }

        internal static bool ReportingCarriage(ConcernData concern)
        {
            if (concern?.Id != ConcernId || NarrativeStatePart.Current?.GetFact(PerformedFact) != 1) return false;
            // The current stage's objectives clear on advancement. The winning
            // approach is saved as a one-based ordinal before the report stage.
            int choice = NarrativeStatePart.Current.GetFact(ConcernRegistry.ApproachFact(ConcernId));
            return choice > 0 && choice <= concern.Approaches.Count && concern.Approaches[choice - 1].Id == "carriage";
        }
    }
}
