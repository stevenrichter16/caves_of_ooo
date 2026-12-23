Continue developing the Caves of Ooo Player Simulator on
feature/player-simulator.

I am authorizing you to investigate and resolve the Starter A
isolation failure, implement the necessary infrastructure
improvements, validate them thoroughly, and automatically begin
one NEW Phase 3 experiment once the acceptance criteria below
are satisfied.

You do not need to wait for another message from me between
these stages.

Read the latest remote commits and these documents first.

- Tools/PlayerSimulator/AGENTS.md
- Tools/PlayerSimulator/HANDOFF.md
- Tools/PlayerSimulator/Docs/Campaign-2-Stop.md
- Tools/PlayerSimulator/Docs/Campaign-2-Audit.md
- Tools/PlayerSimulator/Docs/Campaign-2-Starter-A.md
- Tools/PlayerSimulator/Docs/Campaign-2-Astra-Implementation-Prompt.md

This is new authorization for the work described below. Update
the current instructions and handoff accordingly while preserving
the historical closure of Starter A.

============================================================
STAGE 1 — INVESTIGATE THE ISOLATION FAILURE
============================================================

The current leading hypothesis is that macOS performs delayed
preference writes after a Unity process exits.

The two observed preference modification offsets were
approximately 3.534 and 1.326 seconds after process exit.

Treat this as a hypothesis requiring verification.

Investigate:

- Delayed macOS preference persistence.
- Unity PlayerPrefs and application shutdown behavior.
- Preference caching and asynchronous writes.
- Bundle identifier and preference domain uniqueness.
- Shared directories, files, aliases and unintended references.
- Save-copy isolation.
- Launcher shutdown and evidence-sealing order.
- Whether another simulator-owned process could modify a
  previous instance's preferences.
- Whether the observed differences represent meaningful
  preference changes or serialization differences.

Inspect campaign2/engine.py and the underlying launcher,
preference verification, registration and retirement logic.

Preserve all original Starter A evidence. Do not modify,
resume, repair, complete or reopen its closed grant.

Complete the planned read-only forensic examination of the
interrupted run where useful.

============================================================
STAGE 2 — REPRODUCE THE FAILURE WITHOUT ASTRA
============================================================

I explicitly authorize isolated diagnostic builds, launches,
scripted interactions, shutdowns and controlled reproduction
experiments necessary to resolve this issue.

These diagnostic experiments may run independently of the new
Phase 3 enrollment. They must use zero model requests.

Use fresh, disposable, simulator-owned identities, preference
domains, save directories and evidence roots.

Register a finite diagnostic test matrix before execution.
Allow up to 60 diagnostic launches and four hours of diagnostic
execution, separate from the subsequent Phase 3 experiment.

Where practical, compare:

1. A single instance launched and terminated with no subsequent
   instance starting.

2. Two isolated instances launched sequentially with minimal
   delay.

3. Two instances launched with progressively longer delays
   between shutdown and the next launch.

4. Repeated alternating launches and cold resumes.

5. The specific second-world witness arrangement that triggered
   the original failure.

Record preference existence, modification time, size, byte
digest, appropriate semantic comparisons, save-tree digests,
process termination and subsequent changes.

Sample frequently enough to characterize delayed writes.
Use monotonic timing for elapsed measurements.

Observe the preference domain after process exit even when no
other game instance has started.

Where safely available, identify the process responsible for
delayed writes. Do not require intrusive system changes or
elevated access.

Report whether the evidence supports delayed persistence,
genuine cross-instance interference, another cause or an
unresolved cause.

Do not deliberately mutate Starter A evidence to reproduce
the failure.

============================================================
STAGE 3 — IMPLEMENT A ROBUST FIX
============================================================

If evidence supports delayed preference persistence, implement
a bounded post-exit stabilization protocol.

The intended lifecycle is:

1. Verify that the owned game process has exited.
2. Confirm the expected save and preference domains.
3. Verify that all previously sealed sibling domains remain
   unchanged.
4. Observe the exiting instance's preference domain until it
   reaches a defensible stable state.
5. Independently validate the expected preference contents
   where possible.
6. Seal the final state and evidence.
7. Recheck all protected sibling domains.
8. Permit the next launch only after every required check passes.

Use the measured distribution of delayed writes to select the
settling policy.

As an initial conservative implementation, consider a minimum
post-exit observation period of 8–10 seconds, several seconds of
continuous stability following the last detected change and a
hard timeout of 30–60 seconds.

Adjust these values based on evidence. Include timing margin
and account for slower machines or disk activity.

