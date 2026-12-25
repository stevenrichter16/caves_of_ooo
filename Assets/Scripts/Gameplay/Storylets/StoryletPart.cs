using System.Collections.Generic;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;

namespace CavesOfOoo.Storylets
{
    /// <summary>
    /// World-entity Part that owns the storylet/quest runtime: which one-shot
    /// storylets have already fired, and which quests are active (with their
    /// stage index + turn-of-entry). Implements ISaveSerializable for
    /// round-trip and INarrativeReactor so that StoryletPart can register on
    /// NarrativeStatePart's reactor list and be polled once per TickEnd.
    ///
    /// M2 ships the data + save/load + accessors. M3 fills in OnTickEnd to
    /// drive trigger evaluation and effect dispatch.
    /// </summary>
    public sealed class StoryletPart : Part, ISaveSerializable, INarrativeReactor
    {
        public override string Name => "Storylets";

        /// <summary>
        /// The active StoryletPart for the current game session.
        /// Set by GameBootstrap on fresh boot AND on load. Null outside of play.
        /// </summary>
        public static StoryletPart Current;

        /// <summary>
        /// QS.7 fix: the local player entity, set by GameBootstrap so
        /// tick-driven dispatch can evaluate player-state predicates
        /// (IfHaveItem, IfReputationAtLeast, IfStatAtLeast etc).
        ///
        /// Pre-fix: <see cref="OnTickEnd"/> passed null/null to
        /// <see cref="ConversationPredicates.CheckAll"/>, which made
        /// any predicate that reads `listener` return false. Quests
        /// that used "the player picks up X" as a stage trigger would
        /// silently never advance via tick.
        ///
        /// Set null outside of play. Tick-driven predicates that
        /// dereference this defensively skip when null (matching
        /// the existing M3 null-listener convention).
        /// </summary>
        public static Entity LocalPlayer;

        private readonly HashSet<string> _firedStorylets = new HashSet<string>();
        private readonly Dictionary<string, QuestState> _quests = new Dictionary<string, QuestState>();
        // Ending spine ES.1: the closure-ledger (Docs/ENDING-SPINE.md). One
        // entry per undertaken act; see ClosureLedger.cs for the contract.
        private readonly Dictionary<string, ClosureEntry> _ledger = new Dictionary<string, ClosureEntry>();
        public IReadOnlyDictionary<string, ClosureEntry> Ledger => _ledger;
        public ClosureEntry GetClosure(string questId) => !string.IsNullOrEmpty(questId) && _ledger.TryGetValue(questId, out var e) ? e : null;
        private static int Now => TurnManager.Active?.TickCount ?? 0;
        /// <summary>ES.2: acts outside the quest layer (regional requests) live on the same ledger.</summary>
        public void UndertakeAct(string id, string title)
        {
            if (string.IsNullOrEmpty(id)) return;
            _ledger[id] = new ClosureEntry { QuestId = id, Title = title, State = ClosureState.Open, UndertakenTurn = Now };
            EmitClosure("Undertaken", id, spoken: false);
        }
        public bool CloseAct(string id) { if (!IsOpenAct(id)) return false; End(id, ClosureState.Closed); return true; }
        public bool RefuseAct(string id) { if (!IsOpenAct(id)) return false; End(id, ClosureState.Refused); return true; }
        private bool IsOpenAct(string id) => !string.IsNullOrEmpty(id) && _ledger.TryGetValue(id, out var e) && e.IsOpen;
        /// <summary>ES.3: record who an open act was taken on from, and where.</summary>
        public void SetGiver(string id, Entity giver, Zone zone)
        {
            if (string.IsNullOrEmpty(id) || !_ledger.TryGetValue(id, out var e) || !e.IsOpen) return;
            e.GiverId = giver?.ID; e.GiverName = giver?.GetDisplayName(); e.Where = zone?.ZoneID;
        }
        public void UndertakeAct(string id, string title, Entity giver, Zone zone) { UndertakeAct(id, title); SetGiver(id, giver, zone); }
        private static OverworldZoneManager CurrentManager()
        { var here = SettlementRuntime.ActiveZone; return here != null ? WorldLocationContext.For(here) : null; }
        /// <summary>The original place must be loaded before we can call a giver lost.
        /// A living traveller can still be brought back to finish the act there.</summary>
        public bool IsLost(ClosureEntry e)
        {
            if (e == null || !e.IsOpen || string.IsNullOrEmpty(e.GiverId) || string.IsNullOrEmpty(e.Where)) return false;
            var manager = CurrentManager();
            if (manager == null || !manager.CachedZones.TryGetValue(e.Where, out var home) || home == null) return false;

            var post = ConcernConversation.SharedPost(e);
            // Usually one lookup at home suffices. A recruit can be beside us or
            // have stayed behind. Do not generate a zone or trust a party roster.
            var here = SettlementRuntime.ActiveZone;
            if (LivingGiver(home) || (here != home && LivingGiver(here))) return false;
            foreach (var other in manager.CachedZones.Values)
                if (other != home && other != here && LivingGiver(other)) return false;
            return true;

            bool LivingGiver(Zone zone)
            {
                if (zone == null) return false;
                foreach (var entity in zone.GetReadOnlyEntities())
                {
                    if (post == null ? entity.ID != e.GiverId : !ConcernConversation.HoldsPost(post, entity, e.Where))
                        continue;
                    if (entity.GetStatValue("Hitpoints", 0) > 0 && !CombatSystem.IsDeathHandled(entity)) return true;
                }
                return false;
            }
        }
        public static string PlaceName(string zoneId, OverworldZoneManager manager)
        {
            var (x, y, z) = WorldMap.FromZoneID(zoneId ?? "");
            // ES.5: an out-of-range cell is not a place either (found by the adversarial sweep).
            if (x < 0 || y < 0 || x >= WorldMap.Width || y >= WorldMap.Height) return "where you took it on";
            var poi = manager?.WorldMap?.GetPOI(x, y);
            string place = !string.IsNullOrEmpty(poi?.Name) ? poi.Name : "the wilds at (" + x + "," + y + ")";
            return z > 0 ? "below " + place : place;
        }
        /// <summary>ES.3: how the player is told to end an open act.</summary>
        public string Describe(ClosureEntry e)
        {
            if (e == null) return "";
            string title = ClosureTitle(e);
            if (IsLost(e)) return title + " — " + MissingGiver(e) + "; [R] renounces it.";
            if (ConcernConversation.SharedPost(e) is { } post)
                return title + " — end it with " + ConcernConversation.ReturnTo(post, null) + " at " + post.Place + ".";
            if (string.IsNullOrEmpty(e.GiverName)) return title + " — end it where you took it on.";
            return title + " — end it with " + e.GiverName + " at " + PlaceName(e.Where, CurrentManager()) + ".";
        }
        private static string MissingGiver(ClosureEntry e) => ConcernConversation.SharedPost(e) is { } post
            ? ConcernConversation.ReturnTo(post, null) + "'s post in " + post.Place + " is vacant"
            : (string.IsNullOrEmpty(e.GiverName) ? "its giver" : e.GiverName) + " is gone";

