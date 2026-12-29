
### B.5 — Adversarial sweep (19 September 2026)

**Status:** shipped. No production change. `BreadthAdversarialTests` ({{GREEN}} cases, `B5-adv`) was run first against the shipped B.1–B.4, and every case passed on that first run; full EditMode suite in the clone {{FULL}} (`B5-full`).

**Surfaces probed** (ADVERSARIAL_TESTING.md taxonomy), each with the hypothesis a buggy implementation would fail:

| Surface | Hypotheses | Result |
|---|---|---|
| Stacking / duplicate state (journal) | a regional act refused, retaken and closed lists once, under Completed only; Completed stays ordinal-sorted with regional titles mixed in; an untitled closed act falls back to its id instead of vanishing | pinned as correct |
| Self-referential gates (look) | a cell holding only the player is "nothing"; two player-tagged occupants are both left out; the player beside a creature names the creature alone | pinned as correct |
| Idempotence and scope (Morrowfast naming) | naming twice renames the same count; naming another zone, a null zone or a null definition touches nothing; Morrowfast's water keeps its own name | pinned as correct |
| Boundary values (after the ending) | Ending values −1, 5 and `int.MaxValue` open no After line and close the offers; an open Keep act can still be released after a different ending | pinned as correct |
| Boundary inputs and pacing (the *sari*) | extreme turns never throw and arrival still speaks; interleaved NPC turns, a null zone and an untagged actor do not spend the player's arrival; pacing across the circle's border honours the 200-tick arrival floor; an ending enacted mid-zone silences the next 20,000 turns; the world-map view is silent; a disabled `event` channel still writes the line | pinned as correct |

**Classification.** 0 confirmed bugs, {{GREEN}} pinned-as-correct invariants. Honesty bound: an adversarial sweep is bounded by the hypotheses it names; it does not prove the pass bug-free.

**Self-review (Methodology Template §5).**
{{REVIEW}}
- ⚪ Guard unchanged.

**Files.** NEW `BreadthAdversarialTests.cs`.
