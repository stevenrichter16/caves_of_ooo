# Campaign 2 · Phase 3.5 · Checkpointing, efficient recovery and gameplay reporting

**Wait for Steven’s explicit start message after Phase 3.** Publishing this file does not start work. Leave any active collection, pinned revision and review alone. Begin only when the Phase 3 handoff records closure and results, including any gaps Steven has accepted for closure. A service failure or idle process alone does not close Phase 3.

The priority is to simulate human-like behavior and discover what players notice, misunderstand, learn and enjoy. Improve infrastructure when it addresses a demonstrated limitation, protects a valid comparison or materially reduces future testing time. Before adding a check, state briefly what could fail, how likely and consequential it is, what existing evidence covers and what decision the check would change. Skip redundant checks. No separate risk report is required.

## Time and scope

**Aim for 30–60 minutes total, with a hard stop at 60 minutes.** Count from starting the assignment, including inspection, implementation, checks and reporting. Finish early when the checks pass. At minute 45, stop implementation and reserve the remaining time for verification and handoff. If work will exceed the limit, leave the unproven path disabled and report the gap. No automatic extensions, second pass or background jobs.

- Work only under `Tools/PlayerSimulator` on `feature/player-simulator`. Fetch the branch, read the current `AGENTS.md`, `HANDOFF.md` and Phase 3 closeout, and preserve unrelated work. Keep frozen studies and their source fingerprints reproducible.
- **Zero Unity exports or launches, real model calls, sign-ins, account changes or credit use.** Use the offline test environment, synthetic receipts, a fake provider and a fake clock. Git access is allowed.
- Preserve all grants, private records, saves, preferences, ten-hour evidence and other sessions. Never reopen an old study. Keep private artifacts out of Git. Leave the production game untouched.

## Select the testing mode before choosing checks

For future studies, record the mode of each experiment or life before collecting results. A study can contain both modes. A player making its own decisions can still be part of a controlled comparison.

| Mode | Purpose | Evidence required |
|---|---|---|
| **Controlled experiment** | Isolate a specific effect, such as full versus limited attention | Define matching conditions in advance. Synchronize relevant randomness when the comparison requires it. Require exact pixels only where the question or protocol depends on them. Flag a broken match and exclude affected comparisons. |
| **Autonomous playtesting** | Discover behavior in an open-ended life | Preserve natural randomness. Expect paths to diverge. Verify the intended player view, input delivery and consequences. Pixel equality across lives is unnecessary. Never present a different state as a faithful continuation. |

Never change modes after seeing results to rescue a failed comparison. Preserve existing study rules. Track combat RNG alignment as a follow-up before a comparison that relies on matched damage. Do not change game RNG in Phase 3.5.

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

### Contain failures

- **Local evidence problem.** Preserve the record and identify which conclusions or actions depend on it. For example, if a barrel survives on replay after originally breaking, stop that continuation and withhold its dependent requests. Preserve the original observations. A cosmetic difference matters only where it breaks a required match or changes what the player could perceive or do.
- **Independent work.** Continue only separately eligible, already authorized work in the planned order when the protocol permits. A fresh life requires its own authorized allocation. Never recycle skipped requests, replace an unfavorable outcome or rerun an experiment simply because it found no effect.
- **Shared or uncertain safety problem.** Halt all affected dispatch on a stop signal, authorization failure, uncertain delivery, compromised isolation or conflicting spending or evidence records. If scope is unclear, stop all dispatch. A narrower experimental exclusion can never override these stops.

## 3 · Choose the appropriate verification level

Wire one small tested decision function into the existing offline campaign planning and recovery workflow. Use the declared mode and actual change to return the level, reason, required checks, affected work and any blocker. Unknown mode or scope requires clarification before dispatch. Keep permission to proceed separate from the level. A failed safety check always blocks live use.

| Level | Trigger | Required work |
|---|---|---|
| **Quick recovery** · target 1–3 minutes | Supported interruption with unchanged approved code, configuration and valid evidence | Check ownership, isolation, account binding, stop, time, storage, spend, pending input and recent journal continuity. Reuse valid release evidence. |
| **Standard validation** · target 5–10 minutes | Routine simulator changes | Run the affected tests and one short offline recovery example. Check the changed boundary. |
| **Comprehensive validation** · as needed | New campaign or material changes to saves, isolation, authorization, accounting or live delivery | Require relevant full validation before that capability goes live. Record the trigger and leave it disabled if outside this assignment. |

Use the highest applicable level. Missing proof cannot qualify for Quick. Never weaken an existing release requirement. Treat this offline-only change as Standard if it leaves safety-critical behavior untouched. Test Comprehensive selection with a synthetic change. Avoid building a new cache, command suite or automatic test scheduler.

**Carry this policy forward.** A new phase within the same campaign alone never triggers Comprehensive. Reuse valid evidence for unchanged components and identify any changed dependency that requires rechecking. Add a short instruction to the simulator README and handoff for future agents to use the same decision function before a study or recovery and record its result in the existing plan. Document one tested invocation. Leave frozen runners and live dispatch unchanged.