        /// <summary>ES.3: renounce every lost act aloud — a spoken end for an act whose giver is gone.
        /// Only lost acts are touched. Returns how many were ended.</summary>
        public int RenounceLost(Entity actor = null)
        {
            int n = 0;
            foreach (var e in new List<ClosureEntry>(_ledger.Values))
            {
                if (!IsLost(e)) continue;
                _quests.Remove(e.QuestId); _failedQuests.Remove(e.QuestId);
                End(e.QuestId, ClosureState.Refused); n++;
                MessageLog.Add("Renounced: " + ClosureTitle(e) + " — " + MissingGiver(e) + ".");
                if (CavesOfOoo.Diagnostics.Diag.IsChannelEnabled("closure"))
                    CavesOfOoo.Diagnostics.Diag.Record(category: "closure", kind: "Renounced", actor: actor, payload: new { questId = e.QuestId, giver = e.GiverId, where = e.Where });
                FireQuestEvent("QuestRefused", e.QuestId);
            }
            return n;
        }
        /// <summary>The name the player reads for a ledger entry.</summary>
        public static string ClosureTitle(ClosureEntry e) => e == null ? "" : !string.IsNullOrEmpty(e.Title) ? e.Title : QuestDisplayName(e.QuestId);
        // QS.2 (Docs/QUEST-SYSTEM.md): tracks quests the player has
        // already completed so quest-not-started checks can rule out
        // already-finished quests, and so quest-givers can offer
        // post-completion dialogue. Persists via Save/Load.
        private readonly HashSet<string> _completedQuests = new HashSet<string>();
        // Q6 (Docs/QUEST-FAILED-TRACKING.md): quests the player has failed.
        // Distinct from never-started so quest-givers can show "you failed
        // this" dialogue (via IfQuestFailed). Cleared on re-StartQuest
        // (re-take) and on completion. Persists via Save/Load.
        private readonly HashSet<string> _failedQuests = new HashSet<string>();

        // ── Fired-storylet API ────────────────────────────────────────────────

        public bool HasFired(string storyletId)
        {
            return !string.IsNullOrEmpty(storyletId) && _firedStorylets.Contains(storyletId);
        }

        public void MarkFired(string storyletId)
        {
            if (string.IsNullOrEmpty(storyletId)) return;
            _firedStorylets.Add(storyletId);
        }

        // ── Quest API ─────────────────────────────────────────────────────────

        public bool IsQuestActive(string questId)
        {
            return !string.IsNullOrEmpty(questId) && _quests.ContainsKey(questId);
        }

        public QuestState GetQuestState(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return null;
            return _quests.TryGetValue(questId, out var s) ? s : null;
        }

        public void StartQuest(QuestState state)
        {
            if (state == null || string.IsNullOrEmpty(state.QuestId)) return;
            // Q4.1: fire QuestStarted only on a genuinely new start (not a
            // re-StartQuest of an already-active quest), so reactors don't
            // double-fire. The state assignment itself stays unconditional.
            bool isNew = !_quests.ContainsKey(state.QuestId);
            _quests[state.QuestId] = state;
            // Q6: re-taking a previously-failed quest clears its failed flag.
            _failedQuests.Remove(state.QuestId);
            if (isNew)
            {
                // ES.1: a (re)taken act is a new undertaking; an earlier end is superseded.
                if (!GuidedLesson.IsLesson(state.QuestId))
                {
                    _ledger[state.QuestId] = new ClosureEntry { QuestId = state.QuestId, State = ClosureState.Open, UndertakenTurn = Now };
                    EmitClosure("Undertaken", state.QuestId, spoken: false);
                }
                FireQuestEvent("QuestStarted", state.QuestId);
                // ALPHA narrative-feedback SM3: quest lifecycle must be
                // visible on screen, not just in diag records.
                MessageLog.Add($"Quest accepted: {DisplayNameFor(state.QuestId)}.");
            }
        }

        public IReadOnlyList<QuestState> GetActiveQuests()
        {
            return new List<QuestState>(_quests.Values);
        }

        // QS.2 (Docs/QUEST-SYSTEM.md): completed-quest API. The
        // `_completedQuests` set + `IsQuestCompleted` / `MarkQuestCompleted`
        // helpers back the IfQuestCompleted + IfQuestNotStarted
        // predicates plus the (forthcoming QS.3) CompleteQuest action.

