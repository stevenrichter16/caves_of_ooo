using System.Collections.Generic;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// Pure-data snapshot consumed by the (forthcoming) QuestLogUI
    /// renderer. Mirrors HotbarSnapshot / SidebarSnapshot pattern —
    /// state-builder is testable in EditMode without Tilemap setup.
    ///
    /// Per Docs/QUEST-SYSTEM.md QS.6. v1 ships this builder + the
    /// 4 plan-specified state tests. The MonoBehaviour rendering
    /// layer that consumes this snapshot (with hotkey 'q' binding +
    /// centered tilemap popup) is a follow-on commit — same way
    /// HotbarStateBuilder existed before HotbarRenderer fully wired.
    /// </summary>
    public readonly struct QuestLogSnapshot
    {
        public readonly IReadOnlyList<QuestLogActiveEntry> Active;
        public readonly IReadOnlyList<string> Completed;
        public readonly int ActiveCount;
        public readonly int CompletedCount;
        /// <summary>Completed lessons appear in the journal but carry no obligation to a giver.</summary>
        public readonly int CompletedLessonCount;
        public readonly bool HasRegionalTravel;
        /// <summary>ES.2: acts ended by a spoken no, by title.</summary>
        public readonly IReadOnlyList<string> Refused;
        public readonly int RefusedCount;
        /// <summary>ES.2: the closure-ledger's counts (open includes acts dropped in silence).</summary>
        public readonly int ClosureClosed, ClosureRefused, ClosureOpen;
        /// <summary>ES.3: open acts not shown under ACTIVE (dropped, non-quest, or lost), each with where to end it.</summary>
        public readonly IReadOnlyList<string> Unspoken;
        public readonly int UnspokenCount, LostCount;

        public QuestLogSnapshot(
            IReadOnlyList<QuestLogActiveEntry> active,
            IReadOnlyList<string> completed)
            : this(active, completed, null, 0, 0, 0) { }

        public QuestLogSnapshot(
            IReadOnlyList<QuestLogActiveEntry> active,
            IReadOnlyList<string> completed,
            IReadOnlyList<string> refused, int closureClosed, int closureRefused, int closureOpen)
            : this(active, completed, refused, closureClosed, closureRefused, closureOpen, null, 0) { }

        public QuestLogSnapshot(
            IReadOnlyList<QuestLogActiveEntry> active,
            IReadOnlyList<string> completed,
            IReadOnlyList<string> refused, int closureClosed, int closureRefused, int closureOpen,
            IReadOnlyList<string> unspoken, int lostCount, int completedLessonCount = 0, bool hasRegionalTravel = false)
        {
            Unspoken = unspoken ?? System.Array.Empty<string>(); UnspokenCount = Unspoken.Count; LostCount = lostCount;
            Active = active ?? System.Array.Empty<QuestLogActiveEntry>();
            Completed = completed ?? System.Array.Empty<string>();
            Refused = refused ?? System.Array.Empty<string>();
            ActiveCount = Active.Count;
            CompletedCount = Completed.Count;
            CompletedLessonCount = completedLessonCount;
            HasRegionalTravel = hasRegionalTravel;
            RefusedCount = Refused.Count;
            ClosureClosed = closureClosed; ClosureRefused = closureRefused; ClosureOpen = closureOpen;
        }
    }

    /// <summary>Status of one objective row in the quest log, mirroring
    /// Qud's per-stage status decoration (XRL.UI.QuestLog).</summary>
    public enum QuestLogStageStatus
    {
        /// <summary>An earlier stage the player has already passed.</summary>
        Done,
        /// <summary>The player's current stage.</summary>
        Current,
        /// <summary>A later stage not yet reached.</summary>
        Pending,
    }

    /// <summary>One objective/stage row within an active quest, with its
    /// completion status. The renderer decorates by <see cref="Status"/>
    /// (✓ Done / ► Current / · Pending). Forward-compatible with the
    /// flat-step model (Q3): there, rows are just Done/Pending.</summary>
    public readonly struct QuestLogStageRow
    {
        public readonly string StageId;
        public readonly QuestLogStageStatus Status;
        public readonly string Label;

        public QuestLogStageRow(string stageId, QuestLogStageStatus status, string label = null)
        {
            StageId = stageId ?? string.Empty;
            Label = label ?? StageId;
            Status = status;
        }
    }

    /// <summary>Q3.4 — one objective within an active quest's CURRENT stage,
    /// with its done state. Objectives are stage-scoped, so the snapshot
    /// only carries the current stage's. <see cref="Done"/> drives the
    /// renderer's marker (done vs pending); <see cref="Optional"/> tags a
    /// non-gating objective. Hidden-and-unfinished objectives are filtered
    /// out by the builder (revealed only once finished).</summary>
    public readonly struct QuestLogObjectiveRow
    {
        public readonly string ObjectiveId;
        public readonly string Text;
        public readonly bool Done;
        public readonly bool Optional;
        /// <summary>True for a counter/collect objective (gates on
        /// <c>IfFact:&lt;fact&gt;:&gt;=:N</c> with N &gt; 1). Drives the
        /// renderer's live "(Current/Target)" suffix. False for single-target
        /// (threshold 1) and non-IfFact objectives — they stay clean.</summary>
        public readonly bool HasProgress;
        /// <summary>Live fact value, clamped to [0, <see cref="Target"/>] for
        /// display. Only meaningful when <see cref="HasProgress"/>.</summary>
        public readonly int Current;
        /// <summary>The counter threshold from the objective's IfFact trigger.
        /// Only meaningful when <see cref="HasProgress"/>.</summary>
        public readonly int Target;

        public QuestLogObjectiveRow(string objectiveId, string text, bool done, bool optional,
            bool hasProgress = false, int current = 0, int target = 0)
        {
            ObjectiveId = objectiveId ?? string.Empty;
            Text = text ?? string.Empty;
            Done = done;
            Optional = optional;
            HasProgress = hasProgress;
            Current = current;
            Target = target;
        }
    }

    /// <summary>
    /// One row in the Active section of the quest log: the quest's
    /// ID, the current stage's ID (if resolvable from the registry),
    /// the current stage's index (always valid even if registry has
    /// no name), the turn the player entered the current stage, and
    /// the full ordered list of stage rows with per-row status (so the
    /// renderer can show the whole objective list, Qud-style, not just
    /// the current step).
    /// </summary>
    public readonly struct QuestLogActiveEntry
    {
        public readonly string QuestId;
        public readonly string CurrentStageId;   // may be empty if registry has no name
        public readonly string DisplayTitle;
        public readonly string PaymentOnReturn;
        public readonly bool ChooseOneApproach;
        public readonly bool WaitingToReport;
        public readonly int CurrentStageIndex;
        public readonly int EnteredStageAtTurn;
        /// <summary>Ordered stage rows with status. Empty when the quest
        /// blueprint isn't resolvable from the registry (defensive).</summary>
        public readonly IReadOnlyList<QuestLogStageRow> Stages;
        /// <summary>Q3.4 — the CURRENT stage's objectives (done/pending),
        /// for the renderer to show as sub-rows under the current stage.
        /// Empty when the current stage has no objectives (legacy linear
        /// stage) or Hidden-unfinished ones were filtered out.</summary>
        public readonly IReadOnlyList<QuestLogObjectiveRow> CurrentObjectives;

        public QuestLogActiveEntry(
            string questId,
            string currentStageId,
            int currentStageIndex,
            int enteredStageAtTurn,
            IReadOnlyList<QuestLogStageRow> stages = null,
            IReadOnlyList<QuestLogObjectiveRow> currentObjectives = null,
            string paymentOnReturn = "",
            bool chooseOneApproach = false,
            string displayTitle = null,
            bool waitingToReport = false)
        {
            QuestId = questId ?? string.Empty;
            CurrentStageId = currentStageId ?? string.Empty;
            DisplayTitle = displayTitle;
            PaymentOnReturn = paymentOnReturn ?? "";
            ChooseOneApproach = chooseOneApproach;
            WaitingToReport = waitingToReport;
            CurrentStageIndex = currentStageIndex;
            EnteredStageAtTurn = enteredStageAtTurn;
            Stages = stages ?? System.Array.Empty<QuestLogStageRow>();
            CurrentObjectives = currentObjectives ?? System.Array.Empty<QuestLogObjectiveRow>();
        }
    }
}