## 4 · Give Steven two reporting tracks

For future studies, register both tracks before play. Reuse existing recording readers and the current agent for writing. In Phase 3.5, implement only a small offline way to select the permitted evidence for one completed life, a short narrative template and a handoff instruction for future runs. Keep the existing formal review pipeline. No new service, model call, second playthrough or full transcript is needed. Do not reopen or change Phase 3.

### Track A · Preliminary gameplay narrative

As soon as one life closes and its recording is stable, make its player-visible sequence available read-only. Give Steven a short update in the current conversation at the first opportunity without delaying other sessions. Do not wait for the other player, unrelated crop grading or the full study to finish. If a protocol requires an embargo, report the specific restriction and release point. Never bypass a seal.

- Use a neutral session alias, decision numbers, the exact views shown to that player and confirmed inputs or pauses. Exclude condition labels, hidden state, unrestricted images behind a limited view, private timing or damage records, answer keys and revealing filenames. Do not infer what the player noticed merely from what appeared onscreen.
- Label the update **Preliminary · player-visible evidence only**. In about 100–200 words, tell the story through a few decision ranges. Include the opening choice, an obstacle or recovery, a discovery or detour, and the ending where supported. Flag incomplete sessions and gaps. Separate observations from plausible explanations and give a concrete design question when warranted. Avoid claims about intent, enjoyment or causal effects.
- Keep the original update for later comparison. Never feed it into a player’s memory, the remaining runs, test selection or formal scoring. Keep it out of the blind reviewer’s context until their observations are sealed. If the same agent must perform both readings, use a separate clean review context or pre-register and seal the player-visible notes for that life before summarizing them. Disclose any prior exposure. Never claim an independent review by the same observer.

### Track B · Formal experimental analysis

After collection closes, complete the registered review in order. Seal the required visible observations and shuffled answer grading before revealing conditions or joining private measurements. Use the original records for scoring. Then compare the verified findings with Track A. Mark important impressions **confirmed**, **revised** or **unresolved**, with decision references. Preserve the original narrative alongside corrections. Report exclusions, alternative explanations and whether the evidence supports a causal comparison.

For example, a preliminary World 2 note could say “At 76–82 the player alternated directions against vines without getting through.” The later records showed damage to two distinct tiles. That explains the changing health values while leaving the player’s purpose uncertain. A separate design question is whether the cooking goal stays visible when the inventory opens. Keep these examples out of player inputs and blind review materials.

## 5 · Verify once and hand off

Run the existing focused tests from `Tools/PlayerSimulator` and tests for the small addition. Start with this command if still applicable.

```bash
python3 -B -m unittest discover -s tests -p test_finish_b.py
```

Credit existing coverage. Add a fixture only for a missing check.

1. One permitted rejection followed by success spends two positions and delivers one action. Consecutive failures or an ambiguous key block further dispatch.
2. Reconstruct a small synthetic life twice. Require identical public context, attention and memory with no duplicate effects. A checkpoint at decision 60 with 69 confirmed decisions leaves nine decisions to replay. A later failed request stays spent. Missing evidence blocks automatic recovery.
3. Show the level and reason for an unchanged outage, a routine edit and a changed save format. Verify that Quick does not invoke a full rehearsal, historical audit, build or sign-in.
4. Use one small table-driven fixture to show that a failed barrel replay blocks its dependent continuation, an independent authorized life stays eligible, a shared spending conflict blocks both, and a phase change alone does not escalate validation. Include a cosmetic mismatch in both modes with exact matching required only for the controlled case.
5. Use a tiny synthetic recording with one completed life, a second still open and unrelated answers ungraded. Show that only the completed life can produce Track A. Change a hidden damage value and condition label without changing the presented views or inputs. The preliminary evidence must stay identical. Keep Track B locked until its review requirements pass, then demonstrate one correction without overwriting the early account.

Measure elapsed time once. Follow applicable repository checks for publishing within the same time budget. If required checks cannot finish, record what remains unverified and leave unverified changes unpublished. Do not restart the old 328-assignment rehearsal or repeat unrelated audits.

Commit and push verified changes only to `feature/player-simulator`. Verify the remote commit. In the README and handoff, include the tested one-life reporting invocation, who provides each update and when. Show one short synthetic example of each track. Keep the required project records concise. Report elapsed time, tests and results, what can safely resume, what remains disabled, and any genuine blocker for Phase 4. Distinguish offline evidence from live proof.

**Defer** periodic in-game snapshots, native cold-restart comparisons, exhaustive crash testing and performance benchmarking until extended autonomous runs warrant them. Require appropriate proof before enabling those features. Their absence alone does not block Phase 4’s offline belief and learning work. Existing Phase 3 evidence requirements and separate live authorization still apply.

**Stop for Steven’s review. Do not begin Phase 4.**