        public bool IsQuestCompleted(string questId)
        {
            return !string.IsNullOrEmpty(questId) && _completedQuests.Contains(questId);
        }

        /// <summary>
        /// Move a quest from the active dict to the completed set.
        /// Idempotent: calling on an already-completed quest is a no-op,
        /// calling on a never-started quest just adds to completed
        /// (defensive — content shouldn't rely on this branch).
        /// </summary>
        public void MarkQuestCompleted(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return;
            _quests.Remove(questId);
            _completedQuests.Add(questId);
            // Q6: completed-wins — a completed quest is not "failed".
            _failedQuests.Remove(questId);
            End(questId, ClosureState.Closed);
        }

        /// <summary>Record a spoken no at the pitch, before any quest was accepted.
        /// Keep the giver and place without notifying quest-start listeners.</summary>
        internal bool DeclineOffer(string questId, Entity giver, Entity actor)
        {
            if (string.IsNullOrEmpty(questId) || giver == null || GuidedLesson.IsLesson(questId)
                || IsQuestActive(questId) || IsQuestCompleted(questId) || IsQuestFailed(questId)) return false;
            var entry = GetClosure(questId);
            if (entry != null && !entry.IsOpen) return false;
            if (entry == null) _ledger[questId] = new ClosureEntry { QuestId = questId, State = ClosureState.Open };
            SetGiver(questId, giver, giver.SpatialZone);
            return RecordRefusal(questId, actor, declined: true);
        }

        /// <summary>End an active act by a spoken no. A silent drop via
        /// <see cref="RemoveActiveQuest"/> leaves the ledger entry open.</summary>
        public bool RefuseQuest(string questId, Entity actor = null)
        {
            if (string.IsNullOrEmpty(questId)) return false;
            if (!_quests.ContainsKey(questId))
            { EmitQuestRejected("RefuseQuest", "quest_not_active", questId, actor: actor); return false; }
            _quests.Remove(questId);
            _failedQuests.Remove(questId);
            return RecordRefusal(questId, actor, declined: false);
        }

        private bool RecordRefusal(string questId, Entity actor, bool declined)
        {
            End(questId, ClosureState.Refused);
            string title = DisplayNameFor(questId);
            MessageLog.Add(declined ? $"You declined {title}." : $"Ended aloud: {title}.");
            if (CavesOfOoo.Diagnostics.Diag.IsChannelEnabled("quest"))
                CavesOfOoo.Diagnostics.Diag.Record(category: "quest", kind: "Refused", actor: actor, payload: new { questId });
            FireQuestEvent("QuestRefused", questId);
            return true;
        }

        /// <summary>Read the ledger: counts and every open act by id. Reading has no
        /// side effects beyond a <c>closure/Read</c> diag record.</summary>
        public ClosureReading ReadLedger(Entity actor = null)
        {
            var reading = new ClosureReading();
            foreach (var e in _ledger.Values)
            {
                if (e.State == ClosureState.Closed) reading.Closed++;
                else if (e.State == ClosureState.Refused) reading.Refused++;
                else { reading.Open++; reading.OpenIds.Add(e.QuestId); if (IsLost(e)) reading.Lost++; }
            }
            reading.OpenIds.Sort(System.StringComparer.Ordinal);
            foreach (var id in reading.OpenIds) reading.Descriptions.Add(Describe(_ledger[id]));
            if (CavesOfOoo.Diagnostics.Diag.IsChannelEnabled("closure"))
                CavesOfOoo.Diagnostics.Diag.Record(category: "closure", kind: "Read", actor: actor,
                    payload: new { closed = reading.Closed, refused = reading.Refused, open = reading.Open, lost = reading.Lost, openIds = string.Join(",", reading.OpenIds) });
            return reading;
        }

        private void End(string questId, ClosureState state)
        {
            if (GuidedLesson.IsLesson(questId)) return;
            if (!_ledger.TryGetValue(questId, out var entry))
                _ledger[questId] = entry = new ClosureEntry { QuestId = questId };
            entry.State = state; entry.EndedTurn = Now; entry.Spoken = true;
            EmitClosure(state == ClosureState.Closed ? "Closed" : "Refused", questId, spoken: true);
        }

        private static void EmitClosure(string kind, string questId, bool spoken)
        {
            if (CavesOfOoo.Diagnostics.Diag.IsChannelEnabled("closure"))
                CavesOfOoo.Diagnostics.Diag.Record(category: "closure", kind: kind, payload: new { questId, spoken });
        }

        public IReadOnlyCollection<string> GetCompletedQuests()
        {
            return new List<string>(_completedQuests);
        }

        /// <summary>
        /// QS.3: drop a quest from the active dict WITHOUT moving it
        /// to the completed set. Used by the FailQuest action to
        /// allow the player to re-take the quest later
        /// (IfQuestNotStarted returns true again post-fail). v1:
        /// no separate _failedQuests tracking — see
        /// Docs/QUEST-SYSTEM.md self-review 🟡.
        /// </summary>
        public void RemoveActiveQuest(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return;
            // A silent drop: the act stays Open on the ledger (never written off).
            if (_quests.Remove(questId)) EmitClosure("Dropped", questId, spoken: false);
        }

