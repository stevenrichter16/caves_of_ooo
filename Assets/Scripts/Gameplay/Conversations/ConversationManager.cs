using System.Collections.Generic;
using CavesOfOoo.Data;
using UnityEngine;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Manages active conversation state. One conversation at a time.
    /// Handles navigation between nodes, choice filtering, and action execution.
    /// </summary>
    public static class ConversationManager
    {
        public static ConversationData CurrentConversation;
        public static NodeData CurrentNode;
        public static Entity Speaker;
        public static Entity Listener;
        public static bool IsActive => CurrentConversation != null;
        internal static WayReport HeardRoadReport;

        /// <summary>Per-speaker presentation; shared authored nodes remain immutable.</summary>
        public static string CurrentText => CurrentNode?.ID == "KitchenPrices"
            && Speaker?.GetPart<MerchantKitchenPart>()?.CounterTerms(Listener) is string terms ? terms
            : RoadNews.Answer(QuartermasterRentalDialogue.PresentText(Speaker, Listener, CurrentConversation?.ID, CurrentNode?.ID, CurrentTextWithContext));

        private static string AuthoredText
        {
            get
            {
                if (CurrentConversation?.ID == RoadTravelerPart.Conversation && CurrentNode?.ID == "Start"
                    && Speaker?.GetPart<RoadTravelerPart>() != null && Speaker.SpatialZone is { } zone
                    && RoadReadout.Inspect(Listener, Speaker, zone.GetEntityCell(Speaker)) is string errand)
                    return errand;
                var alternate = CurrentNode?.TextAfterFact;
                if (!string.IsNullOrEmpty(alternate?.Key) && !string.IsNullOrEmpty(alternate.Value)
                    && NarrativeStatePart.Current?.GetFact(alternate.Key) == 1)
                    return alternate.Value;
                if (CurrentConversation?.ID == "PeatCutter_1" && CurrentNode?.ID == "Start"
                    && PeatWorksClayOrderPart.RigGreeting(Speaker, Listener) is string clay)
                    return clay;
                if (CurrentConversation?.ID == "Merchant_1" && CurrentNode?.ID == "Start"
                    && RoadReadout.VisitingFriend(Listener, Speaker) is string visit)
                    return visit;
                return CurrentNode?.Text ?? "";
            }
        }

        // A counter whose settlement is short of something says so when you talk to it.
        private static string CurrentTextWithContext => PlaceDemandPart.AppendText(ConcordCarriage.AppendText(ConcordAccount.AppendText(RegionalGuidance.AppendText(SpreadDiscoveryReports.AppendText(FirstHourGuidance.Describe(Speaker, Listener,
            CurrentConversation?.ID, CurrentNode?.ID,
            WorldTravellers.DescribeConversation(Speaker, Listener,
            CurrentConversation?.ID, CurrentNode?.ID,
            LocalPeople.DescribeConversation(Speaker, Listener,
                CurrentConversation?.ID, CurrentNode?.ID,
                Concerns.ConcernConversation.PersonalGreeting(AuthoredText, Speaker, Listener, CurrentNode?.ID)))))),
            Speaker, Listener, CurrentNode?.ID, WorldClock.CurrentTick),
            Speaker, Listener, CurrentNode?.ID, WorldClock.CurrentTick), Speaker, CurrentNode?.ID, Listener);

        /// <summary>
        /// Set by the StartTrade action before conversation ends.
        /// InputHandler checks this to transition from dialogue to trade UI.
        /// Cleared by InputHandler after opening TradeUI.
        /// </summary>
        public static Entity PendingTradePartner;

        /// <summary>
        /// Set by the StartAttack action before conversation ends.
        /// InputHandler checks this to transition from dialogue to attack confirmation.
        /// </summary>
        public static Entity PendingAttackTarget;

        // Cached visible choices for the current node
        private static List<ChoiceData> _visibleChoices = new List<ChoiceData>();
        public static IReadOnlyList<ChoiceData> VisibleChoices => _visibleChoices;

        /// <summary>
        /// Start a conversation between speaker and listener.
        /// Returns true if conversation was started successfully.
        /// </summary>
        public static bool StartConversation(Entity speaker, Entity listener)
        {
            if (speaker == null || listener == null) return false;

            var convPart = speaker.GetPart<ConversationPart>();
            if (convPart == null) return false;

            string convID = convPart.ConversationID;
            if (string.IsNullOrEmpty(convID)) return false;

            var data = ConversationLoader.Get(convID);
            if (data == null) return false;

            var startNode = data.GetStartNode();
            if (startNode == null)
            {
                Debug.LogWarning($"[Conversation] No start node in conversation '{convID}'");
                return false;
            }

            // Check if speaker is willing to talk. Close-out
            // hypothesis H6 — one act of grove arson (−40, past the
            // hostile threshold) locked EVERY Choir conversation, and
            // with them the elder's mercy and the Bloom's cure, forever:
            // a permanent lockout in a game whose identity is
            // recoverable consequence. Canon resolves it: the Choir
            // does not do enmity — "the singers have not minded
            // anything for a long time", "we are patient about the
            // difference". A speaker tagged SpeaksToHostiles talks to
            // anyone; the ledger still remembers what you did. War-
            // factions (the catacomb village) keep the refusal — war
            // is war.
            if (FactionManager.IsHostile(speaker, listener)
                && !speaker.HasTag("SpeaksToHostiles"))
            {
                MessageLog.Add($"{speaker.GetDisplayName()} refuses to speak with you.");
                return false;
            }

            CurrentConversation = data;
            Speaker = speaker;
            Listener = listener;
            QuartermasterRentalDialogue.Begin(speaker, listener, convID);

            // Set NPC brain to conversation mode
            var brain = speaker.GetPart<BrainPart>();
            if (brain != null)
                brain.InConversation = true;

            EnterNode(startNode);
            return true;
        }

        /// <summary>
        /// Select a choice by index (from the visible choices list).
        /// Executes actions and navigates to the target node.
        /// Returns false if the conversation ended.
        /// </summary>
        public static bool SelectChoice(int choiceIndex)
        {
            if (!IsActive) return false;
            if (choiceIndex < 0 || choiceIndex >= _visibleChoices.Count) return false;

            var choice = _visibleChoices[choiceIndex];

            // Execute actions
            if ((choice is ScribeCopyChoice book && !book.CanSelect(Listener))
                || !QuartermasterRentalDialogue.CanSelect(choice, Speaker, Listener, CurrentConversation.ID)
                || !ConversationActions.TryExecuteAll(choice.Actions, Speaker, Listener))
            {
                RefreshVisibleChoices();
                return true; // The conversation remains active on its current node.
            }

            return FollowTarget(choice.Target);
        }

        internal static bool ConfirmRental(QuartermasterRentalDialogue.Review review)
        {
            if (!QuartermasterRentalDialogue.Pay(review))
            {
                if (IsActive) RefreshVisibleChoices();
                return false;
            }
            FollowTarget(review.Offer.Target);
            return true;
        }

        private static bool FollowTarget(string target)
        {
            if (string.IsNullOrEmpty(target))
            {
                // Stay on current node
                RefreshVisibleChoices();
                return true;
            }

            if (target == "End")
            {
                EndConversation();
                return false;
            }

            NodeData targetNode;
            if (target == "Start")
                targetNode = CurrentConversation.GetStartNode();
            else
                targetNode = CurrentConversation.GetNode(target);

            if (targetNode == null)
            {
                Debug.LogWarning($"[Conversation] Target node '{target}' not found. Ending conversation.");
                EndConversation();
                return false;
            }

            EnterNode(targetNode);
            return true;
        }

        private static void EnterNode(NodeData node)
        {
            HeardRoadReport = null;
            CurrentNode = node;
            if (node.Reveals != null)
                foreach (string topic in node.Reveals)
                    KnowledgePart.Teach(Listener, topic, 3);
            RefreshVisibleChoices();
        }

        /// <summary>
        /// End the current conversation and clean up state.
        /// </summary>
        public static void EndConversation()
        {
            QuartermasterRentalDialogue.End();
            if (Speaker != null)
            {
                var brain = Speaker.GetPart<BrainPart>();
                if (brain != null)
                    brain.InConversation = false;
            }

            CurrentConversation = null;
            HeardRoadReport = null;
            CurrentNode = null;
            Speaker = null;
            Listener = null;
            _visibleChoices.Clear();
            SpreadDiscoveryReports.ClearOffers();
        }

        /// <summary>
        /// Rebuild the list of visible choices for the current node.
        /// </summary>
        /// <summary>
        /// Can this speaker actually trade? A trader has a stock table
        /// (so the restock system will keep them supplied), goods on
        /// hand, or drams to buy with. Anything else offering "[Let's
        /// trade.]" opens an empty window — the bug this replaced.
        /// Public: pinned by tests.
        /// </summary>
        public static bool CanTrade(Entity speaker, Entity listener = null)
        {
            if (speaker == null) return false;
            var inv = speaker.GetPart<InventoryPart>();
            if (inv == null) return false;

            // EC3: the Choir keeps a shelf but sells nothing; it gives to whoever gives themselves.
            if (ChoirOffering.KeepsNoShop(speaker)) return false;
            if (speaker.GetPart<RoadTravelerPart>() is { Kind: RoadPurpose.Shopping } shopper)
                return shopper.HasOffer(listener);
            if (speaker.GetPart<TraderPart>() != null) return true;
            if (!string.IsNullOrEmpty(
                speaker.GetProperty(TraderRestockSystem.ShopStockTableProp)))
                return true;
            if (inv.Objects.Count > 0) return true;
            // A sold-out merchant with coin can still BUY from you.
            return TradeSystem.GetDrams(speaker) > 0 || (listener != null && PlaceConsequences.HasFirstCounterLot(listener, speaker));
        }

        static bool AuthorsOffering(ConversationData conversation)
        {
            if (conversation?.Nodes == null) return false;
            foreach (var node in conversation.Nodes)
                if (node?.Choices != null)
                    foreach (var choice in node.Choices)
                        if (choice?.Actions != null)
                            foreach (var action in choice.Actions)
                                if (action.Key == ChoirOffering.Action) return true;
            return false;
        }

        public static void RefreshVisibleChoices()
        {
            _visibleChoices.Clear();
            QuartermasterRentalDialogue.Clear();
            SpreadDiscoveryReports.ClearOffers();
            if (CurrentNode == null) return;

            for (int i = 0; i < CurrentNode.Choices.Count; i++)
            {
                var choice = CurrentNode.Choices[i];
                if (ConversationPredicates.CheckAll(choice.Predicates, Speaker, Listener))
                {
                    if (CurrentConversation?.ID == "Scribe_1" && CurrentNode.ID == "CopyConfirm"
                        && choice.Actions is { Count: 1 } && choice.GetAction("CopyGrimoire") == "")
                    {
                        ScribeCopyChoice.Append(_visibleChoices, choice, Listener);
                        continue;
                    }
                    var presented = FirstHourGuidance.PresentChoice(Speaker, Listener, CurrentConversation?.ID, CurrentNode.ID,
                        LocalPeople.PresentChoice(Speaker, Listener, CurrentConversation?.ID, CurrentNode.ID, choice));
                    _visibleChoices.Add(QuartermasterRentalDialogue.PresentChoice(Speaker, Listener, CurrentConversation?.ID, CurrentNode.ID, presented));
                }
            }

            RegionalGuidance.AppendChoices(_visibleChoices);
            CavesOfOoo.Concerns.ConcernConversation.AppendChoices(_visibleChoices);
            SpreadDiscoveryReports.AppendChoices(_visibleChoices);
            RoadNews.AppendChoices(_visibleChoices);
            // EC7: a Concord post-keeper's greeting offers credit (a Factor) and settlement (any post).
            ConcordAccount.AppendChoices(_visibleChoices, Speaker, Listener, CurrentNode.ID);
            // The carriage at a post that runs one: collect what has arrived, send a parcel to the other post.
            ConcordCarriage.AppendChoices(_visibleChoices, Speaker, Listener, CurrentNode.ID);

            // Auto-inject "[Let's trade.]" only when the speaker can
            // ACTUALLY trade. This used to fire for any speaker with an
            // InventoryPart — which every creature inherits from the
            // Creature blueprint — so all 31 talkable NPCs offered
            // trade while only the five town shopkeepers had stock.
            // The option must never lie: a trader is someone with a
            // stock table (TraderPart), goods on the shelf, or a purse
            // to buy what the player is selling.
            if (Speaker != null && CanTrade(Speaker, Listener))
            {
                _visibleChoices.Add(new ChoiceData
                {
                    Text = "[Let's trade.]",
                    Target = "End",
                    Actions = new List<ConversationParam>
                    {
                        new ConversationParam { Key = "StartTrade", Value = "" }
                    }
                });
            }

            // F1 (EC6, Docs/ECONOMY-SYSTEM.md §12.1): a Choir speaker never trades, but one that holds
            // something offers it, unless its conversation authors the offering itself.
            if (Speaker != null && ChoirOffering.CanOffer(Speaker) && !AuthorsOffering(CurrentConversation))
            {
                _visibleChoices.Add(new ChoiceData
                {
                    Text = ChoirOffering.ChoiceText,
                    Target = "",
                    Actions = new List<ConversationParam>
                    {
                        new ConversationParam { Key = ChoirOffering.Action, Value = "" }
                    }
                });
            }

            // Auto-inject "[Attack]" choice for all NPCs

            _visibleChoices.Add(new ChoiceData
            {
                Text = "[Attack]",
                Target = "End",
                Actions = new List<ConversationParam>
                {
                    new ConversationParam { Key = "StartAttack", Value = "" }
                }
            });
        }
    }

    // One ephemeral line per carried original. Keep the authored choice immutable
    // and bind its title to the source and lesson the listener actually selected.
    internal sealed class ScribeCopyChoice : ChoiceData
    {
        readonly Entity _original;
        readonly GrimoirePart _lesson;
        readonly (string, string, string, string) _contents;

        static (string, string, string, string) Contents(GrimoirePart lesson) =>
            (lesson.SkillClassName, lesson.KnowledgeProperty, lesson.LearnMessage, lesson.AlreadyKnownMessage);

        static string Title(Entity book) => StorageLabels.WithMark(book, InventoryPart.GetUnitDisplayName(book));

        ScribeCopyChoice(Entity book, ChoiceData template)
        {
            _original = book;
            _lesson = book.GetPart<GrimoirePart>();
            _contents = Contents(_lesson);
            Text = Title(book);
            Target = template.Target;
            Actions = new List<ConversationParam>
            {
                new ConversationParam { Key = "CopyGrimoire", Value = System.Uri.EscapeDataString(book.ID) }
            };
        }

        static bool Available(Entity listener, Entity book) =>
            book != null && book.HasTag("Grimoire") && !book.HasTag("GrimoireCopy") && !book.HasTag("StudyCopy")
            && book.GetPart<GrimoirePart>() is GrimoirePart lesson && lesson.ParentEntity == book
            && (!string.IsNullOrEmpty(lesson.SkillClassName) || !string.IsNullOrEmpty(lesson.KnowledgeProperty))
            && listener?.GetPart<InventoryPart>()?.CanConsumeOne(book) == true
            && WorldResourceActions.Carried(listener, book, single: false);

        internal static Entity Find(Entity listener, string escapedId)
        {
            if (string.IsNullOrEmpty(escapedId))
                return listener?.GetPart<InventoryPart>()?.Objects?.Find(book => Available(listener, book));
            Entity selected = WorldResourceActions.ExactCarried(listener, escapedId);
            return Available(listener, selected) ? selected : null;
        }

        internal static void Append(List<ChoiceData> choices, ChoiceData template, Entity listener)
        {
            if (listener?.GetPart<InventoryPart>()?.Objects is not List<Entity> pack) return;
            foreach (var book in pack)
                if (Available(listener, book))
                    choices.Add(new ScribeCopyChoice(book, template));
        }

        internal bool CanSelect(Entity listener)
        {
            string id = GetAction("CopyGrimoire");
            if (!string.IsNullOrEmpty(id) && Find(listener, id) == _original && Title(_original) == Text
                && _original.GetPart<GrimoirePart>() == _lesson && Contents(_lesson) == _contents)
                return true;
            MessageLog.Add("That book has changed or left your pack. Choose an original again.");
            return false;
        }
    }
}
