# Campaign 2 · Phase 3.5 · Checkpointing and efficient recovery

**Wait for Steven’s explicit start message after Phase 3.** Publishing this file does not start work. Leave any active collection, pinned revision and review alone. Begin only when the Phase 3 handoff records closure and results, including any gaps Steven has accepted for closure. A service failure or idle process alone does not close Phase 3.

This prompt replaces the earlier six-stage proposal. Deliver a small offline improvement for future studies. Stop before Phase 4.

## Time and scope

**Aim for 30–60 minutes total, with a hard stop at 60 minutes.** Count from starting the assignment, including inspection, implementation, checks and reporting. Finish early when the checks pass. At minute 45, stop implementation and reserve the remaining time for verification and handoff. If work will exceed the limit, leave the unproven path disabled and report the gap. No automatic extensions, second pass or background jobs.

- Work only under `Tools/PlayerSimulator` on `feature/player-simulator`. Fetch the branch, read the current `AGENTS.md`, `HANDOFF.md` and Phase 3 closeout, and preserve unrelated work. Keep frozen studies and their source fingerprints reproducible.
- **Zero Unity exports or launches, real model calls, sign-ins, account changes or credit use.** Use the offline test environment, synthetic receipts, a fake provider and a fake clock. Git access is allowed.
- Preserve all grants, private records, saves, preferences, ten-hour evidence and other sessions. Never reopen an old study. Keep private artifacts out of Git. Leave the production game untouched.

## 1 · Reuse the existing recovery behavior

Start with `finish_b/play.py`, `finish_b/registration.py` and `tests/test_finish_b.py` or their current equivalents. Use the existing tests as evidence. Avoid rewriting a working handler. Keep enrollment separate from resuming an open study.

For a **future study whose protocol permits it**, an isolated, definitive HTTP 503 with code `subscription_sharing_user_unavailable`, no action and no usage record can follow the existing bounded recovery rule. Keep the healthy Unity process open. Preserve the spent attempt and unknown usage. Verify the required delay, same-account access, stop signal, limits and fresh no-key observation where applicable. Only the next eligible position may proceed. Never resend the failed request or act on a stale answer.

A second consecutive rejection, uncertain delivery, failed access check, mismatched records, expired permission or user stop blocks further dispatch. Preserve the existing stricter rules. Simulate these conditions offline. This assignment grants no live recovery authority.

## 2 · Record the last safe point

Use the existing journal to produce a small offline recovery summary at the last confirmed action. Derive it from records already written when possible. Add only missing fields needed to reconstruct the simulator’s state.

- Identify the study, life, comparison arm, pinned revision, confirmed decision and last settled input. Reference any existing verified compatible game checkpoint and list the confirmed inputs since it, including pauses.
- Preserve the last eight genuine inputs, the original presented views, attention state and any existing per-life memory or update references. Use immutable references instead of copying images. Keep hidden world information out of the player’s context.
- Report the next eligible position or the reason none exists. Read spending, pending attempts, stop state and deadlines from current authoritative records. Loading an older checkpoint must never refund a request or duplicate an action or memory update.

If the game has exited, report the available checkpoint and expected replay length. If the checkpoint is missing or state is ambiguous, mark automatic restoration unavailable. **Do not build a new save system or launch Unity to prove cold recovery.** An offline summary cannot certify a live restart.

## 3 · Choose the appropriate verification level

Add a small tested decision function to an existing offline path. Return the level, reason, required checks and any blocker. Keep permission to proceed separate from the level. A failed safety check always blocks live use.

| Level | Trigger | Required work |
|---|---|---|
| **Quick recovery** · target 1–3 minutes | Supported interruption with unchanged approved code, configuration and valid evidence | Check ownership, isolation, account binding, stop, time, storage, spend, pending input and recent journal continuity. Reuse valid release evidence. |
| **Standard validation** · target 5–10 minutes | Routine simulator changes | Run the affected tests and one short offline recovery example. Check the changed boundary. |
| **Comprehensive validation** · as needed | New campaign or material changes to saves, isolation, authorization, accounting or live delivery | Require relevant full validation before that capability goes live. Record the trigger and leave it disabled if outside this assignment. |

Use the highest applicable level. Missing proof cannot qualify for Quick. Never weaken an existing release requirement. Treat this offline-only change as Standard if it leaves safety-critical behavior untouched. Test Comprehensive selection with a synthetic change. Avoid building a new cache, command suite or automatic test scheduler.

## 4 · Verify once and hand off

Run the existing focused tests from `Tools/PlayerSimulator` and tests for the small addition. Start with this command if still applicable.

```bash
python3 -B -m unittest discover -s tests -p test_finish_b.py
```

Credit existing coverage. Add a fixture only for a missing check.

1. One permitted rejection followed by success spends two positions and delivers one action. Consecutive failures or an ambiguous key block further dispatch.
2. Reconstruct a small synthetic life twice. Require identical public context, attention and memory with no duplicate effects. A checkpoint at decision 60 with 69 confirmed decisions leaves nine decisions to replay. A later failed request stays spent. Missing evidence blocks automatic recovery.
3. Show the level and reason for an unchanged outage, a routine edit and a changed save format. Verify that Quick does not invoke a full rehearsal, historical audit, build or sign-in.

Measure elapsed time once. Follow applicable repository checks for publishing within the same time budget. If required checks cannot finish, record what remains unverified and leave unverified changes unpublished. Do not restart the old 328-assignment rehearsal or repeat unrelated audits.

Commit and push verified changes only to `feature/player-simulator`. Verify the remote commit. Keep the required project records concise. Report elapsed time, tests and results, what can safely resume, what remains disabled, and any genuine blocker for Phase 4. Distinguish offline evidence from live proof.

**Defer** periodic in-game snapshots, native cold-restart comparisons, exhaustive crash testing and performance benchmarking until extended autonomous runs warrant them. Require appropriate proof before enabling those features. Their absence alone does not block Phase 4’s offline belief and learning work. Existing Phase 3 evidence requirements and separate live authorization still apply.

**Stop for Steven’s review. Do not begin Phase 4.**