        /// <summary>
        /// QS.3 cold-eye fix #1: single source of truth for quest
        /// completion side effects. Centralizes the
        /// MarkQuestCompleted state mutation + the quest/Completed
        /// diag record emission. Callers pass `actor` so the diag
        /// substrate can record whether completion was player-driven
        /// (CompleteQuest action passes listener) or world-driven
        /// (AdvanceQuestStage's auto-complete passes null).
        ///
        /// Pre-fix: the action AND the AdvanceQuestStage helper each
        /// emitted their own quest/Completed Diag.Record with
        /// hand-rolled identical payloads. A future payload-shape
        /// change would have needed updates in both places. Fix #1+#3
        /// (Docs/QUEST-SYSTEM.md self-review): one place fires the
        /// diag, one parameter shape, no drift.
        ///
        /// No-op (returns false) on unknown / already-completed quests
        /// so callers don't double-fire.
        /// </summary>
        /// <summary>Display text for quest lifecycle messages: the
        /// registry quest's Name when known, else the raw id.</summary>
        private static string DisplayNameFor(string questId)
            => QuestDisplayName(questId);

        /// <summary>
        /// The player-facing title of a quest: its authored
        /// <see cref="QuestData.Name"/> when it has one, else the raw id.
        ///
        /// <para>Public because the quest-log UI needs the same answer
        /// as the message log — two surfaces disagreeing about what a
        /// quest is called is exactly the bug this seam removes.</para>
        ///
        /// <para>Never blank for a non-empty id: unknown quests (a save
        /// referencing removed content) fall back to the id rather than
        /// rendering nothing.</para>
        /// </summary>
        public static string QuestDisplayName(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return questId;
            var quest = StoryletRegistry.FindQuest(questId);
            return string.IsNullOrEmpty(quest?.Name) ? questId : quest.Name;
        }

        public bool CompleteQuest(string questId, Entity actor = null)
        {
            if (string.IsNullOrEmpty(questId)) return false;
            if (!_quests.ContainsKey(questId))
            { EmitQuestRejected("CompleteQuest", "quest_not_active", questId, actor: actor); return false; }

            var quest = StoryletRegistry.FindQuest(questId);
            int totalStages = quest?.Stages?.Count ?? 0;

            MarkQuestCompleted(questId);
            MessageLog.Add($"Quest complete: {DisplayNameFor(questId)}.");

            if (CavesOfOoo.Diagnostics.Diag.IsChannelEnabled("quest"))
            {
                CavesOfOoo.Diagnostics.Diag.Record(
                    category: "quest", kind: "Completed",
                    actor: actor,
                    payload: new { questId, totalStages });
            }
            FireQuestEvent("QuestCompleted", questId);

            // Q7: record the quest's accomplishment (deed text) into the
            // narrative event log — hagiograph-style history (Qud parity:
            // JournalAPI.AddAccomplishment on FinishQuest). `quest` is the
            // blueprint QuestData (registry), still valid after completion.
            var accomplishment = quest?.Accomplishment;
            if (!string.IsNullOrEmpty(accomplishment))
            {
                NarrativeStatePart.Current?.LogEvent(accomplishment);
                if (CavesOfOoo.Diagnostics.Diag.IsChannelEnabled("quest"))
                    CavesOfOoo.Diagnostics.Diag.Record(
                        category: "quest", kind: "Accomplishment", actor: actor,
                        payload: new { questId, accomplishment });
            }
            return true;
        }

        /// <summary>Q4.1: drop an active quest WITHOUT completing it, emit
        /// the quest/Failed diag, and fire the QuestFailed event — the
        /// single source for failure side effects (the FailQuest
        /// conversation action delegates here, mirroring how the
        /// CompleteQuest action delegates to <see cref="CompleteQuest"/>).
        /// No-op (returns false) on an inactive quest. v1: failed quests
        /// can be re-taken (no _failedQuests set — see QUEST-SYSTEM.md 🟡).</summary>
        public bool FailQuest(string questId, Entity actor = null)
        {
            if (string.IsNullOrEmpty(questId)) return false;
            if (!_quests.ContainsKey(questId))
            { EmitQuestRejected("FailQuest", "quest_not_active", questId, actor: actor); return false; }
            RemoveActiveQuest(questId);
            _failedQuests.Add(questId); // Q6: track the failure
            MessageLog.Add($"Quest failed: {DisplayNameFor(questId)}.");
            if (CavesOfOoo.Diagnostics.Diag.IsChannelEnabled("quest"))
            {
                CavesOfOoo.Diagnostics.Diag.Record(
                    category: "quest", kind: "Failed", actor: actor,
                    payload: new { questId });
            }
            FireQuestEvent("QuestFailed", questId);
            return true;
        }

        /// <summary>Q6: has the player failed this quest (and not since
        /// re-taken or completed it)? Backs the IfQuestFailed predicate.</summary>
        public bool IsQuestFailed(string questId)
        {
            return !string.IsNullOrEmpty(questId) && _failedQuests.Contains(questId);
        }

        /// <summary>Q6: snapshot of failed quest IDs (for save + queries).</summary>
        public IReadOnlyCollection<string> GetFailedQuests()
        {
            return new List<string>(_failedQuests);
        }

        // ── Q4.1: quest lifecycle GameEvents (reaction hook) ──────────────────
        // Fired on LocalPlayer (Qud IQuestEvent parity: dispatched to the
        // player so player Parts can react — e.g. open a door on
        // QuestCompleted). Null-guarded: pre-bootstrap / tests with no
        // LocalPlayer skip the event but keep the diag record. Divergence
        // (documented, Docs/QUEST-EVENTS.md): CoO dispatches player-only;
        // Qud also dispatches to global systems (deferred until a consumer
        // needs World).
        private static void FireQuestEvent(string eventId, string questId,
            string objectiveId = null, int fromIndex = -1, int toIndex = -1)
        {
            var player = LocalPlayer;
            if (player == null) return;
            var e = GameEvent.New(eventId);
            e.SetParameter("QuestId", questId);
            if (objectiveId != null) e.SetParameter("ObjectiveId", objectiveId);
            if (fromIndex >= 0)
            {
                e.SetParameter("FromIndex", fromIndex);
                e.SetParameter("ToIndex", toIndex);
            }
            player.FireEventAndRelease(e);
        }