A brief period of unchanged bytes immediately following exit
is insufficient because a delayed write may not have started.

The protocol must distinguish:

- An expected late write within the exiting application's own
  verified preference domain.
- A modification to another application's protected domain.
- A modification to an already sealed save or preference file.
- An unexpected save-tree change.
- An unstable or unaccounted-for write.

Only the first category may be accommodated, subject to
verification.

Never silently accept changed sibling bytes, ignore preference
files, refresh a failed comparison baseline, disable a safety
check or weaken save isolation.

Do not rely solely on a fixed sleep.

If the actual cause differs from the current hypothesis,
implement the appropriate root-cause correction instead.

============================================================
STAGE 4 — VALIDATE THE FIX
============================================================

Add automated regression tests covering at least:

- Immediate preference persistence.
- A delayed first preference write.
- Multiple delayed writes.
- Delay longer than the initial quiet period.
- Unstable writes continuing beyond the deadline.
- Atomic file replacement.
- Missing or malformed preferences.
- Changes to an already sealed sibling domain.
- Unexpected save-file modification.
- Foreign or shared bundle identity.
- Interrupted stabilization.
- Owner stop during stabilization.
- Insufficient storage.
- Interrupted evidence sealing.
- An attempted launch before stabilization completes.

Use synthetic fixtures for deliberate tampering and destructive
negative controls.

Repeat real, isolated, zero-inference macOS tests.

Require, at minimum:

- Ten consecutive successful alternating launch and shutdown
  cycles using the corrected implementation.
- Three successful reproductions of the previously failing
  witness arrangement under the corrected implementation.
- Successful cold resumes and save-integrity verification.
- Zero unexplained changes to sealed sibling domains.
- Successful detection of deliberate synthetic interference.
- Independent reconstruction of the resulting evidence.
- Passing historical regression tests and Campaign 2 tests.

Document what the tests establish and what remains uncertain.

If the original failure cannot be reproduced, you may proceed
only when the underlying isolation risk is demonstrably
contained, the corrected lifecycle passes the validation
matrix, and the remaining uncertainty is explicitly recorded.

If genuine cross-instance interference remains plausible and
uncontained, stop before starting the new live experiment.

============================================================
STAGE 5 — PRESERVE EVIDENCE AND MANAGE STORAGE
============================================================

Maintain all existing storage and ownership protections.

Never delete or modify:

- The original ten-hour playthrough evidence.
- Earlier campaign evidence.
- The closed Starter A evidence.
- The disputed fourth export and its associated artifacts.
- My personal game builds or saves.
- Another agent's files, builds, sessions or evidence.
- The saved simulator authentication registration.

The previous interrupted study retained approximately
7.96 GiB. Preserve this evidence unless I separately authorize
its retirement.

For newly created diagnostic and experiment artifacts:

- Maintain an explicit ownership manifest.
- Keep one active export and game process at a time.
- Remove verified disposable builds when no longer needed.
- Deduplicate identical evidence.
- Avoid unnecessary video exports.
- Preserve source receipts and replay requirements.
- Verify evidence before and after artifact retirement.
- Maintain at least 25 GiB free plus the existing 2 GiB
  shutdown reserve.
- Preserve the 40 GiB peak study limit.
- Target no more than 6 GiB retained for the new study.
- Account separately for historical retained evidence.
- Stop before compromising evidence integrity.

Include diagnostic storage in capacity forecasts.

============================================================
STAGE 6 — NEW PHASE 3 EXPERIMENT AUTHORIZATION
============================================================

Once the previous stages pass, I explicitly authorize one new
Campaign 2 Phase 3 experiment, designated Starter B.

Begin automatically without waiting for further approval.

Starter B is a new, independently registered study.

Create a new:

- Study ID.
- Owner grant.
- Attempt counter.
- Protected watermark.
- Evidence root.
- Assignment ledger.
- Stop controls.
- Registration and closure records.
- Simulator-owned application identities.

Preserve the previous study's immutable history and closure.
Its 498 unfilled requests remain unavailable.

Use the existing authorized simulator authentication
registration and reuse or renew my saved subscription session
automatically wherever possible.

Do not require another manual Connect operation when the
existing session is valid.

Do not access Codex credentials, change accounts, use an API
key, enable additional credits or change my spending settings.

Preserve the existing confirmed credit restrictions and weekly
application cap of 10% or less. If current controls cannot be
established, request only the specific missing confirmation.

Use the following configuration:

