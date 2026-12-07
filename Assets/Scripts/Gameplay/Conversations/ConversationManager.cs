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

        /// <summary>Per-speaker presentation; shared authored nodes remain immutable.</summary>
        public static string CurrentText => CurrentNode is ChoirOffering.Terms ? _choirOffer?.Speech ?? "" : QuartermasterRentalDialogue.PresentText(Speaker, Listener,
            CurrentConversation?.ID, CurrentNode?.ID, CurrentTextWithContext)
            + (_choirOffer == null ? "" : "\n" + _choirOffer.Speech);

        private static string CurrentTextWithContext => Livelihoods.AppendText(ConcordCarriage.AppendText(ConcordAccount.AppendText(RegionalGuidance.AppendText(SpreadDiscoveryReports.AppendText(FirstHourGuidance.Describe(Speaker, Listener,
            CurrentConversation?.ID, CurrentNode?.ID,
            WorldTravellers.DescribeConversation(Speaker, Listener,
            CurrentConversation?.ID, CurrentNode?.ID,
            LocalPeople.DescribeConversation(Speaker, Listener,
                CurrentConversation?.ID, CurrentNode?.ID, CurrentNode?.Text ?? ""))))),
            Speaker, Listener, CurrentNode?.ID, WorldClock.CurrentTick),
            Speaker, Listener, CurrentNode?.ID, WorldClock.CurrentTick), Speaker, Listener);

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
        private static ChoirOffering.Quote _choirOffer;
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
            var brain = speaker.GetPart<BrainPart>();
            if (FactionManager.IsHostile(speaker, listener)
                && !speaker.HasTag("SpeaksToHostiles"))
            {
                string name = speaker.GetDisplayName();
                if (listener.HasTag("Player") && brain?.IsPersonallyHostileTo(listener) == true)
                {
                    var peace = brain.FindGoal<NoFightGoal>();
                    bool underCalm = peace is { BreakOnDamage: true, Duration: > 0 } && !peace.Finished();
                    string preface = underCalm ? "Even under Calm, " : "";
                    MessageLog.Add($"{preface}{name} holds a grudge against you and refuses to speak.");
                }
                else
                    MessageLog.Add($"{name} refuses to speak with you.");
                return false;
            }

            CurrentConversation = data;
            Speaker = speaker;
            Listener = listener;
            QuartermasterRentalDialogue.Begin(speaker, listener, convID);

            // Set NPC brain to conversation mode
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
            if (choice == ChoirOffering.Inquiry)
            {
                EnterNode(new ChoirOffering.Terms(Speaker, Listener, CurrentConversation, CurrentNode, choiceIndex));
                return true;
            }

            // Execute actions
            if (choice is ChoirOffering.Quote offering && !offering.StillOffered(Speaker, Listener, CurrentConversation.ID, CurrentNode.ID)
                || !QuartermasterRentalDialogue.CanSelect(choice, Speaker, Listener, CurrentConversation.ID)
                || !ConversationActions.TryExecuteAll(choice.Actions, Speaker, Listener))
            {
                RefreshVisibleChoices();
                return true; // The conversation remains active on its current node.
            }

            if (CurrentNode is ChoirOffering.Terms terms)
            {
                CurrentNode = terms.Origin;
                RefreshVisibleChoices();
                return true;
            }

            // Navigate to target
            string target = choice.Target;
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
            CurrentNode = node;
            // A rest at the inn returns here with the day moved on.
            if (node.ID == "Start")
            {
                Livelihoods.UseStock(Speaker, WorldClock.CurrentTick);
                // The greeting itself says what they are short of.
                if (Listener?.HasTag("Player") == true && CanTrade(Speaker)) Livelihoods.Learn(Listener, Speaker);
            }
            if (node.WitnessLead != null)
                HouseWitnessNotes.Hear(Listener, Speaker, CurrentConversation.ID, node.WitnessLead);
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
            CurrentNode = null;
            Speaker = null;
            Listener = null;
            _visibleChoices.Clear();
            _choirOffer = null;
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
        public static bool CanTrade(Entity speaker)
        {
            if (speaker == null) return false;
            var inv = speaker.GetPart<InventoryPart>();
            if (inv == null) return false;

            // EC3: the Choir keeps a shelf but sells nothing; it gives to whoever gives themselves.
            if (ChoirOffering.KeepsNoShop(speaker)) return false;
            // The well steward holds clay for the well on a separate account, not a shelf.
            if (speaker.HasPart<GleanersClayBuyerRolePart>()) return false;
            if (speaker.GetPart<TraderPart>() != null) return true;
            if (!string.IsNullOrEmpty(
                speaker.GetProperty(TraderRestockSystem.ShopStockTableProp)))
                return true;
            if (inv.Objects.Count > 0) return true;
            // A sold-out merchant with coin can still BUY from you.
            return TradeSystem.GetDrams(speaker) > 0;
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
            _choirOffer = null;
            QuartermasterRentalDialogue.Clear();
            SpreadDiscoveryReports.ClearOffers();
            if (CurrentNode == null) return;
            if (CurrentNode is ChoirOffering.Terms terms)
            {
                _choirOffer = ChoirOffering.Quote.ForKeeper(Speaker, Listener, terms);
                _visibleChoices.Add(ChoirOffering.Back);
                if (_choirOffer.CanGive) _visibleChoices.Add(_choirOffer);
                return;
            }

            for (int i = 0; i < CurrentNode.Choices.Count; i++)
            {
                var choice = CurrentNode.Choices[i];
                if (ConversationPredicates.CheckAll(choice.Predicates, Speaker, Listener))
                {
                    var presented = FirstHourGuidance.PresentChoice(Speaker, Listener, CurrentConversation?.ID, CurrentNode.ID,
                        LocalPeople.PresentChoice(Speaker, Listener, CurrentConversation?.ID, CurrentNode.ID, choice));
                    var offering = ChoirOffering.Quote.ForChoice(Speaker, Listener, CurrentConversation?.ID, CurrentNode.ID, presented);
                    if (offering != null)
                    {
                        _choirOffer = offering;
                        if (offering.CanGive) _visibleChoices.Add(offering);
                        continue;
                    }
                    _visibleChoices.Add(QuartermasterRentalDialogue.PresentChoice(Speaker, Listener, CurrentConversation?.ID, CurrentNode.ID, presented));
                }
            }

            MorrowfastResidentPart.AddBellQuestion(_visibleChoices);
            HouseWitnessDirections.AppendChoices(_visibleChoices);
            PosyMessageDirections.AppendChoice(_visibleChoices);
            PosyPitchpodDirections.AppendChoice(_visibleChoices);
            TallyCarriageForm.AppendChoice(_visibleChoices);
            RegionalGuidance.AppendChoices(_visibleChoices);
            CavesOfOoo.Concerns.ConcernConversation.AppendChoices(_visibleChoices);
            SpreadDiscoveryReports.AppendChoices(_visibleChoices);
            // EC7: a Concord post-keeper's greeting offers credit (a Factor) and settlement (any post).
            ConcordAccount.AppendChoices(_visibleChoices, Speaker, Listener, CurrentNode.ID);
            // The carriage at a post that runs one: collect what has arrived, send a parcel to the other post.
            ConcordCarriage.AppendChoices(_visibleChoices, Speaker, Listener, CurrentNode.ID);
            Livelihoods.AppendChoice(_visibleChoices);

            // Auto-inject "[Let's trade.]" only when the speaker can
            // ACTUALLY trade. This used to fire for any speaker with an
            // InventoryPart — which every creature inherits from the
            // Creature blueprint — so all 31 talkable NPCs offered
            // trade while only the five town shopkeepers had stock.
            // The option must never lie: a trader is someone with a
            // stock table (TraderPart), goods on the shelf, or a purse
            // to buy what the player is selling.
            if (Speaker != null && CanTrade(Speaker))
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
                _visibleChoices.Add(ChoirOffering.Inquiry);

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
}