        /// <summary>Observability (CLAUDE.md): every quest gate that can reject
        /// emits a <c>quest/Rejected</c> record naming the gate + reason, so a
        /// "why didn't my quest advance?" debug session starts with a diag_query
        /// (category=quest kind=Rejected) instead of grep + execute_code. Mirrors
        /// the skill-system SkillRejected fix the rule was written for.</summary>
        private static void EmitQuestRejected(string gate, string reason, string questId,
            string objectiveId = null, Entity actor = null)
        {
            if (CavesOfOoo.Diagnostics.Diag.IsChannelEnabled("quest"))
                CavesOfOoo.Diagnostics.Diag.Record(
                    category: "quest", kind: "Rejected", actor: actor,
                    payload: new { gate, reason, questId, objectiveId });
        }

        /// <summary>
        /// QS.3: advance an active quest by one stage. If the new
        /// index is past the terminal stage (Stages.Count - 1), the
        /// quest auto-completes and is moved to the completed set.
        /// Returns the post-advance state's CurrentStageIndex (or
        /// -1 if the quest wasn't active or was completed).
        ///
        /// Centralizes the stage-advance logic so both the
        /// AdvanceQuestStage conversation action AND the QS.4
        /// dispatch loop in OnTickEnd can call into one path.
        /// Keeps the side effects (diag record, auto-completion,
        /// EnteredStageAtTurn update) on a single source of truth.
        ///
        /// QS.3 cold-eye fix #3: <paramref name="actor"/> is threaded
        /// through to the auto-complete branch's diag record so the
        /// substrate can record who triggered the advance (player
        /// action passes listener; tick-driven dispatch passes null).
        /// </summary>
        public int AdvanceQuestStage(string questId, int currentTurn, Entity actor = null)
        {
            if (string.IsNullOrEmpty(questId)) return -1;
            if (!_quests.TryGetValue(questId, out var state)) return -1;

            var quest = StoryletRegistry.FindQuest(questId);
            int totalStages = quest?.Stages?.Count ?? 0;

            int newIndex = state.CurrentStageIndex + 1;
            if (newIndex >= totalStages)
            {
                // Past the last stage — auto-complete via the
                // centralized helper. Diag record + state mutation
                // both live there (cold-eye fix #1).
                CompleteQuest(questId, actor);
                return -1;  // sentinel: quest moved to completed
            }

            int oldIndex = state.CurrentStageIndex;
            state.CurrentStageIndex = newIndex;
            state.EnteredStageAtTurn = currentTurn;
            // BETA AUDIT 🔴 #7 — stage advancement was silent too.
            MessageLog.Add($"Quest updated: {DisplayNameFor(questId)}.");
            // Q3: objectives are scoped to their stage — the new stage
            // starts with none finished.
            state.FinishedObjectives.Clear();

            if (CavesOfOoo.Diagnostics.Diag.IsChannelEnabled("quest"))
            {
                CavesOfOoo.Diagnostics.Diag.Record(
                    category: "quest", kind: "StageAdvanced",
                    actor: actor,
                    payload: new { questId, fromIndex = oldIndex, toIndex = newIndex });
            }
            FireQuestEvent("QuestStageAdvanced", questId, fromIndex: oldIndex, toIndex: newIndex);
            return newIndex;
        }

        /// <summary>Q3.2 — finish an objective in a quest's CURRENT stage.
        /// No-op (returns false) if the quest isn't active, the objective
        /// isn't in the current stage, or it's already finished
        /// (idempotent). On a newly-finished objective: runs its OnEnter
        /// effects (player = listener for rewards), emits
        /// <c>quest/ObjectiveFinished</c>, then advances the stage if all
        /// non-<see cref="QuestObjectiveData.Optional"/> objectives are now
        /// finished (mirrors Qud's CheckQuestFinishState — optional steps
        /// don't gate). Shared by the conversation FinishObjective action
        /// (Q3.3) and the tick dispatch.</summary>
        public bool FinishObjective(string questId, string objectiveId, Entity actor = null)
        {
            if (string.IsNullOrEmpty(questId) || string.IsNullOrEmpty(objectiveId)) return false;
            if (!_quests.TryGetValue(questId, out var state))
            { EmitQuestRejected("FinishObjective", "quest_not_active", questId, objectiveId, actor); return false; }

            var quest = StoryletRegistry.FindQuest(questId);
            if (quest?.Stages == null)
            { EmitQuestRejected("FinishObjective", "no_quest_definition", questId, objectiveId, actor); return false; }
            if (state.CurrentStageIndex < 0 || state.CurrentStageIndex >= quest.Stages.Count)
            { EmitQuestRejected("FinishObjective", "stage_out_of_range", questId, objectiveId, actor); return false; }
            var stage = quest.Stages[state.CurrentStageIndex];
            if (stage.Objectives == null || stage.Objectives.Count == 0)
            { EmitQuestRejected("FinishObjective", "stage_has_no_objectives", questId, objectiveId, actor); return false; }

            // The objective must belong to the CURRENT stage.
            QuestObjectiveData obj = null;
            for (int i = 0; i < stage.Objectives.Count; i++)
                if (stage.Objectives[i].ID == objectiveId) { obj = stage.Objectives[i]; break; }
            if (obj == null)
            { EmitQuestRejected("FinishObjective", "objective_not_in_current_stage", questId, objectiveId, actor); return false; }

            if (!state.FinishedObjectives.Add(objectiveId))
            { EmitQuestRejected("FinishObjective", "already_finished", questId, objectiveId, actor); return false; }

            // BETA AUDIT 🔴 #7 — objective completion was completely
            // SILENT; the player had no idea progress happened.
            MessageLog.Add(string.IsNullOrEmpty(obj.Text)
                ? "Objective complete."
                : $"Objective complete: {obj.Text}");

            // Per-objective effects (Qud per-step reward parity). Player is
            // the listener so AwardXP/GiveDrams/GiveItem target the player.
            if (obj.OnEnter != null && obj.OnEnter.Count > 0)
                ConversationActions.ExecuteAll(obj.OnEnter, null, actor ?? LocalPlayer);

            if (CavesOfOoo.Diagnostics.Diag.IsChannelEnabled("quest"))
                CavesOfOoo.Diagnostics.Diag.Record(
                    category: "quest", kind: "ObjectiveFinished", actor: actor,
                    payload: new { questId, objectiveId, stageId = stage.ID });
            FireQuestEvent("QuestObjectiveFinished", questId, objectiveId);

            // Stage advances once all non-Optional objectives are finished.
            if (AllRequiredObjectivesFinished(stage, state))
            {
                int currentTurn = TurnManager.Active?.TickCount ?? 0;
                int newIndex = AdvanceQuestStage(questId, currentTurn, actor);
                if (newIndex >= 0 && newIndex < quest.Stages.Count
                    && quest.Stages[newIndex].OnEnter != null)
                {
                    ConversationActions.ExecuteAll(
                        quest.Stages[newIndex].OnEnter, null, actor ?? LocalPlayer);
                }
            }
            return true;
        }

