using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Concerns
{
    /// <summary>
    /// C2 (Docs/PLACE-WORK-AND-PROGRESSION.md §2): concerns in conversation, without
    /// touching any authored dialogue tree. On an authored start node, the owner of a
    /// concern in its own place offers it, asks after it while it is open, and hears it
    /// reported when done; a place's Elder answers "What troubles this place?". Choosing
    /// one of these runs <see cref="OpenAction"/>, which swaps the current node for a
    /// synthetic one (ids prefixed <see cref="NodePrefix"/>) that this class builds;
    /// "Back" returns to the authored Start node.
    ///
    /// Every no is spoken: refusing an offer undertakes the act and ends it Refused at
    /// once, so the closure ledger records an enacted refusal (Lore/11_SecondSpine.md C4).
    /// Diag: concern/Offered, Accepted, Refused, Reported, OfferTaken, SupplyHanded,
    /// CargoIssued, CargoDelivered.
    /// </summary>
    public static partial class ConcernConversation
    {
        public const string OpenAction = "OpenConcernNode";
        public const string AcceptAction = "AcceptConcern";
        public const string RefuseAction = "RefuseConcern";
        public const string ReportAction = "ReportConcern";
        public const string OfferAction = "TakeConcernOffer";
        public const string SupplyAction = "HandConcernSupply";
        public const string LiquidSupplyAction = "HandConcernLiquidSupply";
        public const string IssueCargoAction = "IssueConcernCargo";
        public const string DeliverCargoAction = "DeliverConcernCargo";
        public const string RepairAction = "RepairPlaceSite";
        public const string NodePrefix = "concern:";
        public const string ElderRole = "Elder";

        public enum State { Hidden, Offerable, Working, Reportable, Done, Withheld }

        public static State StateOf(ConcernData c, Entity speaker, Entity listener)
        {
            var sp = StoryletPart.Current;
            if (c == null || sp == null) return State.Hidden;
            string q = ConcernRegistry.QuestIdFor(c.Id);
            if (sp.IsQuestCompleted(q)) return State.Done;
            var state = sp.GetQuestState(q);
            if (state != null && sp.IsQuestActive(q)) return state.CurrentStageIndex >= 1 ? State.Reportable : State.Working;
            var closure = sp.GetClosure(q);
            if (closure != null && closure.State == ClosureState.Refused) return State.Hidden;
            if (sp.IsQuestFailed(q)) return State.Hidden;
            foreach (var before in ConcernRegistry.Predecessors(c.Id))
                if (!sp.IsQuestCompleted(ConcernRegistry.QuestIdFor(before.Id))) return State.Hidden;
            if (ConversationPredicates.CheckAll(c.Requires, speaker, listener)) return State.Offerable;
            return string.IsNullOrWhiteSpace(c.Withheld) ? State.Hidden : State.Withheld;
        }

        static string PlaceOf(Entity speaker)
        {
            string zoneId = speaker?.SpatialZone?.ZoneID;
            if (zoneId == null) return null;
            foreach (var p in WorldMapAuthoring.Places)
                if (WorldMap.ToZoneID(p.X, p.Y, 0) == zoneId) return p.Name;
            return null;
        }

        /// <summary>Quest-cue state for a resident: Available if they own an offerable
        /// concern here, Active if one is being worked or awaits its report, else None.
        /// Read-only; no allocation beyond the place lookup.</summary>
        public static QuestCueState CueFor(Entity owner, Zone zone, Entity player)
        {
            if (owner == null || zone == null || player == null || ReferenceEquals(owner, player) || !player.HasTag("Player")
                || owner.GetStatValue("Hitpoints") <= 0 || FactionManager.IsHostile(owner, player)) return QuestCueState.None;
            string place = PlaceSiteCatalog.PlaceAt(zone.ZoneID);
            if (place == null) return QuestCueState.None;
            var cue = QuestCueState.None;
            foreach (var c in ConcernRegistry.All)
            {
                if (!OwnedBy(c, owner, place)) continue;
                var state = StateOf(c, owner, player);
                if (state == State.Working || state == State.Reportable) return QuestCueState.Active;
                if (state == State.Offerable) cue = QuestCueState.Available;
            }
            return cue;
        }

        static bool OwnedBy(ConcernData c, Entity speaker, string place)
        {
            if (speaker == null || c.Place != place || speaker.BlueprintName != c.Owner) return false;
            if (speaker.GetProperty("SettlementId") != null && SettlementRuntime.SpeakerSettlement(speaker, speaker.SpatialZone) == null)
                return false;
            // House members borrow resident blueprints. Only work already issued
            // by this person in an older save belongs to them.
            if (speaker.HasPart<HouseDramaPart>())
            {
                var previous = StoryletPart.Current?.GetClosure(ConcernRegistry.QuestIdFor(c.Id));
                return previous?.IsOpen == true && !string.IsNullOrEmpty(previous.GiverId) && previous.GiverId == speaker.ID;
            }
            var giver = RecordedGiver(c);
            if (!string.IsNullOrEmpty(giver?.GiverId)) return giver.GiverId == speaker.ID;
            return string.IsNullOrEmpty(c.ExcludedGiverProperty) || !speaker.Properties.ContainsKey(c.ExcludedGiverProperty);
        }

        static ClosureEntry RecordedGiver(ConcernData c) => c.PersonalGiver
            ? StoryletPart.Current?.GetClosure(ConcernRegistry.QuestIdFor(c.Id)) : null;

        static bool WrongGiver(ConcernData c, Entity speaker, Entity listener)
            => (c.PersonalGiver || !string.IsNullOrEmpty(c.ExcludedGiverProperty) || speaker?.HasPart<HouseDramaPart>() == true
                    || speaker?.GetProperty("SettlementId") != null)
                && (speaker?.SpatialZone == null || speaker.SpatialZone != listener?.SpatialZone
                    || !OwnedBy(c, speaker, PlaceOf(speaker)));

        static bool IsTownElder(Entity speaker)
            => speaker?.BlueprintName == ElderRole && !speaker.HasPart<HouseDramaPart>();

        static string ReturnTo(ConcernData c) => ReturnTo(c, RecordedGiver(c)?.GiverName);

        public static string ReturnTo(ConcernData c, string name)
            => string.IsNullOrWhiteSpace(name) ? "the " + JobRole(c) : name;

        /// <summary>Called by ConversationManager.RefreshVisibleChoices.</summary>
        public static void AppendChoices(List<ChoiceData> choices)
        {
            var speaker = ConversationManager.Speaker; var listener = ConversationManager.Listener;
            var node = ConversationManager.CurrentNode; var conversation = ConversationManager.CurrentConversation;
            if (choices == null || speaker == null || listener == null || node == null || conversation == null) return;
            if (node.ID != null && node.ID.StartsWith(NodePrefix, StringComparison.Ordinal)) return;
            if (!ReferenceEquals(node, conversation.GetStartNode())) return;
            string place = PlaceOf(speaker);
            if (place == null) return;
            bool anyOpen = false;
            foreach (var c in ConcernRegistry.All)
            {
                if (c.Place != place) continue;
                var state = StateOf(c, speaker, listener);
                if (state == State.Offerable || state == State.Working || state == State.Reportable) anyOpen = true;
                if (!OwnedBy(c, speaker, place)) continue;
                string text = state == State.Offerable && !string.IsNullOrWhiteSpace(c.OpeningQuestion) ? "[" + c.OpeningQuestion + "]"
                    : state == State.Offerable || state == State.Withheld ? "[Is something wrong here?]"
                    : state == State.Working ? "[About " + c.Title.ToLowerInvariant() + "...]"
                    : state == State.Reportable ? "[It's done: " + c.Title.ToLowerInvariant() + ".]" : null;
                if (text != null) choices.Add(Open(text, (state == State.Reportable ? "report|" : state == State.Working ? "status|"
                    : state == State.Withheld ? "withheld|" : "pitch|") + c.Id));
            }
            if (anyOpen && IsTownElder(speaker)) choices.Add(Open("[What troubles this place?]", "list|" + place));
            AppendDeliveries(choices, speaker, listener, place);
        }

        /// <summary>The named recipient, in the named place, takes sealed cargo the player
        /// actually carries for a concern that is still being worked.</summary>
        static void AppendDeliveries(List<ChoiceData> choices, Entity speaker, Entity listener, string place)
        {
            foreach (var c in ConcernRegistry.All)
            {
                if (StateOf(c, speaker, listener) != State.Working || CommittedWork(c) != null) continue;
                foreach (var a in c.Approaches)
                {
                    if (!a.HasCarry || a.Carry.Place != place || a.Carry.Recipient != speaker.BlueprintName) continue;
                    if (IsDone(c, a)) continue;
                    if (ConcernItems.FindCargo(listener, a.Carry.Item, ConcernItems.CargoKey(c.Id, a.Id)) == null) continue;
                    choices.Add(new ChoiceData { Text = "[" + a.Carry.Handover + "]", Target = "",
                        Actions = new List<ConversationParam> { new ConversationParam { Key = DeliverCargoAction, Value = c.Id + "|" + a.Id } } });
                }
            }
        }

        static bool IsDone(ConcernData c, ConcernApproachData a)
            => (NarrativeStatePart.Current?.GetFact(ConcernRegistry.DoneFact(c.Id, a.Id)) ?? 0) > 0;

        static bool IsCashSettlement(ConcernApproachData approach) => approach.Kind == "Settle"
            && approach.Offer?.Any(step => step.Key == "PayDrams" && int.TryParse(step.Value, out int amount) && amount > 0) == true;

        static bool SiteOffer(ConcernApproachData a)
            => a.Offer?.Any(step => step.Key is "ResolveSettlementSite" or "ContractPlaceRepair") == true;

        static bool HasOfferReceipt(ConcernApproachData approach)
            => approach.HasDecisionReceipt || IsCashSettlement(approach);

        // Site repairs already have authoritative world predicates. Other transfers
        // keep a receipt while the journal waits for the next turn.
        internal static ConcernApproachData CommittedWork(ConcernData concern, ConcernApproachData except = null)
            => concern.Approaches.Find(approach =>
            {
                if (approach == except) return false;
                if (SiteOffer(approach)) return OfferFulfilled(approach, null);
                // A save from before explicit decisions may already be awaiting its report.
                if (approach.HasDecisionReceipt && SelectedApproach(concern) == approach) return true;
                return (approach.HasSupply || approach.HasCarry || HasOfferReceipt(approach)) && IsDone(concern, approach);
            });

        static string CommittedWorkRefusal(ConcernApproachData approach)
            => approach.HasDecisionReceipt ? "decision_already_recorded"
                : SiteOffer(approach) ? "already_repaired"
                : approach.HasSupply ? "supply_already_received" : approach.HasCarry ? "cargo_already_delivered" : "payment_already_accepted";

        internal static string CommittedRepairRefusal(Entity speaker, Entity listener, string place, string site)
        {
            if (speaker == null || PlaceOf(speaker) != place) return null;
            foreach (var concern in ConcernRegistry.All)
                if (OwnedBy(concern, speaker, place) && StateOf(concern, speaker, listener) is State.Working or State.Reportable
                    && concern.Approaches.Any(approach => approach.HasRestore && approach.Restore.Site == site)
                    && CommittedWork(concern) is { } committed)
                    return CommittedWorkRefusal(committed);
            return null;
        }

        // Conversation takes no game time. A payment can satisfy the journal's
        // triggers while its objective is still waiting for the next tick.
        static bool OfferFulfilled(ConcernApproachData approach, Entity listener)
            => approach.Offer?.Count > 0 && approach.Triggers?.Count > 0
                && ConversationPredicates.CheckAll(approach.Triggers, null, listener);

        static ChoiceData Open(string text, string key) => new ChoiceData
        { Text = text, Target = "", Actions = new List<ConversationParam> { new ConversationParam { Key = OpenAction, Value = key } } };
        static ChoiceData Back() => new ChoiceData { Text = "[Back]", Target = "Start" };

        /// <summary>The OpenConcernNode action: replace the current node with a synthetic one.</summary>
        public static string Open(Entity speaker, Entity listener, string key)
        {
            var node = BuildNode(key, speaker, listener);
            if (node == null) return "unknown_node";
            ConversationManager.CurrentNode = node;
            return null;
        }

        public static NodeData BuildNode(string key, Entity speaker, Entity listener)
        {
            var parts = key?.Split(new[] { '|' }, 2);
            if (parts == null || parts.Length != 2) return null;
            if (parts[0] == "list")
                return IsTownElder(speaker) && PlaceOf(speaker) == parts[1] ? ListNode(parts[1], speaker, listener) : null;
            var c = ConcernRegistry.Get(parts[1]);
            if (c == null || WrongGiver(c, speaker, listener)) return null;
            switch (parts[0])
            {
                case "pitch": return PitchNode(c, speaker, listener);
                case "status": return StatusNode(c, speaker, listener);
                case "parts": return PartsAnswer(c, speaker, listener);
                case "report": return ReportNode(c, PendingReading(c, speaker, listener));
                case "withheld": return WithheldNode(c, speaker);
                default: return null;
            }
        }

        static NodeData Node(string id, string text) => new NodeData { ID = NodePrefix + id, Text = text };

        static NodeData PitchNode(ConcernData c, Entity speaker, Entity listener)
        {
            Record("Offered", speaker, c, null);
            var text = new StringBuilder();
            string terms = c.Reward?.DescribePayment(ConversationActions.Factory) ?? "";
            if (terms.Length > 0) text.Append("On return · ").Append(terms);
            if (AlreadyRepaired(c) is { } finished)
            {
                if (terms.Length > 0) text.Append("\n\n");
                text.Append("The work on the ").Append(finished.Name)
                    .Append(" is already done. Let me put your name to it.");
            }
            else
            {
                if (terms.Length > 0) text.Append("   ·   ");
                text.Append("One approach is enough.\n\n");
                if (!string.IsNullOrWhiteSpace(c.DecisionNote)) text.Append(c.DecisionNote).Append("\n\n");
                text.Append(c.Pitch).Append('\n');
                foreach (var a in c.Approaches)
                {
                    // The options belong to the listener. Remember an earlier
                    // reading without revealing it to the speaker or accepting.
                    string known = listener != null && listener == StoryletPart.LocalPlayer
                        && a.HasRead && a.HasDecisionReceipt ? AfterReading(a) : null;
                    text.Append("\n- ").Append(known ?? a.Label);
                }
            }
            var n = Node("pitch|" + c.Id, text.ToString());
            n.Choices.Add(new ChoiceData { Text = "[I'll see to it.]", Target = "Start",
                Actions = new List<ConversationParam> { new ConversationParam { Key = AcceptAction, Value = c.Id } } });
            bool canAsk = AddPartsQuestion(n, c, speaker, listener);
            // Keep the third shortcut bound to Back when adding a new question.
            if (canAsk) n.Choices.Add(Back());
            n.Choices.Add(new ChoiceData { Text = "[" + c.Refusal.Text + "]", Target = "",
                Actions = new List<ConversationParam> { new ConversationParam { Key = RefuseAction, Value = c.Id } } });
            if (!canAsk) n.Choices.Add(Back());
            return n;
        }

        /// <summary>The owner's answer while the concern's gate is shut: no offer, no refusal.</summary>
        static NodeData WithheldNode(ConcernData c, Entity speaker)
        {
            if (string.IsNullOrWhiteSpace(c.Withheld)) return null;
            Record("Withheld", speaker, c, null);
            var n = Node("withheld|" + c.Id, c.Withheld);
            n.Choices.Add(Back());
            return n;
        }

        static NodeData StatusNode(ConcernData c, Entity speaker, Entity listener)
        {
            if (c.Id == "tine.weir" && SettlementManager.Current?.WeirContractStatus(TineCompositionPlan.ZoneID,
                SettlementManager.WeirSiteId) is string booked)
            {
                var waiting = Node("status|" + c.Id, booked + " The Concord will take its tithe once the weir is working.");
                waiting.Choices.Add(Back());
                return waiting;
            }
            if (CommittedWork(c) is { } committed) return CommittedStatusNode(c, committed, speaker, listener);
            var text = new StringBuilder(string.IsNullOrWhiteSpace(c.DecisionNote) ? "One approach is enough." : c.DecisionNote);
            text.Append('\n');
            var quest = StoryletPart.Current?.GetQuestState(ConcernRegistry.QuestIdFor(c.Id));
            var reading = PendingReading(c, speaker, listener);
            foreach (var a in c.Approaches)
            {
                bool done = a == reading || quest?.FinishedObjectives.Contains(a.Id) == true || OfferFulfilled(a, listener);
                string carriedObjective = !done && a.HasCarry ? InPackObjective(c, a.Id, listener) : null;
                string objective = carriedObjective ?? AfterReading(a) ?? a.Objective;
                text.Append("\n").Append(done ? "[x] " : "[ ] ").Append(objective);
                if (a.HasConfront && !string.IsNullOrEmpty(a.Confront.Site)
                    && (objective ?? "").IndexOf(a.Confront.Site, StringComparison.OrdinalIgnoreCase) < 0
                    && ConcernWorld.SiteOf(c.Id, a.Id) != null)
                    text.Append(" - ").Append(a.Confront.Site);
                if (a.HasRestore && PlaceSiteCatalog.Get(c.Place, a.Restore.Site) is PlaceSiteData site)
                {
                    string preview = done ? null : PlaceSiteRepairs.WeirPreview(site, listener, lasting: true);
                    if (preview != null) text.Append(". ").Append(preview);
                    else if (!done) text.Append(RepairTerms(site));
                }
                if (a.HasSupply && !IsDone(c, a))
                {
                    int carried = CountSupply(listener, a.Supply);
                    if (UsesMeasuredInk(a.Supply))
                        text.Append(DescribeMeasuredInk(listener, a.Supply));
                    else if (a.Supply.MixMeasuredWithItems)
                    {
                        long measured = SupplyFlasks(listener, a.Supply.MeasuredLiquid)
                            .Sum(item => (long)item.GetPart<LiquidVesselPart>().Volume);
                        text.Append(" (").Append(carried).Append(" bottled, ").Append(measured)
                            .Append(" in your flasks, ").Append(a.Supply.Count).Append(" needed");
                    }
                    else
                    {
                        text.Append(" (you carry ").Append(carried).Append(" of ").Append(a.Supply.Count);
                        if (!string.IsNullOrEmpty(a.Supply.MeasuredLiquid))
                            text.Append(" as ").Append(UnitName(listener, a.Supply.Blueprint)).Append(" items");
                    }
                    text.Append(")");
                }
            }
            var n = Node("status|" + c.Id, text.ToString());
            // Reading progress should never default to paying, disclosing a
            // finding, surrendering cargo, or abandoning an unfinished job.
            n.Choices.Add(Back());
            if (reading != null) n.Choices.Add(Open("[I could report what I read instead.]", "report|" + c.Id));
            foreach (var a in c.Approaches)
            {
                if (IsDone(c, a)) continue;
                if (a.HasRestore && PlaceSiteCatalog.Get(c.Place, a.Restore.Site) is PlaceSiteData restore
                    && PlaceSites.Site(c.Place, restore.Id) is RepairableSiteState state && state.Stage < RepairStage.StableRepair)
                {
                    if (CanFix(listener, restore.Lasting))
                        n.Choices.Add(new ChoiceData { Text = "[Repair the " + restore.Name + ".]", Target = "",
                            Actions = new List<ConversationParam> { new ConversationParam { Key = RepairAction, Value = c.Place + ":" + restore.Id + ":Lasting" } } });
                    if (restore.HasPatch && state.Stage == RepairStage.Fouled && CanFix(listener, restore.Patch))
                    {
                        string preview = PlaceSiteRepairs.WeirPreview(restore, listener, lasting: false);
                        preview ??= "Uses " + PlaceSiteRepairs.NeedsPlain(restore.Patch) + ". Holds for "
                            + WorldClock.DescribeDuration(restore.Patch.RelapseTurns) + ".";
                        n.Choices.Add(new ChoiceData { Text = "[Patch the " + restore.Name + " for now. "
                            + preview + " Job stays open.]", Target = "",
                            Actions = new List<ConversationParam> { new ConversationParam { Key = RepairAction, Value = c.Place + ":" + restore.Id + ":Patch" } } });
                    }
                }
                if (a.HasSupply && string.IsNullOrEmpty(a.Supply.MaterialGrade) && !a.Supply.FoodPortions && a.Supply.MeasuredUnitsPerItem == 0
                    && ConcernItems.CountCarried(listener, a.Supply.Blueprint) >= a.Supply.Count)
                    n.Choices.Add(new ChoiceData { Text = "[Hand over " + a.Supply.Count + " " + UnitName(listener, a.Supply.Blueprint) + ".]", Target = "",
                        Actions = new List<ConversationParam> { new ConversationParam { Key = SupplyAction, Value = c.Id + "|" + a.Id } } });
                AddLiquidSupplyChoices(n, c, a, speaker, listener);
                AddMaterialSupplyChoice(n, c, a, speaker, listener);
                if (a.HasCarry && ConcernItems.FindCargo(listener, a.Carry.Item, ConcernItems.CargoKey(c.Id, a.Id)) == null)
                    n.Choices.Add(new ChoiceData { Text = "[I'll carry " + a.Carry.ItemName + " to the " + SplitWords(a.Carry.Recipient).ToLowerInvariant() + " at " + a.Carry.Place + ".]", Target = "",
                        Actions = new List<ConversationParam> { new ConversationParam { Key = IssueCargoAction, Value = c.Id + "|" + a.Id } } });
            }
            foreach (var a in c.Approaches)
                if (a.Offer != null && a.Offer.Count > 0 && !string.IsNullOrEmpty(a.OfferText) && !OfferFulfilled(a, listener)
                    && ConversationPredicates.CheckAll(a.OfferRequires, speaker, listener))
                    n.Choices.Add(new ChoiceData { Text = "[" + a.OfferText + "]", Target = HasOfferReceipt(a) ? "" : "Start",
                        Actions = new List<ConversationParam> { new ConversationParam { Key = OfferAction, Value = c.Id + "|" + a.Id } } });
            AddPartsQuestion(n, c, speaker, listener);
            n.Choices.Add(new ChoiceData { Text = "[I'm giving this up. I'm telling you so.]", Target = "",
                Actions = new List<ConversationParam> { new ConversationParam { Key = RefuseAction, Value = c.Id } } });
            return n;
        }

        internal static string WorkReceipt(ConcernApproachData approach)
            => approach.HasDecisionReceipt ? approach.DecisionReceipt
                : SiteOffer(approach) ? "Repair complete."
                : approach.HasSupply ? "Supplies received." : approach.HasCarry ? "Delivery accepted." : "Payment accepted.";

        static NodeData CommittedStatusNode(ConcernData concern, ConcernApproachData approach, Entity speaker, Entity listener,
            string deliveryReply = null)
        {
            bool atIssuer = speaker != null && OwnedBy(concern, speaker, PlaceOf(speaker));
            var state = StateOf(concern, speaker, listener);
            var text = new StringBuilder();
            if (deliveryReply != null) text.Append('"').Append(deliveryReply).Append("\"\n\n");
            text.Append("[x] ").Append(approach.Objective).Append("\n\n")
                .Append(WorkReceipt(approach));
            if (IsCashSettlement(approach))
                foreach (var alternative in concern.Approaches)
                    if (alternative.HasCarry && ConcernItems.FindCargo(listener, alternative.Carry.Item,
                            ConcernItems.CargoKey(concern.Id, alternative.Id)) != null)
                        text.Append(" You no longer need to deliver ").Append(alternative.Carry.ItemName).Append('.');
            if (state == State.Working)
                text.Append(atIssuer ? "\n\nReport here after your next turn."
                    : $" After your next turn, return to {ReturnTo(concern)} at {concern.Place} to report the job.");
            var node = Node(deliveryReply == null ? "status|" + concern.Id : "delivered|" + concern.Id + "|" + approach.Id, text.ToString());
            if (state == State.Reportable && atIssuer) node.Choices.Add(Open("[Report back.]", "report|" + concern.Id));
            node.Choices.Add(Back());
            return node;
        }

        static ConcernApproachData SelectedApproach(ConcernData c)
        {
            int choice = NarrativeStatePart.Current?.GetFact(ConcernRegistry.ApproachFact(c.Id)) ?? 0;
            return choice > 0 && choice <= c.Approaches.Count ? c.Approaches[choice - 1] : null;
        }

        // Neither a local rumor nor another incumbent's work is a personal memory.
        public static string PersonalGreeting(string original, Entity speaker, Entity listener, string node)
        {
            if (node != "Start" || speaker?.SpatialZone == null || listener?.SpatialZone != speaker.SpatialZone
                || speaker.HasPart<HouseDramaPart>() || StoryletPart.Current == null) return original;
            foreach (var c in ConcernRegistry.All)
            {
                if (!c.PersonalGiver || string.IsNullOrEmpty(c.Greeting) || c.Owner != speaker.BlueprintName
                    || !OwnedBy(c, speaker, PlaceOf(speaker))) continue;
                var state = StateOf(c, speaker, listener);
                if (state == State.Done && RecordedGiver(c)?.GiverId == speaker.ID
                    && NarrativeStatePart.Current?.GetFact(ConcernRegistry.ReportedFact(c.Id)) == 1)
                    return SelectedApproach(c)?.AfterReport ?? original;
                if (state == State.Offerable) return c.Greeting;
            }
            return original;
        }

        static NodeData ReportNode(ConcernData c, ConcernApproachData reading)
        {
            string terms = c.Reward?.DescribePayment(ConversationActions.Factory) ?? "";
            var approach = reading ?? SelectedApproach(c);
            string response = approach?.ReportThanks;
            string text = "\"" + (string.IsNullOrWhiteSpace(response) ? c.Thanks : response) + "\"";
            if (reading != null)
            {
                var delivery = c.Approaches.Find(a => a.HasCarry &&
                    AlternativeReading(c, ConcernItems.CargoKey(c.Id, a.Id)) == reading);
                text += "\n\nReporting ends the delivery. You keep " + delivery.Carry.ItemName + ".";
            }
            var n = Node("report|" + c.Id, terms.Length > 0 ? "Reward · " + terms + "\n\n" + text : text);
            string action = terms.Length > 0 ? "[Collect reward.]" : "[Finish the job.]";
            if (reading != null || (approach?.HasRead == true && approach.ReportEffects?.Count > 0))
                action = terms.Length > 0 ? "[Report what I read and collect the reward.]" : "[Report what I read.]";
            n.Choices.Add(new ChoiceData { Text = action, Target = "Start",
                Actions = new List<ConversationParam> { new ConversationParam { Key = ReportAction, Value = c.Id } } });
            if (reading != null) n.Choices.Add(Back());
            return n;
        }

        static NodeData ListNode(string place, Entity speaker, Entity listener)
        {
            var text = new StringBuilder("\"Troubles? Here's what people are carrying:\"\n");
            int count = 0;
            foreach (var c in ConcernRegistry.All)
            {
                if (c.Place != place) continue;
                var state = StateOf(c, speaker, listener);
                if (state != State.Offerable && state != State.Working && state != State.Reportable) continue;
                count++;
                bool here = OwnerIsHere(c, speaker);
                text.Append("\n- ").Append(c.Title).Append(here ? " (ask the " + OwnerName(c) + ")" : " (the " + OwnerName(c) + " is gone)")
                    .Append(state == State.Working ? " - you are on it" : state == State.Reportable && here ? " - waiting to hear from you" : "");
            }
            if (count == 0) text.Append("\nNothing anyone's said out loud.");
            var n = Node("list|" + place, text.ToString());
            n.Choices.Add(Back());
            return n;
        }

        // Dead or away, nobody can be sent to them.
        static bool OwnerIsHere(ConcernData c, Entity speaker)
        {
            var zone = speaker?.SpatialZone;
            if (zone == null) return true;
            foreach (var e in zone.GetReadOnlyEntities())
                if (e.BlueprintName == c.Owner && e.GetStatValue("Hitpoints") > 0 && !CombatSystem.IsDeathHandled(e)) return true;
            return false;
        }

        static string OwnerName(ConcernData c) => string.IsNullOrEmpty(c.Owner) ? "keeper" : SplitWords(c.Owner).ToLowerInvariant();
        static string SplitWords(string s)
        {
            var b = new StringBuilder();
            for (int i = 0; i < s.Length; i++) { if (i > 0 && char.IsUpper(s[i])) b.Append(' '); b.Append(s[i]); }
            return b.ToString();
        }

        // ── actions ──────────────────────────────────────────────────────────

        public static string Accept(Entity speaker, Entity listener, string id)
        {
            var c = ConcernRegistry.Get(id); var sp = StoryletPart.Current;
            if (c == null || sp == null) return "unknown_concern";
            if (WrongGiver(c, speaker, listener)) return "wrong_giver";
            if (StateOf(c, speaker, listener) != State.Offerable) return "not_offerable";
            string q = ConcernRegistry.QuestIdFor(id);
            sp.StartQuest(new QuestState { QuestId = q });
            sp.SetGiver(q, speaker, speaker?.SpatialZone);
            Record("Accepted", speaker, c, null);
            ConcernWorld.ResolveSites(c, speaker?.SpatialZone);
            // A document to read in the place the player is standing in appears now, not on
            // re-entry. Foes are placed only on a real arrival.
            ConcernWorld.OnZoneEntered(listener, listener?.SpatialZone, arriving: false);
            ConcernWorld.InviteGuest(listener, speaker, c);
            return null;
        }

        public static string Refuse(Entity speaker, Entity listener, string id)
        {
            var c = ConcernRegistry.Get(id); var sp = StoryletPart.Current;
            if (c == null || sp == null) return "unknown_concern";
            if (WrongGiver(c, speaker, listener)) return "wrong_giver";
            var state = StateOf(c, speaker, listener);
            if (state != State.Offerable && state != State.Working && state != State.Reportable) return "nothing_to_refuse";
            if (CommittedWork(c) is { } committed) return CommittedWorkRefusal(committed);
            string q = ConcernRegistry.QuestIdFor(id);
            bool refused = state == State.Offerable
                ? sp.DeclineOffer(q, speaker, listener)
                : sp.RefuseQuest(q, listener);
            if (!refused) return "refuse_failed";
            ConversationActions.ExecuteAll(c.Refusal.Effects, speaker, listener);
            var n = Node("refused|" + id, "\"" + c.Refusal.Reply + "\"");
            n.Choices.Add(Back());
            ConversationManager.CurrentNode = n;
            Record("Refused", speaker, c, state.ToString());
            return null;
        }

        public static string Report(Entity speaker, Entity listener, string id)
        {
            var c = ConcernRegistry.Get(id); var sp = StoryletPart.Current;
            if (c == null || sp == null) return "unknown_concern";
            if (WrongGiver(c, speaker, listener)) return "wrong_giver";
            if (PendingReading(c, speaker, listener) is { } reading)
                sp.FinishObjective(ConcernRegistry.QuestIdFor(id), reading.Id, listener);
            if (StateOf(c, speaker, listener) != State.Reportable) return "not_reportable";
            // Complete first and pay only on success: a reward must never be paid for a
            // concern the journal still shows open.
            NarrativeStatePart.Current?.SetFact(ConcernRegistry.ReportedFact(id), 1);
            if (!sp.CompleteQuest(ConcernRegistry.QuestIdFor(id), listener, SelectedApproach(c)?.ReportThanks))
            {
                NarrativeStatePart.Current?.SetFact(ConcernRegistry.ReportedFact(id), 0);
                return "complete_failed";
            }
            var reward = new List<ConversationParam>();
            if (c.Reward.XP > 0) reward.Add(new ConversationParam { Key = "AwardXP", Value = c.Reward.XP.ToString() });
            if (c.Reward.Drams > 0) reward.Add(new ConversationParam { Key = "GiveDrams", Value = c.Reward.Drams.ToString() });
            if (SelectedApproach(c)?.ReportEffects is { } effects) reward.AddRange(effects);
            reward.AddRange(c.Reward.Effects);
            ConversationActions.ExecuteAll(reward, speaker, listener);
            Record("Reported", speaker, c, null);
            return null;
        }

        public static string TakeOffer(Entity speaker, Entity listener, string arg)
        {
            var parts = arg?.Split('|');
            var c = parts != null && parts.Length == 2 ? ConcernRegistry.Get(parts[0]) : null;
            if (c == null) return "unknown_concern";
            if (WrongGiver(c, speaker, listener)) return "wrong_giver";
            if (StateOf(c, speaker, listener) != State.Working) return "not_working";
            var committed = CommittedWork(c);
            if (committed?.HasSupply == true) return CommittedWorkRefusal(committed);
            var a = c.Approaches.Find(x => x.Id == parts[1]);
            if (a == null || a.Offer == null || a.Offer.Count == 0) return "no_offer";
            if (a.HasRead && a.HasDecisionReceipt && (speaker?.SpatialZone == null
                || speaker.SpatialZone != listener?.SpatialZone || !OwnedBy(c, speaker, PlaceOf(speaker))))
                return "wrong_giver";
            if (OfferFulfilled(a, listener)) return "already_done";
            if (!ConversationPredicates.CheckAll(a.OfferRequires, speaker, listener)) return "no_offer";
            if (committed != null) return CommittedWorkRefusal(committed);
            bool receipt = HasOfferReceipt(a);
            if (receipt && NarrativeStatePart.Current == null) return "missing_narrative_state";
            if (!ConversationActions.TryExecuteAll(a.Offer, speaker, listener)) return "offer_refused";
            Record("OfferTaken", speaker, c, a.Id);
            if (receipt && IsDone(c, a))
            {
                // A spoken disclosure can finish the objective right here. Show
                // the reply and payment once, without requiring a dummy turn.
                ConversationManager.CurrentNode = StateOf(c, speaker, listener) == State.Reportable
                    && SelectedApproach(c) == a ? ReportNode(c, null) : CommittedStatusNode(c, a, speaker, listener);
            }
            return null;
        }

        static bool CanFix(Entity actor, PlaceSiteFixData fix) => PlaceSiteRepairs.HasMaterials(actor, fix) && PlaceSiteRepairs.HasTool(actor, fix);

        static string UnitName(Entity actor, string blueprint)
        {
            foreach (var item in actor.GetPart<InventoryPart>().Objects)
                if (item != null && item.BlueprintName == blueprint) return InventoryPart.GetUnitDisplayName(item);
            return SplitWords(blueprint).ToLowerInvariant();
        }

        // A live delivery and a reading can travel together. Crossing the
        // issuer's town doesn't communicate the news. Report makes that choice.
        public static bool ReadCanSettle(Entity listener, string cargo)
        {
            var (c, a) = Resolve(cargo);
            return listener != null && a?.HasCarry == true && (ConcernItems.FindCargo(listener, a.Carry.Item, cargo) == null
                || PlaceOf(listener) == c.Place && AlternativeReading(c, cargo) == null);
        }

        // The trigger pairs the alternatives, regardless of whether the reading
        // changes the settlement on completion or only on collecting payment.
        static ConcernApproachData AlternativeReading(ConcernData c, string cargo)
            => c.Approaches.Find(a => a.HasRead
                && a.Triggers?.Any(t => t.Key == "IfReadCanSettle" && t.Value == cargo) == true);

        // Only an explicit report to the issuer can release the held parcel's
        // gate. Recheck every other condition on preview and again on submission.
        static ConcernApproachData PendingReading(ConcernData c, Entity speaker, Entity listener)
        {
            if (speaker?.SpatialZone == null || speaker.SpatialZone != listener?.SpatialZone
                || !OwnedBy(c, speaker, PlaceOf(speaker))) return null;
            return HeldReading(c, listener);
        }

        internal static string AfterReading(ConcernApproachData approach) =>
            !string.IsNullOrWhiteSpace(approach?.Read?.AfterReading) && ConcernWorld.HasRead(approach.Read)
                ? approach.Read.AfterReading : null;

        internal static string InPackObjective(ConcernData concern, string objective, Entity bearer)
        {
            if (bearer == null) return null;
            foreach (var approach in concern.Approaches)
            {
                var cargo = approach.Carry;
                if (approach.Id != objective || !approach.HasCarry || string.IsNullOrEmpty(cargo.InPackObjective))
                    continue;
                return ConcernItems.FindCargo(bearer, cargo.Item, ConcernItems.CargoKey(concern.Id, objective)) != null
                    && CommittedWork(concern) == null ? JournalObjective(concern, objective, cargo.InPackObjective) : null;
            }
            return null;
        }

        // A bearer may have both routes in hand. Their journal can name the
        // source of the job even when that person is out of sight.
        internal static ConcernApproachData HeldReading(ConcernData c, Entity listener)
        {
            if (listener == null) return null;
            foreach (var delivery in c.Approaches)
            {
                if (!delivery.HasCarry) continue;
                string cargo = ConcernItems.CargoKey(c.Id, delivery.Id);
                var reading = AlternativeReading(c, cargo);
                if (reading != null && StateOf(c, null, listener) == State.Working && CommittedWork(c) == null
                    && ConcernItems.FindCargo(listener, delivery.Carry.Item, cargo) != null
                    && reading.Triggers.All(t => t.Key == "IfReadCanSettle" && t.Value == cargo
                        || ConversationPredicates.Evaluate(t.Key, null, listener, t.Value)))
                    return reading;
            }
            return null;
        }

        static (ConcernData c, ConcernApproachData a) Resolve(string arg)
        {
            var parts = arg?.Split('|');
            var c = parts != null && parts.Length == 2 ? ConcernRegistry.Get(parts[0]) : null;
            return (c, c?.Approaches.Find(x => x.Id == parts[1]));
        }

        /// <summary>HandConcernSupply "concern|approach": all of the count or nothing.</summary>
        public static string HandSupply(Entity speaker, Entity listener, string arg)
        {
            var (c, a) = Resolve(arg);
            if (c == null) return "unknown_concern";
            if (a == null || !a.HasSupply) return "no_supply";
            if (WrongGiver(c, speaker, listener)) return "wrong_giver";
            if (StateOf(c, speaker, listener) != State.Working) return "not_working";
            if (IsDone(c, a)) return "already_done";
            if (CommittedWork(c) is { } committed) return CommittedWorkRefusal(committed);
            if (!string.IsNullOrEmpty(a.Supply.MaterialGrade) || a.Supply.FoodPortions) return "material_supply_requires_quote";
            if (a.Supply.MeasuredUnitsPerItem != 0) return "measured_supply_requires_quote";
            if (!ConcernItems.TakeCarried(listener, a.Supply.Blueprint, a.Supply.Count)) return "short";
            NarrativeStatePart.Current?.SetFact(ConcernRegistry.DoneFact(c.Id, a.Id), 1);
            MessageLog.Add("You hand over " + a.Supply.Count + " " + SplitWords(a.Supply.Blueprint).ToLowerInvariant() + ".");
            Record("SupplyHanded", speaker, c, a.Id);
            ConversationManager.CurrentNode = StatusNode(c, speaker, listener);
            return null;
        }

        static readonly ConditionalWeakTable<NodeData, Dictionary<string, LiquidSupplyQuote>> LiquidSupplyQuotes =
            new ConditionalWeakTable<NodeData, Dictionary<string, LiquidSupplyQuote>>();

        static bool CanHandSupplyInPerson(ConcernData concern, ConcernApproachData approach, Entity speaker, Entity listener)
            => approach.Kind == "Supply" && approach.HasSupply && approach.Supply.Count > 0
                && speaker != null && listener?.HasTag("Player") == true && speaker != listener
                && listener.GetPart<InventoryPart>()?.ParentEntity == listener
                && OwnedBy(concern, speaker, PlaceOf(speaker)) && WorldResourceActions.Nearby(listener, speaker, speaker.SpatialZone)
                && speaker.GetStatValue("Hitpoints") > 0 && !CombatSystem.IsDeathHandled(speaker)
                && listener.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
                && StateOf(concern, speaker, listener) == State.Working && NarrativeStatePart.Current != null;

        static bool CanMeasureSupply(ConcernData concern, ConcernApproachData approach, Entity speaker, Entity listener)
            => LiquidRegistry.IsInitialized && !string.IsNullOrEmpty(approach.Supply?.MeasuredLiquid)
                && LiquidRegistry.Get(approach.Supply.MeasuredLiquid) != null
                && CanHandSupplyInPerson(concern, approach, speaker, listener);

        sealed class FlaskMeasure
        {
            internal readonly Entity Flask;
            internal readonly int Volume, Capacity, Count;
            internal readonly string Liquid;
            readonly string id;
            readonly LiquidVesselPart vessel;
            readonly Part[] parts;

            internal FlaskMeasure(Entity flask, int count)
            {
                Flask = flask; id = flask.ID; parts = flask.Parts.ToArray();
                vessel = flask.GetPart<LiquidVesselPart>();
                Volume = vessel.Volume; Capacity = vessel.Capacity; Liquid = vessel.LiquidId; Count = count;
            }

            internal bool Current(Entity traveler, bool paid)
            {
                int remaining = Volume - (paid ? Count : 0);
                return Flask.ID == id && Flask.Parts.SequenceEqual(parts) && SoundFlask(traveler, Flask, out var current)
                    && current == vessel && vessel.Capacity == Capacity && vessel.Volume == remaining
                    && vessel.LiquidId == (remaining == 0 ? "" : Liquid);
            }

            internal void Pour(InventoryTransaction tx)
            {
                tx.Do(() =>
                {
                    vessel.Volume = Volume - Count;
                    if (vessel.Volume == 0) vessel.LiquidId = "";
                }, () => { vessel.Volume = Volume; vessel.LiquidId = Liquid; });
            }

            internal string Label => StorageLabels.TryRead(Flask, out var label) && !string.IsNullOrEmpty(label.Display)
                ? label.Display + " " + Flask.GetDisplayName() : Flask.GetDisplayName();
        }

        sealed class LiquidSupplyQuote
        {
            internal readonly ConcernData Concern;
            internal readonly ConcernApproachData Approach;
            internal readonly Entity Speaker, Listener;
            internal readonly NarrativeStatePart Narrative;
            internal readonly string Fact, Liquid, ItemName;
            internal readonly int Count;
            internal readonly FlaskMeasure[] Measures;
            internal readonly MaterialPayment[] Items;
            internal readonly InventoryPart Inventory;
            readonly ConcernSupplyData supply;
            readonly string supplyBlueprint;
            readonly int required;
            readonly Zone zone;
            readonly Cell issuerCell, playerCell;
            readonly string speakerId, listenerId;

            internal LiquidSupplyQuote(ConcernData concern, ConcernApproachData approach, Entity speaker, Entity listener,
                FlaskMeasure[] measures, MaterialPayment[] items)
            {
                Concern = concern; Approach = approach; Speaker = speaker; Listener = listener; Measures = measures;
                Narrative = NarrativeStatePart.Current; Fact = ConcernRegistry.DoneFact(concern.Id, approach.Id);
                supply = approach.Supply; Liquid = supply.MeasuredLiquid; Count = measures.Sum(m => m.Count); Items = items;
                supplyBlueprint = supply.Blueprint; required = supply.Count;
                ItemName = UnitName(listener, supplyBlueprint);
                speakerId = speaker.ID; listenerId = listener.ID; Inventory = listener.GetPart<InventoryPart>();
                zone = speaker.SpatialZone; issuerCell = zone.GetEntityCell(speaker); playerCell = zone.GetEntityCell(listener);
            }

            internal string ItemContribution => Items.Length == 0 ? "" : " and give " + (required - Count) + " " + ItemName;

            internal bool Current(bool paid, bool itemsPaid = false) =>
                ConversationManager.Speaker == Speaker && ConversationManager.Listener == Listener
                && CanMeasureSupply(Concern, Approach, Speaker, Listener) && !FactionManager.IsHostile(Speaker, Listener)
                && ReferenceEquals(ConcernRegistry.Get(Concern.Id), Concern) && Concern.Approaches.Contains(Approach)
                && NarrativeStatePart.Current == Narrative && Narrative.GetFact(Fact) == (paid ? 1 : 0)
                && CommittedWork(Concern, paid ? Approach : null) == null
                && Approach.Supply == supply && supply.MeasuredLiquid == Liquid && supply.Count == required
                && (Measures.Length == 1 || supply.MixMeasuredWithItems)
                && (Items.Length == 0 || supply.MixMeasuredWithItems && supply.Blueprint == supplyBlueprint
                    && Items.All(item => item.Current(Listener, Inventory, paid || itemsPaid)))
                && (WorldLocationContext.For(zone) is not { } world || world.ActiveZone == zone)
                && Speaker.SpatialZone == zone && zone.GetEntityCell(Speaker) == issuerCell && zone.GetEntityCell(Listener) == playerCell
                && Speaker.ID == speakerId && Listener.ID == listenerId && Listener.GetPart<InventoryPart>() == Inventory
                && Measures.All(measure => measure.Current(Listener, paid));
        }

        static bool SoundFlask(Entity actor, Entity flask, out LiquidVesselPart vessel)
            => LiquidTransferActions.Vessel(actor, flask, out vessel) && !flask.HasEffect<BrokenEffect>()
                && !flask.HasEffect<FrozenEffect>() && flask.GetPart<DestructiblePart>() is not ({ Gone: true } or { HP: <= 0 })
                && !LocalPorterReservationPart.Blocks(flask);

        static IEnumerable<Entity> SupplyFlasks(Entity listener, string liquid)
            => listener.GetPart<InventoryPart>().Objects.Where(item =>
                SoundFlask(listener, item, out var vessel) && vessel.LiquidId == liquid && vessel.Volume > 0);

        static void AddLiquidSupplyChoices(NodeData node, ConcernData concern, ConcernApproachData approach, Entity speaker, Entity listener)
        {
            if (!CanMeasureSupply(concern, approach, speaker, listener)) return;
            var supply = approach.Supply;
            if (supply.MeasuredUnitsPerItem != 0)
            {
                if (UsesMeasuredInk(supply)) AddMeasuredInkChoices(node, concern, approach, speaker, listener);
                return;
            }
            var eligible = SupplyFlasks(listener, supply.MeasuredLiquid).OrderBy(item => item.ID, StringComparer.Ordinal).ToArray();
            var liquid = LiquidRegistry.Get(supply.MeasuredLiquid);
            int number = 0;
            foreach (var flask in eligible)
            {
                int volume = flask.GetPart<LiquidVesselPart>().Volume;
                var measure = new FlaskMeasure(flask, Math.Min(volume, supply.Count));
                string name = flask.BlueprintName == "LiquidFlask" ? "flask" : measure.Label;
                if (Offer(new[] { measure }, $"{name} {number + 1}, {volume}/{measure.Capacity}")) number++;
            }

            // One explicit combined choice when no single flask contains enough oil.
            // Empty smaller flasks first; the handover shows each source and its exact contribution.
            if (!supply.MixMeasuredWithItems || eligible.Length < 2 || eligible.Any(f => f.GetPart<LiquidVesselPart>().Volume >= supply.Count)) return;
            var measures = new List<FlaskMeasure>();
            int remaining = supply.Count;
            foreach (var flask in eligible.OrderBy(f => f.GetPart<LiquidVesselPart>().Volume))
            {
                var measure = new FlaskMeasure(flask, Math.Min(remaining, flask.GetPart<LiquidVesselPart>().Volume));
                measures.Add(measure); remaining -= measure.Count;
                if (remaining == 0) break;
            }
            Offer(measures.ToArray(), string.Join(", ", measures.Select(m => $"{m.Count} from {m.Label} ({m.Volume}/{m.Capacity})")));

            bool Offer(FlaskMeasure[] selected, string sources)
            {
                int needed = supply.Count - selected.Sum(m => m.Count);
                if (needed > 0 && !supply.MixMeasuredWithItems) return false;
                var items = needed == 0 ? Array.Empty<MaterialPayment>() : MaterialBill(listener, supply, needed).ToArray();
                if (items.Sum(item => item.Units) != needed) return false;
                var quote = new LiquidSupplyQuote(concern, approach, speaker, listener, selected, items);
                if (!quote.Current(false)) return false;
                string token = Guid.NewGuid().ToString("N");
                LiquidSupplyQuotes.GetOrCreateValue(node).Add(token, quote);
                string keep = selected.Length == 1 ? "Keep flask." : "Keep the flasks.";
                node.Choices.Add(new ChoiceData
                {
                    Text = $"[Pour {quote.Count} {liquid.DisplayName} ({sources}){quote.ItemContribution}. {keep}]",
                    Target = "",
                    Actions = new List<ConversationParam> { new ConversationParam { Key = LiquidSupplyAction, Value = token } }
                });
                return true;
            }
        }

        public static string HandLiquidSupply(Entity speaker, Entity listener, string token)
        {
            var node = ConversationManager.CurrentNode;
            if (token != null && node != null && MeasuredInkQuotes.TryGetValue(node, out var inkQuotes)
                && inkQuotes.TryGetValue(token, out var ink))
                return HandMeasuredInk(node, inkQuotes, token, ink, speaker, listener);
            if (token == null || node == null || !LiquidSupplyQuotes.TryGetValue(node, out var quotes)
                || !quotes.TryGetValue(token, out var quote) || quote.Speaker != speaker || quote.Listener != listener
                || ConversationManager.Speaker != speaker || ConversationManager.Listener != listener)
                return "measured_supply_changed";
            quotes.Remove(token);
            if (!quote.Current(false))
            {
                if (CanMeasureSupply(quote.Concern, quote.Approach, speaker, listener))
                {
                    MessageLog.Add("That supply changed. Check the available oil again.");
                    ConversationManager.CurrentNode = StatusNode(quote.Concern, speaker, listener);
                }
                return "measured_supply_changed";
            }
            var tx = new InventoryTransaction();
            try
            {
                if (!tx.TryClaimAction(listener) || !tx.TryClaim(listener, listener, LiquidSupplyAction)
                    || !tx.TryClaim(speaker, listener, LiquidSupplyAction)
                    || !quote.Measures.All(measure => tx.TryClaim(measure.Flask, listener, LiquidSupplyAction))
                    || !ReserveMaterialBill(quote.Items, listener, tx, LiquidSupplyAction)
                    || ConversationManager.CurrentNode != node || !quote.Current(false)) return "measured_supply_changed";
                if (quote.Items.Length != 0 && (!StageMaterialBill(quote.Items, listener, quote.Inventory, tx, LiquidSupplyAction)
                    || !quote.Current(false, itemsPaid: true))) return "measured_supply_changed";
                foreach (var measure in quote.Measures) measure.Pour(tx);
                tx.Do(() => quote.Narrative.SetFact(quote.Fact, 1), () => quote.Narrative.SetFact(quote.Fact, 0));
                tx.BeforeCommit(() => ConversationManager.CurrentNode == node && quote.Current(true));
                tx.Commit();
            }
            catch (InvalidOperationException) when (!tx.IsCommitted) { return "measured_supply_changed"; }
            finally { tx.Rollback(); }
            string measured = quote.Count + (quote.Count == 1 ? " measure of " : " measures of ") + LiquidRegistry.Get(quote.Liquid).DisplayName;
            string kept = quote.Measures.Length == 1 ? "the flask" : "the flasks";
            MessageLog.Add(quote.Items.Length == 0 ? $"You hand over {measured} and keep {kept}."
                : $"You pour {measured}{quote.ItemContribution}. You keep {kept}.");
            Record("SupplyHanded", speaker, quote.Concern, quote.Approach.Id);
            ConversationManager.CurrentNode = StatusNode(quote.Concern, speaker, listener);
            return null;
        }

        /// <summary>IssueConcernCargo "concern|approach": the owner hands over the sealed item,
        /// named and tagged for this concern; again only if the last one is lost.</summary>
        public static string IssueCargo(Entity speaker, Entity listener, string arg)
        {
            var (c, a) = Resolve(arg);
            if (c == null) return "unknown_concern";
            if (WrongGiver(c, speaker, listener)) return "wrong_giver";
            if (a == null || !a.HasCarry) return "no_cargo";
            if (StateOf(c, speaker, listener) != State.Working) return "not_working";
            if (IsDone(c, a)) return "already_done";
            if (CommittedWork(c) is { } committed) return CommittedWorkRefusal(committed);
            string key = ConcernItems.CargoKey(c.Id, a.Id);
            if (ConcernItems.FindCargo(listener, a.Carry.Item, key) != null) return "already_carried";
            var item = ConversationActions.Factory?.CreateEntity(a.Carry.Item);
            if (item == null) return "missing_factory_or_blueprint";
            item.Properties[ConcernItems.CargoProperty] = key;
            var render = item.GetPart<RenderPart>(); if (render != null) render.DisplayName = a.Carry.ItemName;
            var inventory = listener?.GetPart<InventoryPart>();
            if (inventory == null || !inventory.AddObject(item)) return "cannot_carry";
            MessageLog.Add("You take " + a.Carry.ItemName + ".");
            Record("CargoIssued", speaker, c, a.Id);
            ConversationManager.CurrentNode = StatusNode(c, speaker, listener);
            return null;
        }

        /// <summary>DeliverConcernCargo "concern|approach": the recipient takes it and answers.</summary>
        public static string DeliverCargo(Entity speaker, Entity listener, string arg)
        {
            var (c, a) = Resolve(arg);
            if (c == null) return "unknown_concern";
            if (a == null || !a.HasCarry) return "no_cargo";
            if (StateOf(c, speaker, listener) != State.Working) return "not_working";
            if (CommittedWork(c) is { } committed) return CommittedWorkRefusal(committed);
            if (speaker?.BlueprintName != a.Carry.Recipient || PlaceOf(speaker) != a.Carry.Place) return "wrong_recipient";
            string cargoKey = ConcernItems.CargoKey(c.Id, a.Id);
            var item = ConcernItems.FindCargo(listener, a.Carry.Item, cargoKey);
            if (item == null) return "not_carried";
            var narrative = NarrativeStatePart.Current;
            if (narrative == null) return "missing_narrative_state";
            bool legacyRemainder = item.GetPart<StackerPart>()?.StackCount > 1;
            if (!WorldResourceActions.Carried(listener, item, single: false) || LocalPorterReservationPart.Blocks(item)
                || !listener.GetPart<InventoryPart>().TryConsumeOne(item)) return "cannot_hand_over";
            // An old merged stack can prove only one consignment. Keep its remaining units and retire that one spent key.
            if (legacyRemainder && item.GetProperty(ConcernItems.CargoProperty) == cargoKey)
                item.Properties.Remove(ConcernItems.CargoProperty);
            narrative.SetFact(ConcernRegistry.DoneFact(c.Id, a.Id), 1);
            ConversationManager.CurrentNode = CommittedStatusNode(c, a, speaker, listener, a.Carry.Reply ?? "");
            Record("CargoDelivered", speaker, c, a.Id);
            return null;
        }

        static void Record(string kind, Entity speaker, ConcernData c, string detail)
        {
            if (!Diagnostics.Diag.IsChannelEnabled("concern")) return;
            Diagnostics.Diag.Record(category: "concern", kind: kind, actor: speaker,
                payload: new { concern = c.Id, place = c.Place, owner = c.Owner, detail });
        }
    }
}
