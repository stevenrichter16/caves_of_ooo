using System.Collections.Generic;
using CavesOfOoo.Core;       // NarrativeStatePart (live counter facts)
using CavesOfOoo.Storylets;
using CavesOfOoo.Concerns;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// Builds the pure-data <see cref="QuestLogSnapshot"/> consumed
    /// by the quest log UI renderer. Pure function — same testability
    /// shape as <c>HotbarStateBuilder</c> + <c>SidebarStateBuilder</c>.
    ///
    /// Per Docs/QUEST-SYSTEM.md QS.6. The renderer side (MonoBehaviour
    /// + Tilemap + 'q' hotkey wiring) is a follow-on commit.
    /// </summary>
    public static class QuestLogStateBuilder
    {
        /// <summary>
        /// Build a snapshot from <see cref="StoryletPart.Current"/>
        /// (or the supplied part for testability). Returns an empty
        /// snapshot when no quests are active or completed — callers
        /// can render an empty-state message without null checks.
        ///
        /// For each active quest, resolves the current stage's ID
        /// from <see cref="StoryletRegistry.FindQuest"/> when
        /// available; falls back to empty string when the quest
        /// blueprint isn't in the registry (defensive — a save
        /// could reference content that's been removed).
        /// </summary>
        public static QuestLogSnapshot Build(StoryletPart part, NarrativeStatePart narrativeState = null)
        {
            if (part == null)
                return new QuestLogSnapshot(null, null);

            // Counter/collect objectives show live progress read from facts.
            // Default to the world singleton; tests pass an explicit instance.
            narrativeState ??= NarrativeStatePart.Current;

            var activeStates = part.GetActiveQuests();
            bool travel = false;
            var local = part == StoryletPart.Current && narrativeState == NarrativeStatePart.Current
                ? StoryletPart.LocalPlayer : null;
            var active = new List<QuestLogActiveEntry>(activeStates.Count);
            for (int i = 0; i < activeStates.Count; i++)
            {
                var s = activeStates[i];
                if (s == null || string.IsNullOrEmpty(s.QuestId)) continue;

                string stageId = string.Empty;
                IReadOnlyList<QuestLogStageRow> stages = System.Array.Empty<QuestLogStageRow>();
                IReadOnlyList<QuestLogObjectiveRow> currentObjectives =
                    System.Array.Empty<QuestLogObjectiveRow>();
                var concern = ConcernRegistry.IsConcernQuest(s.QuestId)
                    ? ConcernRegistry.Get(s.QuestId.Substring(ConcernRegistry.QuestPrefix.Length)) : null;
                var quest = StoryletRegistry.FindQuest(s.QuestId);
                bool waitingToReport = false;
                string heldReading = null;
                var contact = concern == null ? null : part.GetClosure(s.QuestId);
                string inSight = concern == null ? "" : ConcernConversation.InSight(concern, contact, local);
                if (quest != null && quest.Stages != null)
                {
                    // Full ordered stage rows with per-row status (Qud-parity:
                    // mirrors XRL.UI.QuestLog per-stage decoration). Stages
                    // before the current index are Done, the current index is
                    // Current, later stages Pending. Forward-compatible with
                    // the flat-step model (Q3): there, no row is Current.
                    var rows = new List<QuestLogStageRow>(quest.Stages.Count);
                    for (int j = 0; j < quest.Stages.Count; j++)
                    {
                        var status = j < s.CurrentStageIndex ? QuestLogStageStatus.Done
                            : j == s.CurrentStageIndex ? QuestLogStageStatus.Current
                            : QuestLogStageStatus.Pending;
                        string id = quest.Stages[j].ID ?? string.Empty;
                        string label = null;
                        if (concern != null && id == "work" && status == QuestLogStageStatus.Done)
                            label = ResultOf(part, narrativeState, concern) ?? "Work done";
                        if (concern != null && id == "report" && status != QuestLogStageStatus.Done)
                        {
                            // Use this journal's ledger. A shared office can take a
                            // report after turnover, a personal request cannot.
                            string issuer = concern.PersonalGiver ? part.GetClosure(s.QuestId)?.GiverName : null;
                            string person = ConcernConversation.ReturnTo(concern, issuer);
                            label = status == QuestLogStageStatus.Pending ? $"Return to {person} in {concern.Place}"
                                : $"Report to {person} in {concern.Place}";
                            label += inSight;
                        }
                        rows.Add(new QuestLogStageRow(id, status, label));
                    }
                    stages = rows;

                    if (s.CurrentStageIndex >= 0 && s.CurrentStageIndex < quest.Stages.Count)
                    {
                        var stage = quest.Stages[s.CurrentStageIndex];
                        stageId = stage.ID ?? string.Empty;

                        // Q3.4: the current stage's objectives as done/pending
                        // sub-rows. Hidden-and-unfinished are filtered (revealed
                        // only once finished). Done = in the finished set.
                        if (stage.Objectives != null && stage.Objectives.Count > 0)
                        {
                            var objRows = new List<QuestLogObjectiveRow>(stage.Objectives.Count);
                            bool liveWork = concern != null && part == StoryletPart.Current
                                && narrativeState == NarrativeStatePart.Current && stageId == "work";
                            var reading = liveWork
                                ? ConcernConversation.HeldReading(concern, StoryletPart.LocalPlayer) : null;
                            heldReading = reading?.Id;
                            // Dialogue can commit an approach before the storylet's next tick.
                            if (liveWork && ConcernConversation.CommittedWork(concern) is { } committed)
                            {
                                // Preserve the full stage list. The pending report is already
                                // named in the reminder until the next turn makes it available.
                                waitingToReport = true;
                                rows[s.CurrentStageIndex] = new QuestLogStageRow(stageId, QuestLogStageStatus.Current,
                                    ConcernConversation.WorkReceipt(committed));
                                string issuer = concern.PersonalGiver ? part.GetClosure(s.QuestId)?.GiverName : null;
                                string reminder = $"Report to {ConcernConversation.ReturnTo(concern, issuer)} in {concern.Place} after your next turn{inSight}";
                                objRows.Add(new QuestLogObjectiveRow(committed.Id, reminder, false, false));
                            }
                            else for (int k = 0; k < stage.Objectives.Count; k++)
                            {
                                var o = stage.Objectives[k];
                                if (o == null || string.IsNullOrEmpty(o.ID)) continue;
                                bool done = s.FinishedObjectives != null
                                    && s.FinishedObjectives.Contains(o.ID);
                                if (o.Hidden && !done) continue; // hidden until finished

                                // Live progress for counter/collect objectives:
                                // read the IfFact:<fact>:>=:N trigger + current
                                // fact value → "(Current/Target)" in the UI.
                                bool hasProgress = false; int current = 0, target = 0;
                                if (TryGetCounter(o, out string fact, out int n))
                                {
                                    hasProgress = true; target = n;
                                    int raw = narrativeState != null ? narrativeState.GetFact(fact) : 0;
                                    current = raw < 0 ? 0 : (raw > n ? n : raw); // clamp [0, n]
                                }

                                string text = o.Text;
                                if (liveWork && !done)
                                    text = ConcernConversation.InPackObjective(concern, o.ID, StoryletPart.LocalPlayer)
                                        ?? ConcernConversation.JournalObjective(concern, o.ID, text);
                                if (!done && s.QuestId == StillleafArchiveContent.QuestId && o.ID == "choose"
                                    && part == StoryletPart.Current && narrativeState == NarrativeStatePart.Current)
                                    text = StillleafSaltVault.CustodyReminder(StoryletPart.LocalPlayer) + text;
                                if (!done && reading?.Id == o.ID)
                                {
                                    string issuer = concern.PersonalGiver ? part.GetClosure(s.QuestId)?.GiverName : null;
                                    text = $"Tell {ConcernConversation.ReturnTo(concern, issuer)} in {concern.Place} what you read";
                                }
                                objRows.Add(new QuestLogObjectiveRow(
                                    o.ID, text, done, o.Optional, hasProgress, current, target));
                            }
                            currentObjectives = objRows;
                        }
                    }
                }

                // A trip may have been one way to do the work. Once the book is
                // read or a different solution is committed, only a return from
                // another zone still needs the map reminder.
                if (!travel && concern != null)
                {
                    bool away = local?.SpatialZone is { } here && !string.IsNullOrEmpty(contact?.Where)
                        && here.ZoneID != contact.Where;
                    travel = away || (stageId == "work" && !waitingToReport
                        && concern.Approaches.Exists(a =>
                            (a.HasRead && a.Id != heldReading && !string.IsNullOrEmpty(a.Read.Place) && a.Read.Place != concern.Place
                                && (local == null || ConcernConversation.AfterReading(a) == null))
                            || (a.HasCarry && !string.IsNullOrEmpty(a.Carry.Place) && a.Carry.Place != concern.Place)));
                }

                active.Add(new QuestLogActiveEntry(
                    s.QuestId, stageId, s.CurrentStageIndex, s.EnteredStageAtTurn,
                    stages, currentObjectives, concern?.Reward?.DescribePayment(ConversationActions.Factory),
                    chooseOneApproach: concern != null && stageId == "work" && currentObjectives.Count > 1,
                    waitingToReport: waitingToReport));
            }

            // ES.2: titles, not ids; and the ledger's own account of what ended how.
            var completedSet = part.GetCompletedQuests();
            var completed = new List<string>(completedSet.Count);
            int completedLessons = 0;
            foreach (var id in completedSet)
            {
                if (GuidedLesson.IsLesson(id)) completedLessons++;
                string title = StoryletPart.QuestDisplayName(id);
                if (part == StoryletPart.Current && narrativeState != null && narrativeState == NarrativeStatePart.Current
                    && ConcernRegistry.IsConcernQuest(id)
                    && ConcernRegistry.Get(id.Substring(ConcernRegistry.QuestPrefix.Length)) is { } job
                    && narrativeState.GetFact(ConcernRegistry.ReportedFact(job.Id)) == 1)
                {
                    if (ResultOf(part, narrativeState, job) is string result)
                        title += " · " + result;
                }
                completed.Add(title);
            }
            // B.1 (Docs/BREADTH-PASS.md): acts closed outside the quest layer (regional
            // requests) are listed by title; the closure line below already counts them.
            var completedIds = new HashSet<string>(completedSet);
            foreach (var e in part.Ledger.Values)
                if (e.State == ClosureState.Closed && !completedIds.Contains(e.QuestId))
                    completed.Add(StoryletPart.ClosureTitle(e));
            completed.Sort(System.StringComparer.Ordinal);
            var refused = new List<string>(); var unspoken = new List<string>(); int closed = 0, refusedCount = 0, open = 0, lost = 0;
            foreach (var e in part.Ledger.Values)
            {
                if (e.State == ClosureState.Closed) closed++;
                else if (e.State == ClosureState.Refused) { refusedCount++; refused.Add(StoryletPart.ClosureTitle(e)); }
                else
                {
                    open++; bool isLost = part.IsLost(e); if (isLost) lost++;
                    if (!isLost && RegionalSituationNotes.TryProgress(StoryletPart.LocalPlayer, part, e, out var job))
                    {
                        travel |= !job.Ready || local?.SpatialZone?.ZoneID != e.Where;
                        var stages = new[]
                        {
                            new QuestLogStageRow("find", job.Ready ? QuestLogStageStatus.Done : QuestLogStageStatus.Current, job.Pack),
                            new QuestLogStageRow("deliver", job.Ready ? QuestLogStageStatus.Current : QuestLogStageStatus.Pending, job.Return)
                        };
                        active.Add(new QuestLogActiveEntry(e.QuestId, job.Ready ? "deliver" : "find",
                            job.Ready ? 1 : 0, e.UndertakenTurn, stages, paymentOnReturn: job.Pay, displayTitle: job.Title));
                        continue;
                    }
                    // ES.3: active, healthy acts are read under ACTIVE; everything else open is named here.
                    if (isLost || !part.IsQuestActive(e.QuestId)) unspoken.Add(part.Describe(e));
                }
            }
            refused.Sort(System.StringComparer.Ordinal); unspoken.Sort(System.StringComparer.Ordinal);

            return new QuestLogSnapshot(active, completed, refused, closed, refusedCount, open, unspoken, lost, completedLessons, travel);
        }

        private static string ResultOf(StoryletPart part, NarrativeStatePart state, ConcernData job)
        {
            if (part != StoryletPart.Current || state == null || state != NarrativeStatePart.Current) return null;
            int selected = state.GetFact(ConcernRegistry.ApproachFact(job.Id)) - 1;
            if (selected < 0 || selected >= job.Approaches.Count) return null;
            string result = job.Approaches[selected].JournalResult;
            return string.IsNullOrWhiteSpace(result) ? null : result;
        }

        /// <summary>
        /// Parse a counter/collect objective's progress source: an
        /// <c>IfFact:&lt;fact&gt;:&gt;=:N</c> trigger with N &gt; 1. Returns the
        /// fact key + threshold. Only the <c>&gt;=</c> form qualifies (every
        /// counter/collect objective uses it); single-target (N == 1) and
        /// non-IfFact objectives return false so they show no counter.
        /// </summary>
        private static bool TryGetCounter(QuestObjectiveData o, out string fact, out int target)
        {
            fact = null; target = 0;
            if (o?.Triggers == null) return false;
            for (int i = 0; i < o.Triggers.Count; i++)
            {
                var t = o.Triggers[i];
                if (t == null || t.Key != "IfFact" || string.IsNullOrEmpty(t.Value)) continue;
                var parts = t.Value.Split(':');
                if (parts.Length != 3 || parts[1] != ">=") continue;
                if (!int.TryParse(parts[2], out int n) || n <= 1) continue;
                fact = parts[0]; target = n;
                return true;
            }
            return false;
        }
    }
}