        /// <summary>Q3.2 — has the given objective been finished in the
        /// quest's current stage? Backs the IfObjectiveFinished predicate
        /// (Q3.3) + the quest log (Q3.4).</summary>
        public bool IsObjectiveFinished(string questId, string objectiveId)
        {
            if (_quests.TryGetValue(questId, out var state))
                return state.FinishedObjectives.Contains(objectiveId);
            return false;
        }

        /// <summary>True iff every non-Optional objective in the stage is in
        /// the finished set. An all-Optional stage is trivially complete.</summary>
        private static bool AllRequiredObjectivesFinished(QuestStageData stage, QuestState state)
        {
            for (int i = 0; i < stage.Objectives.Count; i++)
            {
                var o = stage.Objectives[i];
                if (o.Optional) continue;
                if (!state.FinishedObjectives.Contains(o.ID)) return false;
            }
            return true;
        }

        // ── INarrativeReactor — single-pass dispatch ──────────────────────────

        // Reused tick-scoped buffers to avoid per-tick allocations.
        private readonly List<StoryletData> _eligibleScratch = new List<StoryletData>();
        // QS.4: snapshot of (questId, advance-to-stage-index) pairs eligible
        // to advance this tick. Snapshotting before mutating preserves
        // single-pass deterministic semantics (a quest whose stage-N
        // OnEnter flips stage-(N+1)'s trigger does NOT cascade to
        // stage-(N+1) the same tick).
        private readonly List<string> _eligibleQuestAdvances = new List<string>();
        // Q3.2: snapshot of (questId, objectiveId) pairs whose objective
        // triggers passed this tick — finished in pass 2. Same single-pass
        // discipline as _eligibleQuestAdvances (snapshot before mutating, so
        // an objective finish that advances the stage doesn't cascade into
        // the new stage's objectives the same tick).
        private readonly List<(string questId, string objId)> _eligibleObjectiveFinishes
            = new List<(string, string)>();

