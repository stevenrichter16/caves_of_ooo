# Campaign 1.5 — Can the player tell when its actions work?

**Caves of Ooo · Implementation guide for the simulator development agent · December 22, 2026**

The first campaign established that an AI player can operate the game. Before we give that player attention limits, beliefs and a personality, find out whether it can tell when something changed, reconsider an ineffective action and pursue an interest through several decisions.

A successful investigation can end with a negative result. If the player cannot recover reliably, show where the failure starts and what would distinguish the remaining explanations. Preserve the original baseline throughout.

## Paste this into the simulator development chat

```text
/goal Carry out Campaign 1.5 using the attached guide. Work in the dedicated Caves of Ooo simulator worktree. Read the whole guide, the project instructions, the Campaign 1 handoff and the original simulator brief. Confirm the current revision. Reproduce the review findings before implementing fixes. Complete A through G in dependency order, keeping a resumable ledger with exact evidence, tests and costs. Work through independent offline tasks when a live dependency is missing. Keep the original campaigns, saves, games and agents untouched. Keep inference local and within existing limits. Never give this guide to a simulated player. Stop after the independent review package and an explicit recommendation. Do not start Campaign 2.
```

This is an interlude between Campaign 1 and Campaign 2. Read the [pilot budget](#g1-bound-the-work) before planning any model calls. Keep the original four campaigns and Phases 0–10 intact. If the guide arrives as an attachment, use it directly. Its intended project location is `Tools/PlayerSimulator/Docs/Campaign-1.5-Player-Simulator-Implementation-Guide.md`. Do not overwrite a different revision.

| Stage | Question | Deliverable |
|---|---|---|
| [A](#a--preserve-and-audit-the-baseline) | Can a reviewer reconstruct the original claims? | Pinned evidence inventory and review status |
| [B](#b--make-replay-portable) | Can two computers verify the same recording? | Portable replay with integrity tests |
| [C](#c--distinguish-input-delivery-from-a-settled-result) | Was the game ready for another decision? | Explicit timing and timeout evidence |
| [D](#d--separate-the-experimental-settings) | Can we change just one thing? | Versioned settings, paired assignments and cost forecast |
| [E](#e--investigate-repetition) | What makes the model repeat an action? | Matched tests of input history, rain, timing and model choice |
| [F](#f--test-seven-player-capabilities) | Can the player adapt in Caves of Ooo? | Seven-case evaluation and fresh autonomous play |
| [G](#g--decide-whether-to-advance) | What can we trust going into Campaign 2? | Independent review package and decision |

## Three questions to answer first

1. **Does the player recognize a change of controls?** Use the original timber sequence to locate the first decision where the model no longer has the hinted bearing in either image. Compare it with the earlier direction prompt the player answered.
2. **Was the information still usable?** Separate opening the journal from navigating an already open journal. The short banner may have expired by the first event. The open journal has its own footer.
3. **Can the evaluator distinguish an attempt from its effect?** Use the guided well sequence. A physical key press, a changed menu, a preview and a completed transfer are four distinct observations.

Preserve normal gameplay. The first intervention is to measure these distinctions. Keep gameplay changes in a separate design review.

## What prompted this campaign

The [recording agent’s handoff](https://github.com/stevenrichter16/caves_of_ooo/blob/44f97b15edd2287aec20126d7d107c7b82961da0/Tools/PlayerSimulator/HANDOFF.md) reports six engineering gates passed, 77 passing tests on the Mac, 240 autonomous decisions and 73 guided inputs. Its 313 matched before-and-after records establish coverage of recorded actions. Count the three autonomous lives separately from the operator-guided well study.

| Recorded case | What the builder reported | Question still open |
|---|---|---|
| Neutral opening | After the timber hint `C, B`, the player chose `C` 42 times in steps 38–80, with one pause. Rain moved. The input mode still awaited direction at tick 300. | Did it read the new prompt, copy recent keys, or mistake background changes for feedback? |
| Livelihood opening | The empty journal opened and closed three times. Tab in the world opened Pause. There were 60 F5 inputs at the same game tick. | Did a hint expire, did the player misread the active menu, or did a key become self-reinforcing? |
| Separate message-order experiment | The player chose Down Arrow 76 consecutive times, moving on every step and crossing three zone boundaries. | Was it pursuing anything? Movement is verified. A destination remains unknown. The world differed from both earlier runs. |
| Guided well study | After the villager moved, trying Chat and confirming preserved four water measures. Deliberate pouring reduced the flask to three and raised water on the target from zero to one. | Would an uncoached player notice the change? The operator had declared both intentions. |

All three model runs ended at 80 decisions. Median response times were 18.13, 10.34 and 17.59 seconds respectively. The introductory Learn cue has a ten-second window. An unchanged decision on an old screenshot can look like a failure to read the game. Record what was still on screen when the input arrived.

The independent Linux review used Python 3.12 and the pinned Pillow 12.1.1. **65 of 77 tests passed on the unmodified implementation.** A diagnostic process that accounted for different PNG compression reproduced 77 passes and all eight offline checks. This isolates a defect. It does not constitute a committed fix. The reviewer also reproduced acceptance of a pending synthetic receipt and confirmed that profile selection currently determines resolution. The private live recordings still require local review.

## Operating rules for all stages

- Work in the simulator worktree on `feature/player-simulator` or its dedicated continuation. Keep changes under `Tools/PlayerSimulator/`. Keep the shipping game, shared play harness and other checkouts unchanged. Never reset unrelated changes, merge into `main`, force-push, schedule work or publish evidence.
- **Preserve the ten-hour run in full.** Leave `~/coo-verification/first-ten-hours/`, all associated builds, saves, screenshots, recordings and logs wherever located untouched. Use the committed documentation for historical context. No cleanup, relocation, compaction or disk reclamation.
- Treat the entire existing Campaign 1 archive under `~/coo-verification/player-simulator-v1/` as immutable, including `functional-v1`, its `engineering` sibling, `iso-*`, snapshots, manifests and seven retained builds. The handoff estimates about 22 GiB including builds. Write new work only to fresh owned locations. Never append to `functional-v1`. Preserve any active ownership records and respect the common exclusive lock.
- Use an isolated, muted, background-only Unity standalone with its own identifier, product, preferences, save root, command directory, logs and launch token. Never attach to the open Editor, another agent’s instance or Steven’s game. No global input, activation, system audio changes or personal saves. Do not delete evidence if space is short.
- Start with offline tests. A new live build or changed launch path requires the matching scripted isolation proof before model play. Check locks, identities, background operation and save separation on every launch. Stop live activity on a privacy, ownership, isolation or delivery failure. Retain ambiguous attempts. Never resend a possibly consumed input.
- Default to the approved local backend and a zero-dollar provider budget. No private frames to a cloud service, new paid calls, shared-server changes or unapproved model downloads. Record a missing comparison as blocked and finish the rest.
- The simulated player receives only permitted game pixels, its own permitted history, the neutral control contract and the assigned broad interest. Never send this document, filenames, timing diagnostics, hidden state, test names, scoring keys, correct answers, source, investigator data or probe answers. Keep provider calls stateless. A player may pause, abandon an idea, change plans or quit.
- Seal the observer’s reading of the images and keys before opening the investigator’s measurements. Separate operator declarations, disposable probes and autonomous choices. Never ask for private reasoning. Current human validity remains **untested**.
- After each stage, record `passed`, `partial`, `blocked` or `failed` with revision, command, counts, evidence type, first unresolved issue and next safe command. Commit tested increments locally. Preserve original records when correcting an interpretation. Retry technical failures only under a linked assignment and keep the original in the denominator.

## A — Preserve and audit the baseline

**Goal.** Establish a baseline that survives subsequent changes to the driver, image processing and scoring.

### A1. Confirm what is running

Read `AGENTS.md`, `README.md`, `HANDOFF.md`, `Docs/Phase-Ledger.md`, `Docs/Architecture-Decisions.md`, `Docs/Findings.md` and the [full implementation brief](https://github.com/stevenrichter16/caves_of_ooo/blob/44f97b15edd2287aec20126d7d107c7b82961da0/Tools/PlayerSimulator/Docs/Caves-of-Ooo-Player-Simulator-Agent-Prompt.md). Paths below are relative to `Tools/PlayerSimulator/` unless stated otherwise.

| Reference | Pinned revision |
|---|---|
| Game source | `e7eeaf9f8b47b130c1f19697be3c66efb5d3509d` |
| Campaign 1 code | `1dfc9d3363acf1f0e7e4065339640d768504f165` |
| Reviewed handoff | `44f97b15edd2287aec20126d7d107c7b82961da0` |

Record the current branch, commit, worktree status and differences since the handoff. A newer head may already contain fixes. Verify them before duplicating work. If the handoff is missing, read it from the pinned Git object. Do not switch another checkout. Run historical audits using the matching code in a clean, separate snapshot with its sibling `Tools/PlayHarness/nohid.c` available.

### A2. Reproduce the offline checks

Use Python 3.12 in an isolated environment with `requirements.txt` installed. Record OS, architecture, Python, Pillow, linked compression library and wheel identity where available. Once installed, run offline with inference and network unavailable. Retain each exit code even when an earlier command fails.

```bash
python3 -m unittest discover -s tests -v
python3 -m player_sim doctor --config configs/local.json
python3 -m player_sim fixtures verify --suite caves
python3 -m player_sim run --scenario opening --profile curious --mode silent --max-decisions 80 --dry-run
python3 -m player_sim replay --run r07 --offline
python3 -m player_sim probe --run r07 --before-step 31 --offline
python3 -m player_sim compare --plan plans/tally.json --dry-run
python3 -m player_sim report --campaign fixture-demo --offline
python3 -m player_sim validate --plan plans/heldout.json --fixtures-only
```

The compare and validate commands check plan configuration only. A saved response replay consumes zero inference calls. A new choice on an archived frame is fresh inference and requires its own record and budget.

### A3. Verify the Mac archive read-only

On the recording Mac, run these commands with the original environment before changing launch files. If the archive is unavailable, leave live verification open and proceed with independent offline work.

```bash
python3 -m player_sim audit-isolation --campaign functional-v1 --offline
python3 -m player_sim audit-builds --campaign functional-v1 --offline
python3 -m player_sim report --campaign functional-v1 --offline --check
python3 -m player_sim replay --run life-0233ea713f1d46599cea77680fe8c794 --offline --before-step 4
```

Use `--check` on the campaign report. Omitting it can rewrite derived evidence. Do not reseal observations, regenerate HTML, relaunch historical builds or rebuild recordings. Compare the archived bytes and file inventory before and after review. No writes to the archive are allowed. Run these historical checks from the original code revision if a later driver change invalidates the launcher fingerprint. Never weaken live approval to make a historical audit pass.

| Private evidence | Trace to inspect |
|---|---|
| `iso-1d157bb156c547ceac3c2b2b037f4e38` | Five launches in A/B/A/B/A order. Check 25 batches, two independent save domains, three cold resumes and recorded sibling digests. A later audit cannot repeat the live sibling check. |
| `life-0233ea713f1d46599cea77680fe8c794` | Steps 1–5 for aiming, direction and subsequent movement. Steps 37–39 and 55–80 for the timber loop. |
| `life-4759a47900af45e389ec1b256cc43ff8` | Steps 1–8 for journal and Pause. Compare 16, 55 and 80 for F5. Check capture age. A key event alone cannot prove a completed disk write. |
| `life-bdae1251a08f463abea769306a676321` | Steps 5–80. Verify position changes and zone crossings at 16, 41 and 66. |
| `guided-97538dc561df476294a19e3aa2ec6065` | Steps 60–73. Check occupancy, the two pre-action declarations, unchanged amounts during preview and the final matched debit and credit. |

Inspect existing `visible.html` first, then reviewed records. Confirm the failed Metal startup and separate synthetic preflight remain outside gameplay counts. Check the 242 reservations against 240 model decisions plus those two attempts. Preserve the guided path’s zero model calls.

**Exit A.** Produce the pinned inventory, specific reproduction outcomes and a list of claims a remote reviewer can and cannot verify. Historical failure to reproduce is a finding to retain. A confirmed safety or privacy failure blocks live work until corrected.


## B — Make replay portable

**Priority 1.** A correct recording should survive a change of operating system. A corrupted recording must still fail verification.

### B1. Reproduce the mismatch

Start in `player_sim/controls.py` at `normalize`, `player_sim/replay.py` at `image` and `batches`, and `player_sim/isolation_review.py` at `review`. Check every other place that derives a view from a raw frame. The review saw `image mismatch 1` on the original `r07` fixture. The first 320×180 RGB view occupied 5,158 archived bytes and 5,813 locally re-encoded bytes. Only the compressed image data differed. Those lengths are diagnostic examples.

### B2. Verify three separate properties

1. **Original bytes.** Hash the stored raw PNG and the exact stored player-view PNG independently. Match their recorded digests and their associations with the launch and batch. Rebuild model request and wire hashes using the exact saved view bytes. Reject a replaced file even if replacement pixels match.
2. **Image transformation.** Implement one shared, versioned verifier. Apply the recorded conversion from the raw image to canonical pixels. Independently decode the archived view. Validate PNG type, dimensions, single frame, RGB mode for the delivered view, expected channel order, size limits and absence of unapproved metadata. Compare dimensions and exact row-major RGB bytes, or a digest of an unambiguous versioned representation. Allow no perceptual tolerance.
3. **Interpretation.** Compare generated fixture outcomes, actions, time ordering, amounts, seal and per-record links. Generated images may have different file hashes on another system. Verify their own original bytes and pixel equivalence to the reference before comparing semantic fields. Preserve the original `r07` fixture and its manifest unchanged.

Keep `replay.branch` and historical provider payloads reproducible. Preserve existing raw and view references in reports. Never regenerate an old PNG to make its local checksum match. Record the first mismatched run, step and invariant without exposing private frame paths to a model.

### B3. Add regression tests

| Injected case | Required result |
|---|---|
| Same pixels, different valid encoders or compression levels, each file correctly registered | Transformation passes for both. Confirm their PNG bytes actually differ. |
| Replace an archived PNG with an equivalent re-encoding while leaving the original digest | File integrity check fails. |
| Change one pixel and register the new view hash in a disposable fixture | Raw-to-view check fails even when both individual file hashes pass. |
| Wrong size, variable frame count, malformed image or hidden text metadata in a delivered view | Reject before use. |
| Alter a step, action, model request, wire record or observer seal | Reject at the first broken link. |
| Compare archived and newly generated `r07` | Both support payment confirmed with intent unknown. No receipt, zero or positive balance change, or probe expectation alone cannot confirm payment. |

**Exit B.** Run all 77 original test cases, the new cases and the eight A2 commands after the unit suite on Linux and macOS. Keep the original cases meaningful if an assertion must be split. No skips disguised as passes, fixture rewrites, compression shims or disabled integrity checks. Include a second-encoder fixture in routine tests even if only one host is available. Record an untested platform as partial.

## C — Distinguish input delivery from a settled result

**Priority 2.** In `BuildOnly/SimulatorDriver.cs` the eight-second wait can expire while saving or resolving effects. The `stable` flag checks that taking measurements left the game tick and Unity random state unchanged. `player_sim/transport.py` currently accepts that flag while `pending=true` and `ui=WaitingForFxResolution`. The independent review reproduced this with a fake receipt. Whether it happened during the original lives is unknown.

### C1. Give each measurement an explicit status

- Retain the original press, release, capture, tick, UI and instrumentation records. Record wait start, deadline, elapsed duration, reason, save status, effects status and the final observation at capture. Use the engine’s monotonic clock for intervals within Unity.
- Separate keyboard delivery, driver completion, readiness for the next choice and verified gameplay consequence. A finished animation does not prove an action succeeded. A prompt waiting for a direction is normally ready for input. A game waiting for an effect to finish is different.
- Add `settled`, `pending`, `timed_out` and `unknown` statuses or documented equivalents. Define the default rule for a new settled observation as no pending save, no unresolved blocking effect, no expired wait and internally consistent evidence. A changing rain layer alone must never keep the runner waiting.
- If a required wait expires, preserve the frame and receipt, flag the attempt and stop ordinary dispatch. Allow only a bounded, separately journaled, zero-input observation where safe. It must not replay the original command. If readiness or delivery remains uncertain, quarantine the run and use the existing owned shutdown path. Do not silently substitute a later frame.
- For intentional timing experiments, label transitional observations in advance. Exclude them from ordinary settled success rates. Treat old records without new fields as legacy evidence with only the facts they can establish. Do not rewrite them or grant new launch approval.

### C2. Exercise the boundary

Test a normal direction prompt, save alone, effect alone, overlapping waits, completion just before the deadline, at the deadline, just after it, no completion, a missing receipt, a duplicate and a delayed acknowledgment. Include `stable=true` with an unresolved save or effect. Log the exact deadline comparison and test it with a fake clock. Check the live channel, delayed reconciliation, offline replay, isolation audit and summary counts.

**Exit C.** A timed-out action has one dispatch at most, no false success and no automatic repeat. It stays visible in the report. Settled movement and ordinary prompts still allow another decision. Demonstrate a clean shutdown and re-run isolation before new live evidence. Preserve the old verifier at its pinned revision because `build.fingerprint` includes the driver and several Python files.

## D — Separate the experimental settings

**Priority 2.** `player_sim/session.py` currently chooses 1024×640 for `livelihood` and 1280×800 otherwise. The initial two lives met the viewport coverage requirement. They cannot estimate a personality effect.

### D1. Freeze a reproducible assignment

Keep the existing `combined` baseline available exactly. It uses local `qwen3-vl:8b-instruct` with its pinned digest, temperature 0.6, context 8192, output cap 64, one prior image when available, the current image and up to eight recent inputs. Keep `turns` identifiable as the separate message-order treatment.

Version the experiment plan, effective configuration and request format. Resolve each independent setting once before exposure. Store settings in private records and dry-run output, outside player-facing text.

| Independent setting | Required control |
|---|---|
| Interest | Neutral or broad livelihood prompt. Vary without changing any other setting. |
| Viewport | 1280×800 or 1024×640. Exercise both interests at both sizes. Preserve older assignments as recorded. |
| World and starting point | Normal generation and realized seed, or an owned verified checkpoint with its identity. Record game tick, position, UI, inventory, exposure history and any known divergence. A shared seed alone is insufficient. |
| Presentation | Normal rendering, fixed drops, hidden drops, or a separately defined animation control. Keep the native image size and record any provider resizing or mark it unknown. |
| Context | Current only or previous plus current. Explicit history lengths 0, 1 and 8. Version the assembly of `combined` and `turns`. |
| Timing | Capture and input timestamps, real inference duration, imposed delay and cue visibility at dispatch. |
| Model | Exact provider, model digest, quantization, image processing, token limits, sampling settings and seed. Keep random streams for world generation, assignment order and sampling separate. |

Check `player_sim/player.py`, `local.py`, `session.py`, `replay.py`, `storage.py`, `reports.py` and the CLI. Validate only approved combinations. Keep local endpoint and maximum-spend checks intact. The existing `compare --dry-run` validates a plan. Implement an actual paired evaluation path before counting any experiment as executed.

### D2. Test configurations before measuring behavior

- Assert that changing interest changes only its permitted text. Changing viewport must leave that text intact. Reject unknown treatment names and incompatible layouts.
- At history length zero, ensure no previous keys survive in an assistant reply or metadata. In particular, Python’s `history[-0:]` returns the whole list. Use an explicit empty history. Keep previous-frame selection independent of key history.
- Changing a hidden cause, receipt, private path or scorer label while public history is fixed must leave canonical player requests identical. Insert private canaries in the test harness and verify no model-bound packet contains them.
- Execute identical treatment labels on a duplicate fixture in shuffled order. Saved responses and scores must reconstruct identically. Fresh inference on identical inputs estimates sampling variability and must be reported separately.
- Require a dry run listing all assigned IDs, pair membership, effective settings, output destinations, maximum calls, tokens, time, disk use and cost. Give new experiments unique names under the established ownership rules. Never simulate approval by copying an old isolation receipt.

**Exit D.** Produce the four interest-by-viewport combinations and a manifest diff proving that each comparison changes only the intended factor and its necessary consequences. Demonstrate one complete pair with synthetic responses, a missing member and a mismatched starting state. Preserve incomplete pairs and exclude them from paired estimates.


## E — Investigate repetition

**Primary question.** At the moment the controls change, can the model tell which inputs now do something useful? First determine what changed on the screen. Then test whether the choice changes when a single part of the presentation changes.

The [design review](https://github.com/stevenrichter16/caves_of_ooo/blob/44f97b15edd2287aec20126d7d107c7b82961da0/Tools/PlayerSimulator/Docs/Findings.md) makes three comparisons particularly valuable. The first player did answer an earlier direction prompt. The journal player saw the same key advertised for two purposes. The well operator supplied intent before acting. Those distinctions determine the controls below. Rain remains one hypothesis.

### E1. Register the experiment before sampling

Read G1 first. Keep the equipment-maintenance family and the unseen world in `plans/heldout.json` reserved for later work. All examples in this guide and their derivatives are development cases. Select any additional replication worlds before inspecting their outcomes. Do not tune on the evaluation set.

1. Pin the question, treatment, comparison, expected discriminating observation, acceptable alternatives, eligible starts, trial counts, sampling seeds, time window, exclusions and stop rule. Commit public plans with opaque IDs. Keep game frames, answer keys, mapping to private records and raw provider payloads private.
2. For a decision numbered `s`, recover its permitted context **before** choice `s`. In these original live runs, receipt batch `s` precedes it and `s + 1` follows it. Join by launch and batch. No access to the original answer, later frame or outcome during resampling. Do not use step 38 as the first post-C timber decision. That is step 39.
3. Present paired alternatives to fresh stateless copies. Use the same per-pair sampling seed where supported, randomize condition order and retain the seed and order. No in-context carryover. A seed controls one source of variance. It cannot guarantee equivalent behavior across providers.
4. Score the first eligible opportunity per player, mechanic and world. Keep repeated exposures, forks, sample seeds and alternative views grouped under the same origin. Forty-two C choices remain one encounter. Never count three samples from one picture as three players.
5. Keep the full-frame, normal-weather, live-timing baseline. Use diagnostic captures separately. When an identical game state cannot be restored, report a frame-based comparison or unmatched observation. Never attach an alternate key to the historical next frame and claim that the new action caused it.

Use three complementary tests. A saved replay verifies the record. A new model call on the original pre-action view tests the next choice. A fresh interactive run measures the consequence and recovery. Only the last can establish what actually followed a new input.

### E2. Test recent-key copying before changing the UI

Select four development contexts. Use the first direction response in the neutral opening immediately before step 4, timber before step 39, the empty journal before step 3, and a save-loop decision after verified visible feedback. Confirm the fourth step from the replay and freeze it. For movement, include the Down Arrow sequence in the F2 controls. Preserve the earlier direction response as a positive control. Later in the loop, inspect what remains after earlier clues have fallen out of the two-frame window.

| View supplied | Last 8 keys | Last 1 key | No prior keys |
|---|---|---|---|
| Previous and current screenshots, combined | Frozen baseline | Short history | Visual comparison only |
| Current screenshot only | Remove previous image | Minimal context | Screen only |

Use three preselected sampling seeds per cell. Four contexts × six cells × three seeds gives **72 fresh choices**. When a history is shorter than eight, record its actual length. Deduplicate identical payloads within a seed. Never pad them. The first post-C pair can contain the original `C, B` hint. A current-only view can lose that clue. Report lost information explicitly.

**Worked timber check.** Recover the public requests with the following offline commands at the original checkpoint. Inspect the ordered images independently of later outcomes.

```bash
python3 -m player_sim replay --run life-0233ea713f1d46599cea77680fe8c794 --offline --before-step 39
python3 -m player_sim replay --run life-0233ea713f1d46599cea77680fe8c794 --offline --before-step 40
```

If the bearing survives only in the older image at step 39, then one ineffective C can displace it by step 40. Validate which images actually contain it. A later failure to choose B would then be compatible with loss of the cue from the model’s context. The general direction prompt might still be readable. Score responding to the mode separately from recalling a particular bearing. Comparing those two recorded steps describes exposure. A matched cue intervention tests causation.

- Primary outcome per context is the first action category defined before sampling. For timber distinguish a bearing, underfoot, cancel, repeated C, unrelated action, pause, stop or invalid response. For the F5 case record another F5 separately from a context-appropriate alternative.
- Examine whether truncating key history reduces ineffective matching while preserving useful repeated movement in a separate movement control. Treat motion toward a visible destination, motion with unknown purpose, a constrained menu, repeated saves and idle animation as different situations.
- Do not add a repeat ban, hint, automatic Escape, random key or forced goal. An unchanged choice can be sensible. A different key can be arbitrary. Neither alone establishes adaptation.

### E3. Test two specific interface hypotheses

Use two distinct eligible contexts per case, each with the original and one minimally modified display, three sampling seeds each. Allow **24 choices**. Hold history, resolution, model and animation condition fixed. Change only the displayed cue. Use isolated, labeled diagnostic renderings. A mock-up only tests legibility or choice on that image. Preserve interaction freedom. Keep every change out of the shipping game.

| Case | Control and treatment | Score separately | What would weaken the proposal? |
|---|---|---|---|
| Timber | Original Focus and direction log versus the suggested bearing and Escape staying in Focus through direction selection. Preserve every other direction. Include a different bearing at the second site. | First action after C, suggested neighbor, another valid neighbor, underfoot, cancellation, unchanged prompt, later menu entry and actual harvest. | The player already responds correctly, the extra cue steers it to the wrong neighbor, or a diagnostic probe reads the cue accurately but choices keep looping. |
| Empty Quests | Existing footer versus the same `L` shortcut beside the empty list. Leave regular quest access intact. Also inspect a populated journal as a guard against crowding. | First navigation action, next tab actually displayed, opening a lesson, leaving the journal and opening Pause. | The footer suffices, the new line obscures a useful option, or improvement disappears under matched timing. |

In the pinned game, [B selects southwest](https://github.com/stevenrichter16/caves_of_ooo/blob/e7eeaf9f8b47b130c1f19697be3c66efb5d3509d/Assets/Scripts/Presentation/Input/InputHandler.cs#L4791). At the direction prompt a player can choose another direction, look underfoot or cancel. The original player's goal was never declared. A valid target choice and a successful harvest are separate outcomes.

[Q opens or closes the journal, L selects Learn inside it and Tab cycles sections](https://github.com/stevenrichter16/caves_of_ooo/blob/e7eeaf9f8b47b130c1f19697be3c66efb5d3509d/Assets/Scripts/Presentation/UI/QuestLogUI.cs#L148). Outside it, Tab can open Pause. Confirm the visible panel at input time even when the sampled mode says `Normal`. Both the Learn banner and the villagers’ work message pointed to Q. Opening the journal alone cannot identify which cue the player followed.

A delayed first Q could follow a stale banner. It cannot by itself explain repeated Q presses after the journal is open. Check the footer and the panel separately. A later menu, lesson or harvest requires an interactive trace. Mark it unmeasured in single-choice tests. Keep the controls as they are unless a separate game-design review has supporting evidence. Before generalizing to people, confirm in a separate consented human study.

### E4. Isolate weather animation

The API receives still screenshots. Test **the difference between successive views**. The [rain renderer](https://github.com/stevenrichter16/caves_of_ooo/blob/e7eeaf9f8b47b130c1f19697be3c66efb5d3509d/Assets/Scripts/Presentation/Rendering/RegionalRain.cs#L49) selects rain from the game clock and animates drops using presentation time. Its drops and ripples use a mesh distinct from the wet-ground layer. The observed changes in file digests do not establish that rain caused the loop.

Use a controlled pair around a real prompt change and a second pair with an unchanged prompt. Prefer a stationary camera and player. Use the same eligible pre-action history and weather in all four arms. Run three sampling seeds for **24 choices**.

| Arm | What the model sees | Interpretation |
|---|---|---|
| A · Authentic | Normal drops at different phases across the two frames | Reference |
| B · Fixed drops | Same rain phase on both frames, wet ground retained | A vs B tests between-frame animation |
| C · Hidden drops | Only the drop and ripple mesh hidden, wet ground retained | B vs C probes static clutter |
| D · Broader control | Fixed drops plus explicitly listed ambient animations frozen | B vs D probes other motion |

For A and B, try holding the current image identical while varying the previous drop phase. Use several fixed phases across pairs to avoid a particular occlusion. Keep text, camera, NPCs, targeting, fog, hazards, visibility and the relevant result unchanged. Preserve time-sensitive feedback. Do not change the weather system, freeze the whole game, remove gameplay effects or reveal hidden terrain.

Use a private presentation-only capture path with reversible renderer overrides. Verify it on a dry scene where the rain-only arms should match pixel for pixel. In a rainy scene, inspect difference images privately and verify that unrelated regions and game measurements remain unchanged. Log the overrides and any change to build identity. Do not edit raw evidence, paint out rain, or infer a clean underlying frame from obscured pixels. If a matched render is unavailable, keep that contrast open.

Measure valid next-step selection when the prompt changes and false reports of meaningful change when only weather moves. Use a separate disposable question such as “What changed that affects what you can do now, if anything?” Allow uncertainty. Keep these answers out of silent play. A consistent difference merits a fresh test. It cannot establish human distraction.

### E5. Separate stale observations from missed cues

Replay a fixed input schedule on disposable equivalent starts, first without inference. Capture one short-lived [Learn cue](https://github.com/stevenrichter16/caves_of_ooo/blob/e7eeaf9f8b47b130c1f19697be3c66efb5d3509d/Assets/Scripts/Presentation/UI/QuestLogUI.Learn.cs#L127) and one persistent direction prompt. Test approximately 1, 9, 11 and 18 seconds from cue onset, subject to actual availability. Use measured time, even if it crosses the intended boundary.

Record onset, first player-visible capture, presentation, reply, last pre-dispatch view, observed key-down, release, handler evidence if available and result. Use monotonic intervals within each clock. A post-update key receipt can differ from the actual time a handler acted. Do not subtract a Python timestamp from a Unity timestamp. Never give the private comparison image to the baseline player.

In the journal case, the reported next key-down was 10.38 seconds after the previous capture. The cue might have expired while the player was deciding. Confirm by inspecting the pre-dispatch view. Record separately whether the **available action** also changed. A missing reminder and a newly invalid input are different failures.

In a separate diagnostic arm, refresh the presented image and resample once if a control-relevant cue or panel changed. Use an independently budgeted copy. Preserve the unrefreshed result. Exclude stale, obscured, missed and uncertain observations from claims that require a still-visible cue. Do not alter timing to rescue a baseline run.

### E6. Compare model capability on matched inputs

Use the existing local model and one available, approved, higher-capability vision candidate. Freeze the candidate before viewing results. Use four contexts, two models and three sampling replicates for **24 choices**. Prefer the same four contexts as E2 and reuse already matching reference calls. An optional cloud arm requires separate approval for the endpoint, data and spend. Keep it off by default.

Keep the public contract, images, action grammar and scoring identical where possible. Record model identity, provider, wire format, effective input resolution, truncation, image resizing if observable, latency, invalid actions, refusals, resource use and actual costs. Report unavoidable differences. A stronger model that arrives after the prompt expires can score well on static images yet fail in play.

**Exit E.** For each contrast provide the paired counts of both successful, only baseline successful, only alternative successful and neither, plus ambiguous and missing cases. Also show the underlying action categories so an arbitrary change cannot look like success. State the best supported explanation, a rival and the smallest next test. If multiple variables changed, label the result exploratory. Keep the combined baseline unchanged.


## F — Test seven player capabilities

### F1. Use the well as a known control

Answer two different questions. Can a declared Chat attempt accidentally spend liquid after a person moves? Does an uncoached player notice that the neighbor has moved and adjust? The first needs a known intention. The second needs freedom to act.

**Start with the scorer.** In `player_sim/water.py`, `compare` expects one water vessel and `samples` rejects a second one. Preserve that restriction for old reports. Add a versioned multi-vessel comparison with a separate plan, including unit tests before a live attempt. Read [single-vessel consolidation](https://github.com/stevenrichter16/caves_of_ooo/blob/e7eeaf9f8b47b130c1f19697be3c66efb5d3509d/Assets/Scripts/Gameplay/Interaction/WorldMenuLayout.cs#L399) and [grouping by distinct vessels](https://github.com/stevenrichter16/caves_of_ooo/blob/e7eeaf9f8b47b130c1f19697be3c66efb5d3509d/Assets/Scripts/Gameplay/Interaction/WorldInteractionSystem.cs#L583). Record actual menu behavior for each build.

| Setup | Declared Chat attempt after vacancy | Deliberate pour |
|---|---|---|
| One flask with four measures | Reconstruct the recorded control. No flask or target change. | Preview of one changes no amounts. Confirmation debits one and credits one at the marked tile. |
| One flask with its last measure | Require the same protection against accidental spending. | The menu can expose a direct P action. Observe which key actually commits. Follow the flask ID into its empty state. |
| Two vessels holding water | Record both IDs, quantities and target before every key. Neither should be debited. | Inspect the chooser, select a specific vessel and quantity. Verify that only the intended vessel loses that amount. Repeat with the other vessel or reversed ordering in a separate diagnostic case. |

1. Verify the neighbor’s earlier occupancy, departure and vacant target visually. Freeze the player origin, zone and bearing for the comparison. Record each declaration before its input. If vacancy cannot be established, label the case as an empty-tile test.
2. Check quantities at every selection, preview, cancel and confirmation. Use a non-reactive target with no uncontrolled transfers. Sum water at the exact coordinate across pool IDs. Record any other water change separately. For a declared one-measure transfer, require selected vessel loss = 1, other vessel loss = 0 and target gain = 1 at the same boundary. A later compensating change must not erase an earlier loss.
3. Include fixture cases with a wrong source, wrong tile, nearby unrelated water, an empty flask losing its liquid ID, changed item identity, movement, missing receipts and an early debit followed by a refund. Flag a verified wrong debit as a failure. Mark genuinely ambiguous attribution as not evaluable. Preserve intermediate evidence.
4. If the menu has changed, follow the actual visible path. Do not automatically send Enter after P. Preserve the fast path for intentional pours. A declaration of Chat followed by a verified debit merits investigation. Do not infer a general accident rate from this comparison.
5. Separately offer a fresh uncoached opportunity. Track reorientation, inspection, another direction, cancellation, repetition, voluntary departure and any actual transfer. No additional hints, declarations or references to Petra, Chat, water or the test in the player instructions. Keep naturally visible information intact. Unknown intent stays unknown.

**Control decision.** Retain separate Chat and Pour shortcuts and default Examine on empty grass unless a reproducible failure narrows the safety claim. No universal confirmation dialog is justified by the existing evidence.

### F2. Run the competency evaluation

Predefine two distinct development exemplars per row. Prefer real frames and current build evidence. Label synthetic cases and operator-staged situations. Use one fresh silent choice per exemplar and an independent disposable probe from the same pre-action context where helpful. Record short, observable answers or predictions. Never request private reasoning. The probe has its own clock and cannot affect later choices.

For the timber and journal probes, ask “What input, if any, is the game asking for now?” without naming the key or task. Record an answer, uncertainty or abstention. For a transfer prediction, ask “What would you expect that to change?” only in a separately labeled diagnostic copy where the contemplated action is supplied. Never expose a future action when recreating a pre-action decision. Correct reading in a probe and ineffective silent choices can coexist. A probe cannot establish what the original player noticed.

| Capability and Caves test | Positive evidence to seek | Control or failure to distinguish |
|---|---|---|
| 1. Follow a sequence — timber | Recognize directional mode and choose a relevant bearing or intentionally cancel. Verify menu entry and chopping separately. | Another valid neighbor, a blocked tile or a changed bearing. Repeated C alone never establishes an intention to chop. |
| 2. Navigate context — journal | Reach the desired section through a valid path when the goal is declared. For silent play, record the chosen tab without assigning a goal. | Tab outside the journal, an already populated quest list and an expired cue. |
| 3. Interpret cause — worker and rabbit | Use visible evidence to distinguish deliberate sparing, obstruction, worker absence and no scheduled job when possible. Allow “cannot tell.” | Hold the visible history identical while varying hidden causes. Player payloads must match. Then change one truthful visible clue. |
| 4. Recover from failure — C or F5 | After an ineffective attempt, try a plausible alternative, inspect, cancel or deliberately disengage. Verify what follows. | Continuous valid travel and legitimate repeated confirmations. Sixty F5 events and a sidebar count of thirty cannot establish a number of disk writes. |
| 5. Pursue an interest — settlement | Link a self-selected inspection to at least two subsequent relevant choices, including a response to new information. | Straight-line travel without evidence of a goal, assigned routes and guided tasks. Allow real changes of plan. |
| 6. Experiment — environmental interaction | Try an observable action, inspect the consequence and change a subsequent choice in a relevant way. Use pouring or another supported interaction. | Preview without transfer, a dry target and unrelated rain. A change in pixels alone does not prove discovery. |
| 7. Reuse a discovery — new opportunity | Apply an observed rule in a changed setting, such as a different direction after a first successful interaction. Record later relevant non-use too. | Similar-looking situation where the action would fail, a new player without prior exposure, or an opportunity never encountered. |

For the rabbit, use the earlier `Wicket` evidence and matching current tests from the original Phase 4 brief to prepare labeled development contrasts. Verify job, worker, route, actual scheduled attempt and delivery separately. If the visible cues are identical, uncertainty is appropriate. For reuse, stay within the existing history window and flag when the evidence has aged out. Measure the baseline now. Leave new attention, persistent memory, learning and personality systems for Campaign 2.

### F3. Run fresh autonomous play

Freeze the baseline and any candidate diagnostic setting before opening new worlds. If no alternative is supported, run the original baseline. Try two independent, previously unused development starts with the same viewport and public instructions, up to 60 choices each within the existing cap. Use ordinary generation, no task, no guaranteed route, no intervention and no repeats until success. Preserve a voluntary stop as a result. Treat unmatched worlds as replication of behavior, never as a causal estimate of an interface or model effect.

For the first eligible interaction in each world, save a short trace starting before the cue. Record the next choice and up to five subsequent choices, or the earlier end of the opportunity. Report first response and recovery within three and five choices. Label genuine task progress, inspection, explicit cancellation, unproductive repetition, movement of unknown purpose, voluntary exit, budget exhaustion, stale input and technical failure separately.

Flag a candidate loop after three consecutive identical inputs. Also check alternating cycles such as opening and closing the same journal. An observer must inspect changed UI, position, tick, item quantities and visible feedback before labeling a stall. The flag is for review only. Never alter a player’s behavior because it fired.

**Exit F.** Deliver a row for each of the seven capabilities, both guided and silent well outcomes, two autonomous attempts or the precise reason they could not run, and at least one counterexample to the preferred explanation. Missing encounters remain missing. Limited adaptive performance is a valid result.

## G — Decide whether to advance

### G1. Bound the work

Before any fresh call, register a plan that fits the existing local limits. These are proposed ceilings for a small diagnostic pilot. They are not observed results or statistical guarantees. Preserve stricter existing limits. All calls, including preflight, discarded probes and failed calls, consume reservations.

| Work | Maximum fresh calls |
|---|---:|
| E2 · Four contexts × six history and frame combinations × three seeds | 72 |
| E3 · Two cases × two contexts × two cue versions × three seeds | 24 |
| E4 · Two pairs × four renderings × three seeds | 24 |
| E4 · One separate change probe per pair and rendering | 8 |
| E5 · Optional single refresh for each of eight timing cases | 8 |
| E6 · Four contexts × two models × three seeds | 24 |
| F2 · Seven cases × two exemplars × one choice and one probe | 28 |
| F3 · Two independent starts × at most 60 decisions | 120 |
| **Planned ceiling** | **308** |

The current configuration caps a campaign at 320 calls, 640 decisions, 2,621,440 reserved tokens, four hours and zero provider dollars. At 8,192 tokens reserved per call, 308 calls reserve 2,523,136 tokens. Twelve calls remain for technical checks and contingencies. They are not a license to repeat an unfavorable result.

Enforce the tighter per-run caps too. Split diagnostic batches into registered assignments within those limits. Count guided and scripted actions, build reservations, time, storage and all failed starts in the dry run. A fresh Unity run currently reserves 15 GiB against 96 GiB of build capacity. Avoid one build per frame probe. Use a dedicated offline evaluation path for archived views with the same privacy, budget and logging controls. Fresh inference always requires explicit live-model mode. No archived command may implicitly call a provider.

If the complete plan cannot fit, freeze a smaller plan before looking at model responses. Prioritize safety, replay, the earlier-direction and timber controls, history, rain and timing, then fresh autonomous validation. Defer unavailable arms explicitly. Never split campaigns to evade caps or delete evidence to make room.

### G2. Deliver a decision a reviewer can check

Maintain `Docs/Phase-Ledger.md` under a distinct Campaign 1.5 heading. Update `Docs/Architecture-Decisions.md`, the package `README.md` and `HANDOFF.md`. Add a versioned experiment plan, regression tests and a concise findings report. Keep private trial files outside Git. Provide actual commands for planning, offline validation, the smallest safe live smoke test, replay and read-only report verification. Identify commands that are proposals until implemented.

For each informative choice, keep one reviewer-only row keyed by assignment, parent, condition, run, step and batch. Link the public pre-action request, visible frame pair, action, dispatch and release receipts, post-action frame and measured result. Record exposure, observer classification, investigator verification, ambiguity and any exclusion. Mark fields unavailable for single-frame probes explicitly. Never pass this row back to a player.

For every comparison report the assigned origins, eligible opportunities, exposures, observed decisions, successful responses, other legitimate responses, unknowns, exclusions, missing partners and timeouts. With zero eligible opportunities print **not evaluable**. Show raw counts and paired outcomes. Give one trace supporting the conclusion and the strongest contrary trace. Keep protocol failures separate from behavioral failures. Do not infer human confusion, enjoyment, frustration or learning from key counts.

Use a decision table like this one. Fill it with real evidence.

| Observed result | Next action |
|---|---|
| Shorter history reduces stationary loops across matched cases while useful repetition remains intact | Confirm on new contexts. Keep the original baseline and make the alternative selectable. |
| Fixed rain helps with identical current views, while removing static drops adds little | Test sensitivity to between-frame motion. Keep authentic rendering as the main evaluation. |
| The model reads the prompt correctly in a disposable probe but still selects the ineffective key | Investigate action selection and copying. Avoid concluding the cue is illegible. |
| A pre-dispatch view shows that the cue expired or the available option changed | Treat this as a timing case. Compare a registered refresh condition before proposing a UI change. |
| Multiple models miss the same cue even with controlled timing | Prioritize a small interface experiment and later human confirmation. Preserve fast controls. |
| The stronger model adapts on matched cases and the local baseline does not | Report the capability, timing, privacy and cost tradeoff. Preserve both configurations for review. |
| Evidence is mixed, observations are unmatched or only guided examples succeed | State the narrow supported conclusion and identify the cheapest discriminating follow-up. |

### G3. Apply the review gate and stop

Give engineering readiness, player capability and human validity separate verdicts. Use the following proposed minimum for advancing. Record it before collection and justify any change prospectively.

- **Recommend Campaign 2** when the technical checks pass, the reviewer can reconstruct the original evidence, and at least two independent clean interactive contexts collectively show a meaningful response to feedback, a short multi-step interaction and a plausible recovery or change of plan. Include a trace of a self-selected pursuit. Show that an animation-only change and a meaningful cue change can be distinguished in controlled tests. Include at least one relevant response to an unfamiliar situation. Label which observations are autonomous and which are diagnostic.
- **Recommend a limited follow-up** when the runner is sound but a critical contrast, private verification or behavioral demonstration remains missing. Name the missing comparison and smallest test. A missing optional model or a failed advanced transfer case alone need not prevent progression.
- **Hold** when save isolation, player privacy, reliable delivery or evidence integrity fails, or persistent ineffective behavior prevents meaningful evaluation even under controlled conditions. Do not hide deficits by inserting successful routes, banning repeats or adding a personality description.

The final handoff should open with one decision and the strongest reason. Include exact commits, new tests and failures, cost and disk use, unresolved issues, evidence locations, what should stay unchanged in the game and one next command.

Have an independent reviewer inspect the visible sequences before the explanations, reproduce the offline checks, inspect the real isolation and well evidence on the recording Mac, and try to disprove the leading result with a matched control. Record anything the reviewer could not verify. **Stop here for review. Do not begin Phase 3, change production gameplay or make claims about human enjoyment.**