Model: gpt-6.3-astra
Reasoning effort: Low
Image detail: Original
Service tier: Default
Funding: Included ChatGPT subscription allowance
Additional credit spending: Zero
API spending: $0

Retain the successful A1 transport and existing Phase 3
experimental design.

I authorize a NEW maximum of 499 inference attempts.

Allocation:

- 1 synthetic compatibility pilot.
- 32 visual change and attention diagnostics.
- 30 native crop recognition diagnostics.
- 36 habitual input and timing diagnostics.
- 400 autonomous gameplay decisions.

The gameplay allocation consists of two matched worlds,
each with a full-frame player and a limited-attention player,
with up to 100 decisions per life.

Preserve the original counterbalanced order, eligibility
criteria, scoring and primary endpoints.

Keep the original game revision and experimental settings
unless a genuine compatibility issue prevents execution.

Do not introduce a reasoning-level comparison into this run.
I want a clean Phase 3 baseline first.

Preserve the existing limits:

- 12 hours from the first new live account preflight.
- 4,200 seconds per autonomous life.
- 1,500 seconds per build.
- 90 seconds per model operation.
- 2,500,000 known-token monitoring threshold.
- 20,000 tokens per-operation monitoring threshold.
- Zero automatic retries.
- Zero additional inference assignments.

All failures, interruptions, ambiguous requests and synthetic
pilot calls count toward the new 499-attempt ceiling.

Unused assignments never become a discretionary reserve.

Before enrollment:

- Complete the full synthetic rehearsal.
- Verify historical evidence and the closed Starter A incident
  through its appropriate interrupted-study reader.
- Verify the corrected isolation implementation.
- Commit and push the tested implementation.
- Verify the remote revision.
- Freeze the registered experiment.

Do not edit the enrolled implementation during collection.

Perform both saved-session preflights, the synthetic pilot,
the corrected isolation check and matched-world verification
before proceeding through the registered tasks.

============================================================
STAGE 7 — COMPLETE THE PHASE 3 INVESTIGATION
============================================================

Prioritize meaningful evidence about simulated human behavior.

Investigate:

- Whether important contextual actions are noticed.
- Whether ambient rain interferes with recognition.
- Whether players distinguish new cues from persistent cues.
- Whether crops and growth stages are distinguishable.
- Whether Focus and Examine resolve uncertainty.
- Whether habitual input creates unintended consequences.
- Whether changes in dialogue timing alter key meaning.
- Whether attention limitations change exploration and
  decision-making.
- Whether players recover from mistakes.
- Whether they overlook interesting opportunities.

Keep spontaneous play separate from guided tests and
diagnostic questions.

Do not coach the player toward desired outcomes.

Do not use hidden game state to improve player performance.

Do not manufacture discoveries, mistakes or personality
differences.

Treat inconclusive results and unexpected behavior as
legitimate findings.

Distinguish simulation limitations, model limitations,
interface problems, timing effects and intentional choices.

Complete the independent recount, visible-first review,
evidence verification and final report.

Identify specific Caves of Ooo design opportunities supported
by the evidence. Include alternative explanations and the
strongest counterexamples.

Do not modify production gameplay or UI.

============================================================
AUTONOMY AND COMPLETION
============================================================

I authorize you to implement, test, commit and push the
necessary simulator changes to feature/player-simulator.

This includes routine infrastructure corrections, test fixes,
isolated diagnostic launches, storage management and the new
Phase 3 experiment described above.

Resolve routine implementation problems independently before
enrollment.

If a new safety-critical failure occurs during the enrolled
study, preserve the evidence and close the study according
to its registered rules. Continue independent offline analysis
and implementation wherever possible.

Do not create another live grant, reset counters or work
around a safety stop without further authorization.

Keep all work under Tools/PlayerSimulator.

Update the handoff, phase ledger, architecture decisions,
README and audit documentation at meaningful checkpoints.

Do not merge into main.

Do not begin live Phase 4, live Phase 5, Campaign 3,
alternative model experiments or additional subscription
consumption beyond this authorization.

At completion, report:

1. The most likely cause of the original isolation failure.
2. The implemented correction and evidence supporting it.
3. Whether automatic subscription reconnection succeeded.
4. Whether isolation and matched-world verification passed.
5. Actual requests, token usage and subscription consumption
   where measurable.
6. Peak and retained disk usage.
7. Phase 3 behavioral findings and their limitations.
8. Specific game design recommendations.
9. Whether Phase 3 has met its acceptance criteria.
10. Your recommended next experiment.

Continue working autonomously until the authorized work is
complete or a genuine blocker prevents further progress.