        /// <summary>
        /// Polled once per TickEnd via NarrativeStatePart's reactor list.
        ///
        /// Single-pass dispatch (M3 contract preserved through M4):
        /// snapshot eligibility at the top of the tick, then fire effects.
        /// A storylet/quest-stage whose effect mutates the FactBag in a way
        /// that flips ANOTHER storylet/quest-stage's predicate does NOT
        /// cause that other one to fire this tick — the second one fires
        /// next tick. Keeps test order deterministic and avoids the
        /// "infinite cascade in one tick" footgun.
        ///
        /// QS.4 (Docs/QUEST-SYSTEM.md): quest dispatch loop. For each
        /// active quest, evaluate the CURRENT stage's Triggers. If they
        /// all pass, advance via the centralized AdvanceQuestStage helper
        /// (which fires the quest/StageAdvanced or quest/Completed diag)
        /// and execute the new stage's OnEnter effects.
        ///
        /// Tick-driven advances pass null/null for speaker/listener — same
        /// constraint as M3's storylet effect dispatch. Content authors
        /// should know that GiveItem-style player-targeted actions don't
        /// have an actor context in tick-dispatch; those should live on
        /// player-initiated AdvanceQuestStage actions instead.
        /// </summary>
        public void OnTickEnd(NarrativeStatePart state)
        {
            _eligibleScratch.Clear();
            _eligibleQuestAdvances.Clear();
            _eligibleObjectiveFinishes.Clear();

            // QS.7 fix: thread the local player through tick dispatch
            // so player-state predicates (IfHaveItem, IfReputationAtLeast)
            // can evaluate. LocalPlayer null = pre-bootstrap or test
            // context that didn't set it; predicates that dereference
            // listener defensively return false in that case.
            Entity player = LocalPlayer;

            // Pass 1A: storylet eligibility (M3, now with player listener).
            var all = StoryletRegistry.GetAll();
            for (int i = 0; i < all.Count; i++)
            {
                var s = all[i];
                if (s == null || string.IsNullOrEmpty(s.ID)) continue;
                if (s.IsQuest) continue;  // quests handled in pass 1B
                if (s.OneShot && _firedStorylets.Contains(s.ID)) continue;

                if (!ConversationPredicates.CheckAll(s.Triggers, null, player))
                    continue;

                _eligibleScratch.Add(s);
            }

            // Pass 1B (QS.4): quest stage-trigger eligibility. Snapshot
            // QuestId only — we re-resolve QuestState in pass 2 because
            // the dict can mutate during dispatch (auto-completions
            // remove entries; intentional but means iterating a stale
            // QuestState reference would be brittle).
            var activeQuests = GetActiveQuests();
            for (int i = 0; i < activeQuests.Count; i++)
            {
                var qs = activeQuests[i];
                if (qs == null || string.IsNullOrEmpty(qs.QuestId)) continue;

                var qd = StoryletRegistry.FindQuest(qs.QuestId);
                if (qd == null) continue;
                if (qs.CurrentStageIndex < 0
                    || qs.CurrentStageIndex >= qd.Stages.Count) continue;

                var stage = qd.Stages[qs.CurrentStageIndex];

                if (stage.Objectives != null && stage.Objectives.Count > 0)
                {
                    // Q3.2: objective-based stage. Snapshot each UNFINISHED
                    // objective whose own Triggers all pass. (Stage advance
                    // happens in pass 2 when the last required one finishes.)
                    for (int j = 0; j < stage.Objectives.Count; j++)
                    {
                        var obj = stage.Objectives[j];
                        if (obj == null || string.IsNullOrEmpty(obj.ID)) continue;
                        if (qs.FinishedObjectives.Contains(obj.ID)) continue;
                        if (!ConversationPredicates.CheckAll(obj.Triggers, null, player)) continue;
                        _eligibleObjectiveFinishes.Add((qs.QuestId, obj.ID));
                    }
                }
                else
                {
                    // Legacy stage-trigger path (unchanged) — advance when
                    // the stage's own Triggers pass.
                    if (ConversationPredicates.CheckAll(stage.Triggers, null, player))
                        _eligibleQuestAdvances.Add(qs.QuestId);
                }
            }

            // Pass 2A: storylet effect dispatch.
            for (int i = 0; i < _eligibleScratch.Count; i++)
            {
                var s = _eligibleScratch[i];
                ConversationActions.ExecuteAll(s.Effects, null, player);
                if (s.OneShot)
                    _firedStorylets.Add(s.ID);

                // Cold-eye finding, Docs/FELLING-W1-W2-PLAN.md SM8: this
                // dispatch had ZERO diag emission — invisible until
                // SillHearsIt became the first non-quest storylet ever to
                // exercise it (all 11 prior storylet files are quests,
                // handled in pass 2B/2C below, which already diag).
                if (CavesOfOoo.Diagnostics.Diag.IsChannelEnabled("event"))
                {
                    CavesOfOoo.Diagnostics.Diag.Record(
                        category: "event", kind: "StoryletFired",
                        actor: player,
                        payload: new { storyletId = s.ID, oneShot = s.OneShot });
                }
            }

            // Pass 2B (QS.4): quest stage-advance dispatch. Goes through
            // AdvanceQuestStage helper so auto-completion + diag records
            // emit on a single source of truth (same path the
            // AdvanceQuestStage conversation action uses).
            int currentTurn = TurnManager.Active?.TickCount ?? 0;
            for (int i = 0; i < _eligibleQuestAdvances.Count; i++)
            {
                string questId = _eligibleQuestAdvances[i];
                int newIndex = AdvanceQuestStage(questId, currentTurn, actor: player);
                if (newIndex < 0) continue;  // auto-completed

                // Fire OnEnter for the new stage. listener=player so
                // GiveItem/AwardXP/GiveDrams target the right recipient.
                var quest = StoryletRegistry.FindQuest(questId);
                if (quest != null && newIndex < quest.Stages.Count
                    && quest.Stages[newIndex].OnEnter != null)
                {
                    ConversationActions.ExecuteAll(
                        quest.Stages[newIndex].OnEnter, null, player);
                }
            }

            // Pass 2C (Q3.2): objective finishes. FinishObjective runs the
            // objective's OnEnter + advances the stage when the last
            // required objective is done. Snapshotted in pass 1B, so an
            // advance here does NOT evaluate the new stage this tick.
            for (int i = 0; i < _eligibleObjectiveFinishes.Count; i++)
            {
                var pair = _eligibleObjectiveFinishes[i];
                FinishObjective(pair.questId, pair.objId, player);
            }

            _eligibleScratch.Clear();
            _eligibleQuestAdvances.Clear();
            _eligibleObjectiveFinishes.Clear();
        }

        // ── ISaveSerializable ─────────────────────────────────────────────────

        public void Save(SaveWriter writer)
        {
            writer.Write(_firedStorylets.Count);
            foreach (var id in _firedStorylets)
                writer.WriteString(id);

            writer.Write(_quests.Count);
            foreach (var kvp in _quests)
            {
                writer.WriteString(kvp.Key);
                writer.WriteString(kvp.Value.QuestId);
                writer.Write(kvp.Value.CurrentStageIndex);
                writer.Write(kvp.Value.EnteredStageAtTurn);
            }

            // QS.2: completed-quest set. Append-after-quests so old
            // save files (without this section) can still load — Load
            // checks for end-of-section before reading.
            writer.Write(_completedQuests.Count);
            foreach (var id in _completedQuests)
                writer.WriteString(id);

            // Q3: per-quest finished-objectives (current stage). A SEPARATE
            // trailing section (not inline in the quest loop) so the
            // pre-Q3 byte layout is unchanged and old saves load via the
            // EOF guard in Load(). Keyed by the same dict key as _quests.
            writer.Write(_quests.Count);
            foreach (var kvp in _quests)
            {
                writer.WriteString(kvp.Key);
                var fo = kvp.Value.FinishedObjectives;
                writer.Write(fo?.Count ?? 0);
                if (fo != null)
                    foreach (var oid in fo)
                        writer.WriteString(oid);
            }

            // Q6: failed-quest set. Another trailing section (after the Q3
            // objectives section) with its own EOF guard in Load — pre-Q6
            // saves load with an empty set, no format break.
            writer.Write(_failedQuests.Count);
            foreach (var id in _failedQuests)
                writer.WriteString(id);

            // ES.1: closure-ledger section, appended so older readers stop before it.
            // ES.3: a negative first value is a version marker (-2 = v2); v1 had no giver fields.
            writer.Write(-2);
            writer.Write(_ledger.Count);
            foreach (var e in _ledger.Values)
            {
                writer.WriteString(e.QuestId);
                writer.Write((int)e.State);
                writer.Write(e.UndertakenTurn);
                writer.Write(e.EndedTurn);
                writer.Write(e.Spoken ? 1 : 0);
                writer.WriteString(e.Title ?? "");
                writer.WriteString(e.GiverId ?? ""); writer.WriteString(e.GiverName ?? ""); writer.WriteString(e.Where ?? "");
            }
        }

        public void Load(SaveReader reader)
        {
            _firedStorylets.Clear();
            int firedCount = reader.ReadInt();
            for (int i = 0; i < firedCount; i++)
                _firedStorylets.Add(reader.ReadString());

            _quests.Clear();
            int questCount = reader.ReadInt();
            for (int i = 0; i < questCount; i++)
            {
                string key = reader.ReadString();
                var state = new QuestState
                {
                    QuestId = reader.ReadString(),
                    CurrentStageIndex = reader.ReadInt(),
                    EnteredStageAtTurn = reader.ReadInt()
                };
                _quests[key] = state;
            }

            // QS.2: completed-quest set. SaveReader.ReadInt wraps
            // BinaryReader.ReadInt32 which THROWS EndOfStreamException
            // on EOF (verified at SaveSystem.cs:151). For forward-compat
            // with pre-QS.2 saves that didn't write this section, catch
            // the EOF and default to an empty set. Quests-completed-
            // pre-QS.2 didn't exist as a concept anyway, so empty is
            // correct.
            _completedQuests.Clear();
            try
            {
                int completedCount = reader.ReadInt();
                for (int i = 0; i < completedCount; i++)
                    _completedQuests.Add(reader.ReadString());
            }
            catch (System.IO.EndOfStreamException)
            {
                // Pre-QS.2 save file — completed-quests section wasn't
                // written. Leaving _completedQuests empty is correct.
                // (Pre-QS.2 also predates Q3, so the objectives section
                // below is absent too; its own EOF guard handles that.)
            }

            // Q3: finished-objectives section (trailing, EOF-defensive for
            // pre-Q3 saves — same forward-compat pattern as completed-quests).
            // Match entries into the already-loaded _quests by key; default
            // (empty set) stands for quests not present in this section.
            try
            {
                int qoCount = reader.ReadInt();
                for (int i = 0; i < qoCount; i++)
                {
                    string key = reader.ReadString();
                    int objCount = reader.ReadInt();
                    var set = new HashSet<string>();
                    for (int j = 0; j < objCount; j++)
                        set.Add(reader.ReadString());
                    if (_quests.TryGetValue(key, out var st))
                        st.FinishedObjectives = set;
                }
            }
            catch (System.IO.EndOfStreamException)
            {
                // Pre-Q3 save — no finished-objectives section. Quests keep
                // their default empty FinishedObjectives. Correct.
            }

            // Q6: failed-quest section (trailing, EOF-defensive). Pre-Q6
            // saves (no section) load with an empty failed set.
            _failedQuests.Clear();
            try
            {
                int failedCount = reader.ReadInt();
                for (int i = 0; i < failedCount; i++)
                    _failedQuests.Add(reader.ReadString());
            }
            catch (System.IO.EndOfStreamException)
            {
                // Pre-Q6 save — no failed-quests section. Empty is correct.
            }

            _ledger.Clear();
            bool ledgerRead = false;
            try
            {
                int first = reader.ReadInt(); int version = first < 0 ? -first : 1; int ledgerCount = first < 0 ? reader.ReadInt() : first;
                for (int i = 0; i < ledgerCount; i++)
                {
                    var e = new ClosureEntry { QuestId = reader.ReadString(), State = (ClosureState)reader.ReadInt(), UndertakenTurn = reader.ReadInt(), EndedTurn = reader.ReadInt() };
                    e.Spoken = reader.ReadInt() == 1;
                    string title = reader.ReadString(); e.Title = string.IsNullOrEmpty(title) ? null : title;
                    if (version >= 2) { string g = reader.ReadString(), gn = reader.ReadString(), w = reader.ReadString(); e.GiverId = g.Length > 0 ? g : null; e.GiverName = gn.Length > 0 ? gn : null; e.Where = w.Length > 0 ? w : null; }
                    _ledger[e.QuestId] = e;
                }
                ledgerRead = true;
            }
            catch (System.IO.EndOfStreamException)
            {
            }
            // An older save has no ledger: project it from the quest sets so no
            // act the player already took on goes missing. Completed acts were
            // spoken; active and failed acts are open.
            if (!ledgerRead)
            {
                foreach (var id in _completedQuests) _ledger[id] = new ClosureEntry { QuestId = id, State = ClosureState.Closed, Spoken = true };
                foreach (var id in _quests.Keys) _ledger[id] = new ClosureEntry { QuestId = id, State = ClosureState.Open };
                foreach (var id in _failedQuests) if (!_ledger.ContainsKey(id)) _ledger[id] = new ClosureEntry { QuestId = id, State = ClosureState.Open };
            }
            foreach (var lesson in GuidedLesson.All) _ledger.Remove(lesson.Id);
        }
    }
}
